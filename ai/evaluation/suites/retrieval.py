"""Passage retrieval with the embedding model: the semantic half of hybrid search and of the assistant's RAG step."""

from __future__ import annotations

from dataclasses import dataclass
from typing import Any

from app.config import Settings
from app.embedding_schemas import EmbeddingRequest
from app.embedding_service import EmbeddingService
from app.ollama_client import OllamaClient
from evaluation import prompts
from evaluation.cases import RetrievalCase
from evaluation.metrics import dot, mean, precision_at, recall_at, reciprocal_rank
from evaluation.report import Metric
from evaluation.suites.base import Suite, metric

RECALL_DEPTH = 3


@dataclass(frozen=True)
class RetrievalScore:
    ranked: list[str]
    relevant: set[str]


class RetrievalSuite(Suite[RetrievalCase, RetrievalScore]):
    name = "retrieval"
    dataset = "retrieval"
    case_type = RetrievalCase
    prompt = prompts.EMBEDDING_INPUT

    def __init__(self, client: OllamaClient, settings: Settings) -> None:
        super().__init__(client, settings)
        self._service = EmbeddingService(client)

    @property
    def model(self) -> str:
        return self._service.model

    async def score(self, case: RetrievalCase) -> RetrievalScore:
        query = await self._service.embed(EmbeddingRequest(input_type="query", inputs=[case.query]))
        documents = await self._service.embed(EmbeddingRequest(input_type="document", inputs=[p.text for p in case.passages]))
        similarities = {passage.id: dot(query[0], vector) for passage, vector in zip(case.passages, documents, strict=True)}
        ranked = sorted(similarities, key=lambda passage_id: similarities[passage_id], reverse=True)
        return RetrievalScore(ranked, set(case.relevant))

    def describe(self, score: RetrievalScore) -> dict[str, Any]:
        return {"ranked": score.ranked, "relevant": sorted(score.relevant)}

    def summarize(self, scores: list[RetrievalScore]) -> list[Metric]:
        return [
            metric("mrr", mean(reciprocal_rank(s.ranked, s.relevant) for s in scores)),
            metric("precisionAt1", mean(precision_at(s.ranked, s.relevant, 1) for s in scores)),
            metric(f"recallAt{RECALL_DEPTH}", mean(recall_at(s.ranked, s.relevant, RECALL_DEPTH) for s in scores)),
        ]
