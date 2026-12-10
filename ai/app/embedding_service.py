"""Turns contract passages and search questions into normalized vectors with the local embedding model."""

from __future__ import annotations

import math

from app.embedding_schemas import EMBEDDING_DIMENSIONS, EmbeddingRequest
from app.ollama_client import LocalModelBadResponse, OllamaClient

INPUT_VERSION = "contract-passage-v1"

# Qwen3 Embedding is instruction-aware: queries carry the task, passages are embedded as they are. Queries are never
# stored, so changing this instruction does not change INPUT_VERSION.
QUERY_INSTRUCTION = "Given a question or search about contracts, retrieve the contract passages that answer it"


def format_input(text: str, input_type: str) -> str:
    text = text.strip()
    return f"Instruct: {QUERY_INSTRUCTION}\nQuery:{text}" if input_type == "query" else text


def normalize_vector(vector: list[float]) -> list[float]:
    """Validates one vector and scales it to unit length, so a dot product is the cosine similarity."""
    if len(vector) != EMBEDDING_DIMENSIONS:
        raise LocalModelBadResponse(f"Embedding model returned {len(vector)} dimensions instead of {EMBEDDING_DIMENSIONS}")
    if not all(isinstance(value, (int, float)) and not isinstance(value, bool) and math.isfinite(value) for value in vector):
        raise LocalModelBadResponse("Embedding model returned a non-numeric value")

    norm = math.sqrt(sum(value * value for value in vector))
    if norm == 0:
        raise LocalModelBadResponse("Embedding model returned a zero vector")
    return [value / norm for value in vector]


class EmbeddingService:
    def __init__(self, client: OllamaClient) -> None:
        self._client = client

    @property
    def model(self) -> str:
        return self._client.embedding_model

    async def embed(self, request: EmbeddingRequest) -> list[list[float]]:
        texts = [format_input(text, request.input_type) for text in request.inputs]
        vectors = await self._client.embed(texts)
        if len(vectors) != len(texts):
            raise LocalModelBadResponse("Embedding model returned a different number of vectors")
        return [normalize_vector(vector) for vector in vectors]
