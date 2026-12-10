"""One schema-constrained model call with a single repair attempt, shared by the structured endpoints."""

from __future__ import annotations

from typing import TypeVar

from pydantic import BaseModel, ValidationError

from app.answer_schema import answer_schema
from app.ollama_client import LocalModelBadResponse, OllamaClient

T = TypeVar("T", bound=BaseModel)

REPAIR_PROMPT = """Your previous answer was not valid for the required JSON schema ({error}).
Answer again with only the corrected JSON object for the same request."""


async def chat_structured(
    client: OllamaClient,
    messages: list[dict[str, str]],
    model_type: type[T],
    *,
    temperature: float,
    failure_detail: str,
) -> T:
    """Asks for JSON matching ``model_type``; an invalid answer is sent back once with the validation error."""
    schema = answer_schema(model_type)
    answer = await client.chat(messages, temperature=temperature, json_schema=schema)
    try:
        return _read(answer, model_type)
    except ValueError as error:
        repair = messages + [
            {"role": "assistant", "content": answer},
            {"role": "user", "content": REPAIR_PROMPT.format(error=str(error).replace("\n", " ")[:500])},
        ]
        repaired = await client.chat(repair, temperature=temperature, json_schema=schema)
        try:
            return _read(repaired, model_type)
        except ValueError as repeated_error:
            raise LocalModelBadResponse(failure_detail) from repeated_error


def _read(answer: str, model_type: type[T]) -> T:
    try:
        return model_type.model_validate_json(answer)
    except ValidationError as error:
        raise ValueError(str(error)) from error
