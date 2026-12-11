"""The versioned prompts of the service and a fingerprint of their exact text and answer schema.

A report records both, so a comparison shows when two runs used different prompts. The JSON schema the answer is
constrained to is part of the fingerprint: it shapes the answer as much as the prompt does. The pinned fingerprints in
``tests/test_prompt_versions.py`` fail as soon as a prompt's text changes without a new version string.
"""

from __future__ import annotations

import hashlib
import json
from dataclasses import dataclass
from pathlib import Path

from pydantic import BaseModel

from app import assistant_service, contract_service, embedding_service, field_rules, obligation_rules, structured_chat
from app.answer_schema import answer_schema
from app.assistant_schemas import AssistantAnswer
from app.contract_schemas import ModelClauseList, ModelFieldList, ModelObligationList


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
    (
        contract_service.FIELDS_PROMPT,
        contract_service.CLAUSES_PROMPT,
        contract_service.OBLIGATIONS_PROMPT,
        structured_chat.REPAIR_PROMPT,
        schema_text(ModelFieldList),
        schema_text(ModelClauseList),
        schema_text(ModelObligationList),
        # The hints and topic groups are part of what the model is asked; the patterns decide values without it.
        json.dumps(field_rules.FIELD_HINTS, sort_keys=True, ensure_ascii=False),
        json.dumps(field_rules.FIELD_GROUPS, sort_keys=True, ensure_ascii=False),
        json.dumps(field_rules.GROUP_KEYWORDS, sort_keys=True, ensure_ascii=False),
        json.dumps(field_rules.SUPPORT_KEYWORDS, sort_keys=True, ensure_ascii=False),
        Path(field_rules.__file__).read_text(encoding="utf-8").replace("\r\n", "\n"),
        # Which passages are sent for obligations and how a date rule is read from a quote.
        Path(obligation_rules.__file__).read_text(encoding="utf-8").replace("\r\n", "\n"),
    ),
)
ASSISTANT = PromptVersion(
    assistant_service.PROMPT_VERSION,
    (assistant_service.SYSTEM_PROMPT, assistant_service.NO_SOURCES_NOTE, structured_chat.REPAIR_PROMPT, schema_text(AssistantAnswer)),
)
# Stored passage vectors carry INPUT_VERSION; the query instruction is part of what retrieval measures.
EMBEDDING_INPUT = PromptVersion(embedding_service.INPUT_VERSION, (embedding_service.QUERY_INSTRUCTION,))

ALL = (CONTRACT_EXTRACTION, ASSISTANT, EMBEDDING_INPUT)
