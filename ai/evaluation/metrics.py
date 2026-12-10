"""Model-independent quality metrics. Every function is pure, so suites and tests share one definition."""

from __future__ import annotations

import math
import statistics
from collections.abc import Iterable, Sequence
from dataclasses import dataclass

from app.grounding import fold as normalize


def ratio(numerator: float, denominator: float) -> float | None:
    """A share, or None when nothing was counted (so an empty class is not reported as a perfect or zero score)."""
    return numerator / denominator if denominator else None


def mean(values: Iterable[float | None]) -> float | None:
    present = [value for value in values if value is not None]
    return statistics.fmean(present) if present else None


def harmonic_mean(precision: float | None, recall: float | None) -> float | None:
    if precision is None or recall is None:
        return None
    return 0.0 if precision + recall == 0 else 2 * precision * recall / (precision + recall)


def percentile(values: Sequence[float], quantile: float) -> float | None:
    """Nearest-rank percentile: the smallest value with at least ``quantile`` of the values at or below it."""
    if not values:
        return None
    ordered = sorted(values)
    return ordered[max(0, math.ceil(quantile * len(ordered)) - 1)]


@dataclass(frozen=True)
class SetCounts:
    """Counts of one predicted set against an expected set; summing them gives micro-averaged scores."""

    true_positives: int = 0
    predicted: int = 0
    expected: int = 0

    def __add__(self, other: SetCounts) -> SetCounts:
        return SetCounts(
            self.true_positives + other.true_positives, self.predicted + other.predicted, self.expected + other.expected
        )

    @property
    def precision(self) -> float | None:
        return ratio(self.true_positives, self.predicted)

    @property
    def recall(self) -> float | None:
        return ratio(self.true_positives, self.expected)

    @property
    def f1(self) -> float | None:
        return harmonic_mean(self.precision, self.recall)


# An expected term is one name or a group of accepted alternatives (["İngilizce", "English"]): language names are
# legitimately translated, so either spelling counts as the same expected item.
ExpectedTerm = str | Sequence[str]


def normalized_set(values: Iterable[str]) -> set[str]:
    return {key for key in (normalize(value) for value in values) if key}


def _groups(expected: Iterable[ExpectedTerm]) -> list[set[str]]:
    groups = (normalized_set([item] if isinstance(item, str) else item) for item in expected)
    return [group for group in groups if group]


def compare_sets(predicted: Iterable[str], expected: Iterable[ExpectedTerm]) -> SetCounts:
    """Case-, width- and whitespace-insensitive comparison (the same normalization grounding uses)."""
    predicted_keys, groups = normalized_set(predicted), _groups(expected)
    return SetCounts(sum(1 for group in groups if group & predicted_keys), len(predicted_keys), len(groups))


def set_differences(predicted: Iterable[str], expected: Iterable[ExpectedTerm]) -> tuple[list[str], list[str]]:
    """The expected items that were not predicted and the predicted items that were not expected."""
    predicted_keys, groups = normalized_set(predicted), _groups(expected)
    accepted = set().union(*groups) if groups else set()
    missing = sorted(min(group) for group in groups if not group & predicted_keys)
    return missing, sorted(predicted_keys - accepted)


def sum_counts(counts: Iterable[SetCounts]) -> SetCounts:
    return sum(counts, SetCounts())


def area_under_curve(positives: Sequence[float], negatives: Sequence[float]) -> float | None:
    """Probability that a positive scores above a negative (ties count half)."""
    if not positives or not negatives:
        return None
    wins = sum(1.0 if p > n else 0.5 if p == n else 0.0 for p in positives for n in negatives)
    return wins / (len(positives) * len(negatives))


@dataclass(frozen=True)
class Threshold:
    value: float
    precision: float
    recall: float
    f1: float


def best_threshold(scores: Sequence[tuple[float, bool]]) -> Threshold | None:
    """The cut-off (score >= value is predicted positive) with the highest F1; the lowest one wins a tie."""
    positives = sum(1 for _, positive in scores if positive)
    best: Threshold | None = None
    for candidate in sorted({score for score, _ in scores}):
        predicted = [positive for score, positive in scores if score >= candidate]
        true_positives = sum(predicted)
        if not positives or not true_positives:
            continue
        precision, recall = true_positives / len(predicted), true_positives / positives
        f1 = 2 * precision * recall / (precision + recall)
        if best is None or f1 > best.f1:
            best = Threshold(candidate, precision, recall, f1)
    return best


def reciprocal_rank(ranked: Sequence[str], relevant: set[str]) -> float:
    return next((1.0 / position for position, item in enumerate(ranked, start=1) if item in relevant), 0.0)


def recall_at(ranked: Sequence[str], relevant: set[str], k: int) -> float | None:
    return ratio(len(set(ranked[:k]) & relevant), len(relevant))


def precision_at(ranked: Sequence[str], relevant: set[str], k: int) -> float | None:
    top = ranked[:k]
    return ratio(len(set(top) & relevant), len(top))


def dot(left: Sequence[float], right: Sequence[float]) -> float:
    return sum(a * b for a, b in zip(left, right, strict=True))
