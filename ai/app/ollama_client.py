"""A single shared client for the local Ollama runtime.

Generations are serialised by a semaphore and bounded by one deadline per request, and every runtime failure is
turned into a :class:`LocalModelError` that the API maps to a status code the .NET side knows how to retry.
"""

from __future__ import annotations

import asyncio
import re
from typing import Any

import httpx

from app.config import Settings

THINK_BLOCK = re.compile(r"<think>.*?</think>", re.DOTALL | re.IGNORECASE)


class LocalModelError(Exception):
    """A runtime failure, carrying the HTTP status returned to the API."""

    status_code = 502

    def __init__(self, detail: str) -> None:
        super().__init__(detail)
        self.detail = detail


class LocalModelUnavailable(LocalModelError):
    status_code = 503


class LocalModelTimeout(LocalModelError):
    status_code = 504


class LocalModelBadResponse(LocalModelError):
    status_code = 502


class LocalModelAnswerCutOff(LocalModelBadResponse):
    """A JSON answer stopped at the output limit: it cannot be valid, and asking again would only hit the limit again."""


def strip_thinking(content: str) -> str:
    """Removes reasoning blocks some models emit even with thinking disabled."""
    without_blocks = THINK_BLOCK.sub("", content)
    # An unterminated block (generation cut by num_predict) leaves no usable answer before it.
    if "<think>" in without_blocks.lower():
        without_blocks = without_blocks[: without_blocks.lower().index("<think>")]
    return without_blocks.strip()


class OllamaClient:
    def __init__(self, settings: Settings, transport: httpx.AsyncBaseTransport | None = None) -> None:
        self._settings = settings
        self._semaphore = asyncio.Semaphore(settings.max_concurrency)
        self._http = httpx.AsyncClient(
            base_url=settings.base_url,
            transport=transport,
            # The request deadline is enforced by the caller; only connecting has its own short limit.
            timeout=httpx.Timeout(None, connect=settings.connect_timeout_seconds),
        )

    @property
    def model(self) -> str:
        return self._settings.model

    async def close(self) -> None:
        await self._http.aclose()

    @property
    def embedding_model(self) -> str:
        return self._settings.embedding_model

    async def missing_models(self) -> list[str]:
        """The configured models the runtime does not have; every model when the runtime cannot be reached."""
        wanted = [self._settings.model, self._settings.embedding_model]
        try:
            response = await self._http.get("/api/tags", timeout=5)
            response.raise_for_status()
            payload = response.json()
        except (httpx.HTTPError, ValueError):
            return wanted

        models = payload.get("models", []) if isinstance(payload, dict) else []
        names = {model.get("name") for model in models if isinstance(model, dict)}
        return [name for name in wanted if name not in names and not (":" not in name and f"{name}:latest" in names)]

    async def chat(
        self,
        messages: list[dict[str, str]],
        *,
        temperature: float,
        json_schema: dict[str, Any] | None = None,
    ) -> str:
        """Runs one generation and returns the answer text. Must be called inside the request deadline."""
        payload: dict[str, Any] = {
            "model": self._settings.model,
            "messages": messages,
            "stream": False,
            "keep_alive": self._settings.keep_alive,
            "options": {
                "temperature": temperature,
                "num_ctx": self._settings.num_ctx,
                "num_predict": self._settings.num_predict,
                **self._thread_option(),
            },
        }
        if self._settings.think is not None:
            payload["think"] = self._settings.think
        if json_schema is not None:
            payload["format"] = json_schema

        data = await self._post("/api/chat", payload)
        if json_schema is not None and data.get("done_reason") == "length":
            raise LocalModelAnswerCutOff("Local model answer reached the output limit")
        message = data.get("message")
        content = message.get("content") if isinstance(message, dict) else None
        if not isinstance(content, str):
            raise LocalModelBadResponse("Local model returned an invalid response")

        answer = strip_thinking(content)
        if not answer:
            raise LocalModelBadResponse("Local model returned an empty answer")
        return answer

    async def embed(self, inputs: list[str]) -> list[list[float]]:
        """Embeds every input with the embedding model, in input order. Must be called inside the request deadline."""
        payload: dict[str, Any] = {
            "model": self._settings.embedding_model,
            "input": inputs,
            "truncate": True,
            "keep_alive": self._settings.keep_alive,
            "options": {"num_ctx": self._settings.embedding_num_ctx, **self._thread_option()},
        }

        data = await self._post("/api/embed", payload)
        embeddings = data.get("embeddings")
        if not isinstance(embeddings, list) or not all(isinstance(vector, list) for vector in embeddings):
            raise LocalModelBadResponse("Local model returned invalid embeddings")
        return embeddings

    def _thread_option(self) -> dict[str, int]:
        return {} if self._settings.num_thread is None else {"num_thread": self._settings.num_thread}

    async def _post(self, path: str, payload: dict[str, Any]) -> dict[str, Any]:
        # One runtime call at a time, generations and embeddings alike: on a CPU they only slow each other down.
        async with self._semaphore:
            try:
                response = await self._http.post(path, json=payload)
            except httpx.TimeoutException as exception:
                raise LocalModelTimeout("Local model request timed out") from exception
            except httpx.HTTPError as exception:
                raise LocalModelUnavailable("Local model runtime is unavailable") from exception

        if response.status_code == 404:
            # Ollama answers 404 when the model has not been pulled yet; pulling it fixes the problem.
            raise LocalModelUnavailable("Local model is not installed")
        if response.status_code >= 500 or response.status_code == 429:
            raise LocalModelUnavailable("Local model runtime is busy or failing")
        if response.status_code >= 400:
            raise LocalModelBadResponse("Local model runtime rejected the request")

        try:
            data = response.json()
        except ValueError as exception:
            raise LocalModelBadResponse("Local model returned invalid JSON") from exception
        if not isinstance(data, dict):
            raise LocalModelBadResponse("Local model returned an invalid response")
        return data
