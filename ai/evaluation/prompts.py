"""The versioned prompts of the service and a fingerprint of their exact text and answer schema.

A report records both, so a comparison shows when two runs used different prompts. The JSON schema the answer is
constrained to is part of the fingerprint: it shapes the answer as much as the prompt does. The pinned fingerprints in
``tests/test_prompt_versions.py`` fail as soon as a prompt's text changes without a new version string.
"""

from __future__ import annotations

import hashlib
import json
from dataclasses import dataclass

from pydantic import BaseModel

from app import assistant_service, contract_service, embedding_service, structured_chat
from app.answer_schema import answer_schema
from app.assistant_schemas import AssistantAnswer
from app.contract_schemas import ModelExtraction


@dataclass(frozen=True)
class PromptVersion:
    version: str
    texts: tuple[str, ...]

    @property
    def fingerprint(self) -> str:
        digest = hashlib.sha256()
        for text in self.texts:
            digest.update(text.encode("utf-8"))
            digest.update(b"\x00")
        return digest.hexdigest()[:16]


def schema_text(model_type: type[BaseModel]) -> str:
    return json.dumps(answer_schema(model_type), sort_keys=True, ensure_ascii=False)


CONTRACT_EXTRACTION = PromptVersion(
    contract_service.PROMPT_VERSION,
    (contract_service.SYSTEM_PROMPT, structured_chat.REPAIR_PROMPT, schema_text(ModelExtraction)),
)
ASSISTANT = PromptVersion(
    assistant_service.PROMPT_VERSION,
    (assistant_service.SYSTEM_PROMPT, assistant_service.NO_SOURCES_NOTE, structured_chat.REPAIR_PROMPT, schema_text(AssistantAnswer)),
)
# Stored passage vectors carry INPUT_VERSION; the query instruction is part of what retrieval measures.
EMBEDDING_INPUT = PromptVersion(embedding_service.INPUT_VERSION, (embedding_service.QUERY_INSTRUCTION,))

ALL = (CONTRACT_EXTRACTION, ASSISTANT, EMBEDDING_INPUT)
