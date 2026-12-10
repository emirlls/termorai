import pytest

from evaluation.metrics import (
    SetCounts,
    area_under_curve,
    best_threshold,
    compare_sets,
    mean,
    percentile,
    precision_at,
    recall_at,
    reciprocal_rank,
    set_differences,
    sum_counts,
)


def test_set_comparison_ignores_case_and_whitespace_and_accepts_alternatives() -> None:
    counts = compare_sets(["c#", " ASP.NET  Core ", "English", "Go"], ["C#", "ASP.NET Core", ["İngilizce", "English"], "Redis"])

    assert counts == SetCounts(true_positives=3, predicted=4, expected=4)
    assert counts.precision == 0.75
    assert counts.recall == 0.75
    assert counts.f1 == pytest.approx(0.75)


def test_set_differences_name_missing_and_unexpected_items() -> None:
    missing, unexpected = set_differences(["C#", "Go", "English"], ["C#", "Redis", ["İngilizce", "English"]])

    assert missing == ["redis"]
    assert unexpected == ["go"]


def test_counts_are_micro_averaged_and_empty_classes_are_not_scored() -> None:
    total = sum_counts([SetCounts(1, 1, 2), SetCounts(2, 4, 2)])

    assert total == SetCounts(3, 5, 4)
    assert SetCounts().precision is None
    assert SetCounts().f1 is None
    assert SetCounts(0, 3, 2).f1 == 0.0


def test_mean_skips_missing_values_and_percentile_uses_nearest_rank() -> None:
    assert mean([1.0, None, 0.0]) == 0.5
    assert mean([None]) is None
    assert percentile([5.0, 1.0, 3.0, 2.0, 4.0], 0.5) == 3.0
    assert percentile([float(value) for value in range(1, 21)], 0.95) == 19.0
    assert percentile([], 0.5) is None


def test_auc_counts_ties_as_half() -> None:
    assert area_under_curve([0.9, 0.8], [0.1, 0.8]) == pytest.approx(0.875)
    assert area_under_curve([], [0.1]) is None


def test_the_best_threshold_maximizes_f1() -> None:
    threshold = best_threshold([(0.9, True), (0.7, True), (0.6, False), (0.2, False)])

    assert threshold is not None
    assert (threshold.value, threshold.precision, threshold.recall, threshold.f1) == (0.7, 1.0, 1.0, 1.0)
    assert best_threshold([(0.4, False)]) is None


def test_ranking_metrics() -> None:
    ranked = ["b", "a", "c", "d"]

    assert reciprocal_rank(ranked, {"a"}) == 0.5
    assert reciprocal_rank(ranked, {"x"}) == 0.0
    assert precision_at(ranked, {"a"}, 1) == 0.0
    assert recall_at(ranked, {"a", "d"}, 3) == 0.5
