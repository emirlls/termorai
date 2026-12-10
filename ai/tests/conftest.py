from __future__ import annotations

import json
from collections.abc import Callable

import httpx
import pytest

from app.config import Settings
from app.ollama_client import OllamaClient

Handler = Callable[[httpx.Request], httpx.Response]


def ollama_embeddings(*vectors: list[float]) -> httpx.Response:
    return httpx.Response(200, json={"model": "qwen3-embedding:0.6b", "embeddings": [list(vector) for vector in vectors]})


def unit_vector(index: int, dimensions: int = 1024, scale: float = 1.0) -> list[float]:
    vector = [0.0] * dimensions
    vector[index] = scale
    return vector


def ollama_answer(content: str | dict) -> httpx.Response:
    text = content if isinstance(content, str) else json.dumps(content, ensure_ascii=False)
    return httpx.Response(200, json={"model": "qwen3:4b", "message": {"role": "assistant", "content": text}})


class FakeOllama:
    """Answers queued responses in order and records the request bodies."""

    def __init__(self, *responses: httpx.Response | Handler) -> None:
        self.responses = list(responses)
        self.requests: list[dict] = []

    def __call__(self, request: httpx.Request) -> httpx.Response:
        if request.url.path == "/api/tags":
            return httpx.Response(200, json={"models": [{"name": "qwen3:4b"}, {"name": "qwen3-embedding:0.6b"}]})
        self.requests.append(json.loads(request.content))
        response = self.responses.pop(0)
        return response(request) if callable(response) else response


@pytest.fixture
def settings() -> Settings:
    return Settings(base_url="http://ollama:11434", model="qwen3:4b", timeout_seconds=10)


@pytest.fixture
def make_client(settings: Settings):
    def factory(fake: FakeOllama) -> OllamaClient:
        return OllamaClient(settings, transport=httpx.MockTransport(fake))

    return factory
