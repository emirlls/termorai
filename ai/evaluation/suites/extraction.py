"""Contract field extraction: right values, cited on the right page, and nothing the contract does not state."""

from __future__ import annotations

from dataclasses import dataclass
import re
from typing import Any

from app.config import Settings
from app.contract_schemas import ContractExtractionRequest, Passage
from app.contract_service import ContractExtractionService
from app.grounding import fold
from app.ollama_client import OllamaClient
from evaluation import prompts
from evaluation.cases import ExpectedField, ExtractionCase
from evaluation.contract_fields import FIELDS, SCHEMA_VERSION
from evaluation.metrics import SetCounts, mean, ratio, sum_counts
from evaluation.report import Metric
from evaluation.suites.base import Suite, metric

NUMBER = re.compile(r"^-?\d+(\.\d+)?$")


def matches(predicted: str, expected: ExpectedField) -> bool:
    if expected.match == "contains":
        return fold(expected.value) in fold(predicted)
    left, right = predicted.strip().lower(), expected.value.strip().lower()
    if NUMBER.match(left) and NUMBER.match(right):
        return float(left) == float(right)
    return left == right


@dataclass(frozen=True)
class ExtractionScore:
    counts: SetCounts
    pages: list[bool]
    hallucinated: list[str]
    absent: int
    wrong: list[str]
    missing: list[str]


class ExtractionSuite(Suite[ExtractionCase, ExtractionScore]):
    name = "extraction"
    dataset = "extraction"
    case_type = ExtractionCase
    prompt = prompts.CONTRACT_EXTRACTION

    def __init__(self, client: OllamaClient, settings: Settings) -> None:
        super().__init__(client, settings)
        self._service = ContractExtractionService(client, settings.max_prompt_characters)

    async def score(self, case: ExtractionCase) -> ExtractionScore:
        request = ContractExtractionRequest(
            schema_version=SCHEMA_VERSION,
            language=case.language,
            fields=FIELDS,
            passages=[Passage(index=p.index, page_number=p.page_number, section_heading=p.section_heading, text=p.text)
                      for p in case.passages],
        )
        fields, _, _ = await self._service.extract(request)
        predicted = {field.key: field for field in fields}
        expected = {field.key: field for field in case.expected}

        correct = [key for key, field in expected.items() if key in predicted and matches(predicted[key].value, field)]
        scored = [key for key in predicted if key in expected]
        return ExtractionScore(
            counts=SetCounts(len(correct), len(scored), len(expected)),
            pages=[predicted[key].page_number == expected[key].page_number for key in correct if expected[key].page_number],
            hallucinated=sorted(key for key in case.absent if key in predicted),
            absent=len(case.absent),
            wrong=sorted(f"{key}={predicted[key].value}" for key in scored if key not in correct),
            missing=sorted(key for key in expected if key not in predicted),
        )

    def describe(self, score: ExtractionScore) -> dict[str, Any]:
        return {"wrong": score.wrong, "missing": score.missing, "hallucinated": score.hallucinated}

    def summarize(self, scores: list[ExtractionScore]) -> list[Metric]:
        counts = sum_counts(score.counts for score in scores)
        pages = [page for score in scores for page in score.pages]
        return [
            # Precision counts only fields the case labels, so other true facts the model finds are not punished.
            metric("fieldPrecision", counts.precision),
            metric("fieldRecall", counts.recall),
            metric("fieldF1", counts.f1),
            metric("citationPageAccuracy", mean(float(page) for page in pages)),
            # A value for a field the contract does not state is the costliest error: it looks like a fact.
            metric("hallucinationRate", ratio(sum(len(s.hallucinated) for s in scores), sum(s.absent for s in scores)),
                   higher_is_better=False),
        ]
