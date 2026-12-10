"""Compares two reports of the same suite and dataset (a baseline and a candidate model, provider or prompt).

A gated metric that gets worse by more than the tolerance is a regression; a comparison with one fails. Reports of
different suites or dataset contents are not comparable at all, because their numbers do not measure the same thing.
"""

from __future__ import annotations

from dataclasses import dataclass, field

from evaluation.report import EvaluationReport, Metric

DEFAULT_TOLERANCE = 0.02


class IncomparableReports(ValueError):
    """Raised when two reports measure different suites or different dataset contents."""


@dataclass(frozen=True)
class MetricChange:
    name: str
    baseline: float | None
    candidate: float | None
    gated: bool
    higher_is_better: bool
    regressed: bool

    @property
    def delta(self) -> float | None:
        if self.baseline is None or self.candidate is None:
            return None
        return round(self.candidate - self.baseline, 4)


@dataclass(frozen=True)
class Comparison:
    suite: str
    baseline_label: str
    candidate_label: str
    changes: list[MetricChange]
    notes: list[str] = field(default_factory=list)

    @property
    def regressions(self) -> list[MetricChange]:
        return [change for change in self.changes if change.regressed]


def label(report: EvaluationReport) -> str:
    return f"{report.model} / {report.prompt_version}"


def compare(baseline: EvaluationReport, candidate: EvaluationReport, tolerance: float = DEFAULT_TOLERANCE) -> Comparison:
    if tolerance < 0:
        raise ValueError("tolerance cannot be negative")
    if baseline.suite != candidate.suite:
        raise IncomparableReports(f"suites differ: {baseline.suite} and {candidate.suite}")
    if baseline.dataset.sha256 != candidate.dataset.sha256:
        raise IncomparableReports(
            f"datasets differ ({baseline.dataset.name} v{baseline.dataset.version} and "
            f"v{candidate.dataset.version}): re-run the baseline on the current dataset"
        )

    candidate_metrics = {metric.name: metric for metric in candidate.metrics}
    changes = [_change(metric, candidate_metrics.get(metric.name), tolerance) for metric in baseline.metrics]
    return Comparison(baseline.suite, label(baseline), label(candidate), changes, _notes(baseline, candidate))


def _change(baseline: Metric, candidate: Metric | None, tolerance: float) -> MetricChange:
    candidate_value = None if candidate is None else candidate.value
    regressed = False
    if baseline.gated and baseline.value is not None:
        if candidate_value is None:
            # A metric that could be measured before and cannot now (for example, every case failed) is worse.
            regressed = True
        else:
            change = candidate_value - baseline.value
            regressed = (-change if baseline.higher_is_better else change) > tolerance
    return MetricChange(baseline.name, baseline.value, candidate_value, baseline.gated, baseline.higher_is_better, regressed)


def _notes(baseline: EvaluationReport, candidate: EvaluationReport) -> list[str]:
    notes = []
    same_version = baseline.prompt_version == candidate.prompt_version
    same_text = baseline.prompt_fingerprint == candidate.prompt_fingerprint
    if same_version and not same_text:
        notes.append(f"prompt text changed but the version is still {candidate.prompt_version}: bump the version")
    if baseline.runtime != candidate.runtime:
        notes.append("runtime settings differ: the change may come from them and not from the model or prompt")
    if baseline.model == candidate.model and same_version and same_text and baseline.runtime == candidate.runtime:
        notes.append("same model, prompt and settings: differences are run-to-run noise")
    return notes


def render(comparison: Comparison) -> str:
    lines = [
        f"suite: {comparison.suite}",
        f"baseline:  {comparison.baseline_label}",
        f"candidate: {comparison.candidate_label}",
        "",
        f"{'metric':<28}{'baseline':>10}{'candidate':>11}{'delta':>9}",
    ]
    for change in comparison.changes:
        flag = "  REGRESSION" if change.regressed else ("" if change.gated else "  (info)")
        values = f"{_number(change.baseline):>10}{_number(change.candidate):>11}{_number(change.delta, signed=True):>9}"
        lines.append(f"{change.name:<28}{values}{flag}")
    lines += ["", *(f"note: {note}" for note in comparison.notes)]
    lines.append(f"{len(comparison.regressions)} regression(s)")
    return "\n".join(lines)


def _number(value: float | None, signed: bool = False) -> str:
    if value is None:
        return "-"
    return f"{value:+.4f}" if signed else f"{value:.4f}"
