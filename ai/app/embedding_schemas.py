from typing import Literal

from pydantic import Field, field_validator

from app.api_model import ApiModel

# Fixed by the API's vector column (pgvector vector(1024)); another model must produce the same size.
EMBEDDING_DIMENSIONS = 1024
MAX_INPUTS = 64
MAX_INPUT_CHARACTERS = 2_000


class EmbeddingRequest(ApiModel):
    # query: a search or a question; document: a contract passage to store.
    input_type: Literal["query", "document"]
    inputs: list[str] = Field(min_length=1, max_length=MAX_INPUTS)

    @field_validator("inputs")
    @classmethod
    def validate_inputs(cls, values: list[str]) -> list[str]:
        if any(not value.strip() or len(value) > MAX_INPUT_CHARACTERS for value in values):
            raise ValueError(f"inputs must be non-blank and at most {MAX_INPUT_CHARACTERS} characters")
        return values


class EmbeddingModelInfo(ApiModel):
    model: str
    input_version: str
    dimensions: int


class EmbeddingResponse(ApiModel):
    model: str
    # Changes whenever the text sent to the model for stored passages changes; stored vectors of another input
    # version or model are not comparable and are recomputed by the API.
    input_version: str
    dimensions: int
    embeddings: list[list[float]]
