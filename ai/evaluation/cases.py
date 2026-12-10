"""Typed, validated shapes of the labelled cases in ``eval/*.jsonl``: one model per suite."""

from __future__ import annotations

from typing import Literal

from pydantic import BaseModel, ConfigDict, Field, model_validator

from app.api_model import to_camel_case


class EvaluationModel(BaseModel):
    model_config = ConfigDict(extra="forbid", alias_generator=to_camel_case, populate_by_name=True, frozen=True)


class EvaluationCase(EvaluationModel):
    id: str = Field(min_length=1, max_length=80, pattern=r"^[a-z0-9][a-z0-9-]*$")


class ContractPassage(EvaluationModel):
    index: int = Field(ge=0)
    page_number: int | None = Field(default=None, ge=1)
    section_heading: str | None = None
    text: str = Field(min_length=1)


class ExpectedField(EvaluationModel):
    key: str = Field(min_length=1)
    value: str = Field(min_length=1)
    # exact: the normalized value must be equal (dates, numbers, booleans, codes);
    # contains: the normalized expected text must appear in the value (free-text fields such as GoverningLaw).
    match: Literal["exact", "contains"] = "exact"
    page_number: int | None = None


class ExtractionCase(EvaluationCase):
    language: Literal["tr", "en"]
    passages: list[ContractPassage] = Field(min_length=1)
    expected: list[ExpectedField] = Field(default_factory=list)
    # Fields the passages do not state (or only let one compute): returning any of them is a hallucination.
    absent: list[str] = Field(default_factory=list)

    @model_validator(mode="after")
    def validate_keys(self) -> ExtractionCase:
        expected = [field.key for field in self.expected]
        if len(set(expected)) != len(expected) or set(expected) & set(self.absent):
            raise ValueError("expected keys must be unique and never also absent")
        if len({p.index for p in self.passages}) != len(self.passages):
            raise ValueError("passage indexes must be unique")
        return self


class Passage(EvaluationModel):
    id: str = Field(min_length=1)
    title: str = Field(default="Sözleşme", min_length=1)
    page_number: int | None = Field(default=None, ge=1)
    text: str = Field(min_length=1)


class RetrievalCase(EvaluationCase):
    query: str = Field(min_length=1)
    passages: list[Passage] = Field(min_length=2)
    relevant: list[str] = Field(min_length=1)

    @model_validator(mode="after")
    def validate_relevant(self) -> RetrievalCase:
        ids = [passage.id for passage in self.passages]
        if len(set(ids)) != len(ids) or not set(self.relevant) <= set(ids):
            raise ValueError("passage ids must be unique and every relevant id must be a passage")
        return self


class AssistantCase(EvaluationCase):
    question: str = Field(min_length=1)
    sources: list[Passage] = Field(default_factory=list)
    # Empty when the sources do not answer the question: the assistant must abstain and cite none of them.
    expected_citations: list[str] = Field(default_factory=list)

    @model_validator(mode="after")
    def validate_citations(self) -> AssistantCase:
        ids = {source.id for source in self.sources}
        if not set(self.expected_citations) <= ids or not all(i.startswith("S") for i in ids):
            raise ValueError("source ids are labels such as S1 and every expected citation must be one of them")
        return self

    @property
    def answerable(self) -> bool:
        return bool(self.expected_citations)
