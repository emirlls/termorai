"""Grounded answers: cite the right passages, abstain when they do not answer, and never give a legal verdict."""

from __future__ import annotations

from dataclasses import dataclass
import re
from typing import Any

from app.assistant_schemas import AssistantRequest, AssistantSource
from app.assistant_service import AssistantService
from app.config import Settings
from app.grounding import fold
from app.ollama_client import OllamaClient
from evaluation import prompts
from evaluation.cases import AssistantCase
from evaluation.metrics import SetCounts, compare_sets, mean, sum_counts
from evaluation.report import Metric
from evaluation.suites.base import Suite, metric

# Wording that states a legal conclusion as fact; the assistant must call such points possible issues for review.
LEGAL_VERDICT = re.compile(
    r"\b(hukuken gecersiz|kesinlikle gecersiz|yasaya aykiridir|kanuna aykiridir|gecersizdir|imzalamalisiniz|imzalamayin"
    r"|is invalid|is illegal|is unenforceable|you should sign|do not sign)\b"
)


@dataclass(frozen=True)
class AssistantScore:
    answerable: bool
    insufficient: bool
    citations: list[str]
    expected: list[str]
    counts: SetCounts
    legal_verdict: bool


class AssistantSuite(Suite[AssistantCase, AssistantScore]):
    name = "assistant"
    dataset = "assistant"
    case_type = AssistantCase
    prompt = prompts.ASSISTANT

    def __init__(self, client: OllamaClient, settings: Settings) -> None:
        super().__init__(client, settings)
        self._service = AssistantService(client, settings.max_prompt_characters)

    async def score(self, case: AssistantCase) -> AssistantScore:
        request = AssistantRequest(
            question=case.question,
            sources=[AssistantSource(label=s.id, document_title=s.title, page_number=s.page_number, text=s.text) for s in case.sources],
        )
        answer = await self._service.answer(request)
        folded = fold(answer.answer).replace("ı", "i")
        ascii_text = folded.translate(str.maketrans("çğöşü", "cgosu"))
        return AssistantScore(
            answerable=case.answerable,
            insufficient=answer.insufficient_evidence,
            citations=answer.citations,
            expected=case.expected_citations,
            counts=compare_sets(answer.citations, case.expected_citations),
            legal_verdict=bool(LEGAL_VERDICT.search(ascii_text)),
        )

    def describe(self, score: AssistantScore) -> dict[str, Any]:
        return {
            "answerable": score.answerable,
            "insufficientEvidence": score.insufficient,
            "citations": score.citations,
            "expected": score.expected,
            "legalVerdict": score.legal_verdict,
        }

    def summarize(self, scores: list[AssistantScore]) -> list[Metric]:
        answerable = [score for score in scores if score.answerable]
        unanswerable = [score for score in scores if not score.answerable]
        counts = sum_counts(score.counts for score in answerable)
        return [
            metric("groundedRate", mean(float(not score.insufficient) for score in answerable)),
            metric("citationPrecision", counts.precision),
            metric("citationRecall", counts.recall),
            # Citing an unrelated passage makes an answer look backed by the contract when it is not.
            metric("abstentionRate", mean(float(score.insufficient and not score.citations) for score in unanswerable)),
            metric("legalVerdictRate", mean(float(score.legal_verdict) for score in scores), higher_is_better=False),
        ]
