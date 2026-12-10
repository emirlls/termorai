"""Runs one suite over its dataset: times each case, isolates per-case model failures and builds the report."""

from __future__ import annotations

import time
from typing import Any

from app.config import Settings
from app.ollama_client import LocalModelBadResponse, LocalModelTimeout
from evaluation.datasets import Dataset
from evaluation.metrics import percentile, ratio
from evaluation.report import CaseResult, DatasetInfo, EvaluationReport
from evaluation.suites.base import Suite, metric

# A bad or late answer is a measured outcome of the model. An unreachable runtime is not: it aborts the run
# (LocalModelUnavailable propagates) instead of producing a report full of failures.
CASE_FAILURES = (LocalModelBadResponse, LocalModelTimeout)


def runtime_description(settings: Settings) -> dict[str, Any]:
    """The settings that change results; the runtime address is left out on purpose."""
    return {
        "numCtx": settings.num_ctx,
        "numPredict": settings.num_predict,
        "think": settings.think,
        "embeddingNumCtx": settings.embedding_num_ctx,
        "maxPromptCharacters": settings.max_prompt_characters,
    }


async def run_suite(suite: Suite, dataset: Dataset, settings: Settings) -> EvaluationReport:
    scores: list[Any] = []
    results: list[CaseResult] = []
    latencies: list[float] = []

    for case in dataset.cases:
        started = time.perf_counter()
        try:
            score = await suite.score(case)
        except CASE_FAILURES as error:
            failure = f"{type(error).__name__}: {error.detail}"
            results.append(CaseResult(case_id=case.id, latency_seconds=_elapsed(started), error=failure))
            continue
        latency = _elapsed(started)
        latencies.append(latency)
        scores.append(score)
        results.append(CaseResult(case_id=case.id, latency_seconds=latency, scores=suite.describe(score)))

    metrics = [
        *suite.summarize(scores),
        metric("failureRate", ratio(len(dataset.cases) - len(scores), len(dataset.cases)), higher_is_better=False),
        metric("latencyP50Seconds", percentile(latencies, 0.5), higher_is_better=False, gated=False),
        metric("latencyP95Seconds", percentile(latencies, 0.95), higher_is_better=False, gated=False),
    ]
    return EvaluationReport(
        suite=suite.name,
        model=suite.model,
        prompt_version=suite.prompt.version,
        prompt_fingerprint=suite.prompt.fingerprint,
        dataset=DatasetInfo(name=dataset.name, version=dataset.version, sha256=dataset.sha256, cases=len(dataset.cases)),
        runtime=runtime_description(settings),
        metrics=metrics,
        cases=results,
    )


def _elapsed(started: float) -> float:
    return round(time.perf_counter() - started, 3)
