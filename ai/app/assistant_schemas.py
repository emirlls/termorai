from pydantic import Field, field_validator, model_validator

from app.api_model import ApiModel, limited_list, limited_text, not_blank

MAX_QUESTION_CHARACTERS = 2_000
MAX_HISTORY_TURNS = 6
MAX_HISTORY_CHARACTERS = 4_000
MAX_SOURCES = 12
MAX_SOURCE_CHARACTERS = 8_000
MAX_ANSWER_CHARACTERS = 4_000
SOURCE_LABEL_PATTERN = r"^S([1-9]|1[0-2])$"


class AssistantTurn(ApiModel):
    question: str = Field(min_length=1, max_length=MAX_QUESTION_CHARACTERS)
    answer: str = Field(max_length=MAX_HISTORY_CHARACTERS)


class AssistantSource(ApiModel):
    # Short labels the answer cites ("S1"); the API maps them back to the chunk, document and page.
    label: str = Field(pattern=SOURCE_LABEL_PATTERN)
    document_title: str = Field(min_length=1, max_length=300)
    page_number: int | None = Field(default=None, ge=1)
    section_heading: str | None = Field(default=None, max_length=512)
    text: str = Field(min_length=1, max_length=MAX_SOURCE_CHARACTERS)


class AssistantRequest(ApiModel):
    question: str = Field(min_length=1, max_length=MAX_QUESTION_CHARACTERS)
    language: str | None = Field(default=None, max_length=16)
    history: list[AssistantTurn] = Field(default_factory=list, max_length=MAX_HISTORY_TURNS)
    sources: list[AssistantSource] = Field(default_factory=list, max_length=MAX_SOURCES)

    @field_validator("question")
    @classmethod
    def validate_question(cls, value: str) -> str:
        return not_blank(value)

    @model_validator(mode="after")
    def validate_unique_sources(self) -> "AssistantRequest":
        if len({source.label for source in self.sources}) != len(self.sources):
            raise ValueError("source labels must be unique")
        return self


class AssistantAnswer(ApiModel):
    """What the model writes: the answer, whether the passages were enough, and the labels it used."""

    answer: limited_text(MAX_ANSWER_CHARACTERS)
    insufficient_evidence: bool
    citations: limited_list(str, MAX_SOURCES) = Field(default_factory=list)


class AssistantResponse(ApiModel):
    model: str
    prompt_version: str
    answer: str
    # True when the passages do not support an answer, or the answer cites none of them: the client must show it
    # as not based on the documents.
    insufficient_evidence: bool
    citations: list[str]
