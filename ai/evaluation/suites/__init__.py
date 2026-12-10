"""The registered suites, by the name used on the command line and in reports."""

from __future__ import annotations

from evaluation.suites.assistant import AssistantSuite
from evaluation.suites.base import Suite
from evaluation.suites.extraction import ExtractionSuite
from evaluation.suites.retrieval import RetrievalSuite

SUITES: dict[str, type[Suite]] = {suite.name: suite for suite in (ExtractionSuite, RetrievalSuite, AssistantSuite)}

__all__ = ["SUITES", "Suite"]
