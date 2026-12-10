from pathlib import Path

import pytest

from evaluation.__main__ import main
from evaluation.comparison import IncomparableReports, compare, render
from evaluation.report import DatasetInfo, EvaluationReport, Metric


def report(
    model: str = "qwen3:4b", prompt: str = "contract-extract-v1", fingerprint: str = "a", sha: str = "0" * 64, **values
) -> EvaluationReport:
    metrics = [
        Metric(name="fieldF1", value=values.get("fieldF1", 0.8)),
        Metric(name="failureRate", value=values.get("failureRate", 0.0), higher_is_better=False),
        Metric(name="latencyP95Seconds", value=values.get("latency", 10.0), higher_is_better=False, gated=False),
    ]
    return EvaluationReport(
        suite="extraction",
        model=model,
        prompt_version=prompt,
        prompt_fingerprint=fingerprint,
        dataset=DatasetInfo(name="extraction", version="1", sha256=sha, cases=8),
        metrics=metrics,
        cases=[],
    )


def test_a_drop_beyond_the_tolerance_in_a_gated_metric_is_a_regression() -> None:
    comparison = compare(report(), report(model="qwen3:1.7b", fieldF1=0.7, failureRate=0.01, latency=30.0), tolerance=0.02)

    regressed = {change.name for change in comparison.regressions}
    assert regressed == {"fieldF1"}
    assert comparison.changes[0].delta == pytest.approx(-0.1)
    assert "REGRESSION" in render(comparison)


def test_a_higher_failure_rate_is_a_regression_and_latency_is_informative() -> None:
    comparison = compare(report(), report(failureRate=0.25, latency=99.0))

    assert [change.name for change in comparison.regressions] == ["failureRate"]


def test_a_metric_that_can_no_longer_be_measured_is_a_regression() -> None:
    assert [change.name for change in compare(report(), report(fieldF1=None)).regressions] == ["fieldF1"]


def test_reports_of_different_suites_or_datasets_are_not_comparable() -> None:
    other_suite = report().model_copy(update={"suite": "job"})

    with pytest.raises(IncomparableReports):
        compare(report(), other_suite)
    with pytest.raises(IncomparableReports, match="re-run the baseline"):
        compare(report(), report(sha="1" * 64))


def test_a_prompt_text_change_without_a_new_version_is_noted() -> None:
    comparison = compare(report(fingerprint="a"), report(fingerprint="b"))

    assert any("bump the version" in note for note in comparison.notes)


def test_reports_round_trip_through_json(tmp_path: Path) -> None:
    original = report()
    path = original.write(tmp_path)

    assert path.name.startswith("extraction-qwen3-4b-contract-extract-v1-")
    assert EvaluationReport.read(path) == original


def test_the_command_line_compares_reports_and_fails_on_a_regression(tmp_path: Path, capsys) -> None:
    baseline = tmp_path / "baseline.json"
    better = tmp_path / "better.json"
    worse = tmp_path / "worse.json"
    baseline.write_text(report().to_json(), encoding="utf-8")
    better.write_text(report(prompt="contract-extract-v2", fingerprint="b", fieldF1=0.85).to_json(), encoding="utf-8")
    worse.write_text(report(fieldF1=0.5).to_json(), encoding="utf-8")

    assert main(["compare", str(baseline), str(better)]) == 0
    assert main(["compare", str(baseline), str(worse)]) == 1
    assert "1 regression(s)" in capsys.readouterr().out


def test_the_command_line_validates_the_shipped_datasets(capsys) -> None:
    assert main(["validate"]) == 0
    assert "retrieval  retrieval v1: 10 cases" in capsys.readouterr().out


def test_the_command_line_reports_invalid_input_without_a_traceback(tmp_path: Path, capsys) -> None:
    (tmp_path / "broken.json").write_text("{}", encoding="utf-8")

    assert main(["compare", str(tmp_path / "broken.json"), str(tmp_path / "broken.json")]) == 2
    assert main(["validate", "--eval-dir", str(tmp_path)]) == 2
    assert "error:" in capsys.readouterr().err
