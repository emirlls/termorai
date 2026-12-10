"""The base of every request and response model: camelCase on the wire, unknown properties refused."""

from __future__ import annotations

from collections.abc import Callable
from typing import Annotated, Any

from pydantic import BaseModel, BeforeValidator, ConfigDict, Field


def to_camel_case(value: str) -> str:
    first, *rest = value.split("_")
    return first + "".join(part.capitalize() for part in rest)


class ApiModel(BaseModel):
    model_config = ConfigDict(extra="forbid", alias_generator=to_camel_case, populate_by_name=True)


def shorten(limit: int) -> Callable[[Any], Any]:
    """Cuts text that runs over at a sentence or word end, so a quote stays a quote of the source."""

    def apply(value: Any) -> Any:
        if not isinstance(value, str) or len(value) <= limit:
            return value
        head = value[:limit]
        sentence_end = head.rfind(".")
        if sentence_end > limit // 2:
            return head[: sentence_end + 1]
        word_end = head.rfind(" ")
        return (head[:word_end] if word_end > 0 else head).rstrip()

    return apply


def limited_text(limit: int) -> Any:
    """Model output text: shortened instead of rejected when a small model writes too much."""
    return Annotated[str, BeforeValidator(shorten(limit)), Field(max_length=limit)]


def limited_list(item: Any, count: int) -> Any:
    return Annotated[
        list[item], BeforeValidator(lambda value: value[:count] if isinstance(value, list) else value), Field(max_length=count)
    ]


def not_blank(value: str) -> str:
    if not value.strip():
        raise ValueError("value cannot be blank")
    return value
