"""The contract every evaluation suite implements.

A suite only knows how to score one labelled case with the service under test and how to turn the scores into
metrics; loading data, timing, failure handling and reporting live in ``evaluation.runner``. A new suite is a new
subclass registered in ``evaluation.suites``, without changes to the runner, reports or comparison.
"""

from __future__ import annotations

from abc import ABC, abstractmethod
from typing import Any, ClassVar, Generic, TypeVar

from app.config import Settings
from app.ollama_client import OllamaClient
from evaluation.cases import EvaluationCase
from evaluation.prompts import PromptVersion
from evaluation.report import Metric

C = TypeVar("C", bound=EvaluationCase)
S = TypeVar("S")

METRIC_DIGITS = 4


def metric(name: str, value: float | None, *, higher_is_better: bool = True, gated: bool = True) -> Metric:
    return Metric(
        name=name,
        value=None if value is None else round(value, METRIC_DIGITS),
        higher_is_better=higher_is_better,
        gated=gated,
    )


class Suite(ABC, Generic[C, S]):
    name: ClassVar[str]
    dataset: ClassVar[str]
    case_type: ClassVar[type[EvaluationCase]]
    prompt: ClassVar[PromptVersion]

    def __init__(self, client: OllamaClient, settings: Settings) -> None:
        self._client = client
        self._settings = settings

    @property
    def model(self) -> str:
        """The model this suite measures; chat suites use the chat model."""
        return self._client.model

    @abstractmethod
    async def score(self, case: C) -> S:
        """Runs the service on one case and compares the result with the label."""

    @abstractmethod
    def describe(self, score: S) -> dict[str, Any]:
        """The per-case values written to the report, so a reviewer can see why a metric moved."""

    @abstractmethod
    def summarize(self, scores: list[S]) -> list[Metric]:
        """The suite's metrics over every case that completed."""
