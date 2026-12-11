from typing import Literal

from pydantic import Field, field_validator, model_validator

from app.api_model import ApiModel, limited_list, limited_text, not_blank

MAX_FIELDS = 64
MAX_PASSAGES = 2_000
MAX_PASSAGE_CHARACTERS = 8_000
VALUE_MAX_LENGTH = 300
EVIDENCE_MAX_LENGTH = 200
# What the model may write as a quote; kept short because every output token costs seconds on a CPU-only server.
MODEL_EVIDENCE_MAX_LENGTH = 120
EXCERPT_MAX_LENGTH = 300
MAX_CLAUSES = 15
MAX_OBLIGATIONS = 12
OBLIGATION_TITLE_MAX_LENGTH = 120
# A quote long enough to hold the whole duty with its deadline ("... within 10 business days after delivery").
OBLIGATION_EVIDENCE_MAX_LENGTH = 300
MODEL_OBLIGATION_EVIDENCE_MAX_LENGTH = 200
PARTY_MAX_LENGTH = 80
RULE_TEXT_MAX_LENGTH = 200

Quality = Literal["low", "medium", "high"]
ClauseType = Literal[
    "Term", "Renewal", "Termination", "Payment", "PriceAdjustment", "Penalty", "Liability", "Indemnity",
    "Confidentiality", "DataProtection", "IntellectualProperty", "GoverningLaw", "Assignment", "ForceMajeure",
    "DisputeResolution", "Other",
]

ObligationCategory = Literal[
    "Renewal", "Termination", "Pricing", "Payment", "Delivery", "Sla", "Reporting", "Maintenance", "Compliance",
    "Penalties", "Confidentiality", "Insurance", "Audit", "Other",
]
Recurrence = Literal["None", "Monthly", "Quarterly", "Yearly"]
Anchor = Literal["FixedDate", "StartDate", "EffectiveDate", "EndDate", "Event"]
OffsetUnit = Literal["Days", "BusinessDays", "Months"]
# What a reviewer should check: no date in the clause, a date counted from an event whose date is unknown, a
# deadline in hours (tracked by date only), a quote that matched loosely, no clear party.
Ambiguity = Literal["NoDate", "UnresolvedReference", "HoursDeadline", "LooseQuote", "PartyUnclear"]


class FieldSpec(ApiModel):
    key: str = Field(pattern=r"^[A-Za-z][A-Za-z0-9]{0,63}$")
    type: str = Field(min_length=1, max_length=32)
    description: str = Field(min_length=1, max_length=500)


class Passage(ApiModel):
    index: int = Field(ge=0)
    page_number: int | None = Field(default=None, ge=1)
    section_heading: str | None = Field(default=None, max_length=512)
    text: str = Field(min_length=1, max_length=MAX_PASSAGE_CHARACTERS)

    @field_validator("text")
    @classmethod
    def validate_text(cls, value: str) -> str:
        return not_blank(value)


class ContractExtractionRequest(ApiModel):
    schema_version: str = Field(min_length=1, max_length=64)
    language: str | None = Field(default=None, max_length=16)
    fields: list[FieldSpec] = Field(min_length=1, max_length=MAX_FIELDS)
    passages: list[Passage] = Field(min_length=1, max_length=MAX_PASSAGES)

    @model_validator(mode="after")
    def validate_unique(self) -> "ContractExtractionRequest":
        if len({field.key for field in self.fields}) != len(self.fields):
            raise ValueError("field keys must be unique")
        if len({passage.index for passage in self.passages}) != len(self.passages):
            raise ValueError("passage indexes must be unique")
        return self


class ModelField(ApiModel):
    """One value as the model writes it: the passage id it read it from and a short verbatim quote."""

    key: str = Field(max_length=64)
    value: limited_text(VALUE_MAX_LENGTH) | None = None
    evidence: limited_text(MODEL_EVIDENCE_MAX_LENGTH) | None = None
    passage: int | None = None
    quality: Quality | None = None


class ModelClause(ApiModel):
    """A notable clause as the model names it: its type and passage only; the excerpt is cut from that passage."""

    clause_type: ClauseType
    passage: int
    quality: Quality | None = None


class ModelObligation(ApiModel):
    """A duty as the model names it: its category, a short title, who must do it and a verbatim quote."""

    category: ObligationCategory
    title: limited_text(OBLIGATION_TITLE_MAX_LENGTH)
    party: limited_text(PARTY_MAX_LENGTH) | None = None
    evidence: limited_text(MODEL_OBLIGATION_EVIDENCE_MAX_LENGTH)
    passage: int
    quality: Quality | None = None


class ModelObligationList(ApiModel):
    obligations: limited_list(ModelObligation, MAX_OBLIGATIONS) = Field(default_factory=list)


class ModelFieldList(ApiModel):
    fields: limited_list(ModelField, MAX_FIELDS) = Field(default_factory=list)


class ModelClauseList(ApiModel):
    clauses: limited_list(ModelClause, MAX_CLAUSES) = Field(default_factory=list)


class ExtractedField(ApiModel):
    key: str
    value: str
    evidence: str
    page_number: int | None
    chunk_index: int
    quality: Quality


class ExtractedClause(ApiModel):
    clause_type: ClauseType
    heading: str | None
    excerpt: str
    page_number: int | None
    chunk_index: int
    quality: Quality


class ExtractedObligation(ApiModel):
    """A suggested obligation tied to the contract's words. Never an obligation by itself: a person approves it."""

    category: ObligationCategory
    title: str
    obligated_party: str | None
    evidence: str
    heading: str | None
    clause_number: str | None
    page_number: int | None
    chunk_index: int
    quality: Quality
    recurrence: Recurrence
    anchor: Anchor | None
    offset_value: int | None
    offset_unit: OffsetUnit | None
    fixed_date: str | None
    reference_event: str | None
    rule_text: str | None
    ambiguities: list[Ambiguity]


class ContractExtractionResponse(ApiModel):
    model: str
    prompt_version: str
    schema_version: str
    # True when passages did not fit in the prompt: fields only in the part left out are reported as not found.
    truncated: bool
    fields: list[ExtractedField]
    clauses: list[ExtractedClause]
    obligations: list[ExtractedObligation] = Field(default_factory=list)
    # The obligation step failed (the model answered twice with invalid JSON); fields and clauses are still valid.
    obligations_failed: bool = False
