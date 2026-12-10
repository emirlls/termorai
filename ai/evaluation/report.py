"""The JSON report of one suite run: what was measured, with which model, prompt and dataset version."""

from __future__ import annotations

from datetime import datetime, timezone
from pathlib import Path
from typing import Any

from pydantic import Field

from evaluation.cases import EvaluationModel

REPORT_FORMAT = 1


class Metric(EvaluationModel):
    name: str
    value: float | None
    higher_is_better: bool = True
    # Gated metrics decide whether a comparison is a regression; latency and calibration values are informative.
    gated: bool = True


class DatasetInfo(EvaluationModel):
    name: str
    version: str
    sha256: str
    cases: int


class CaseResult(EvaluationModel):
    case_id: str
    latency_seconds: float
    scores: dict[str, Any] = Field(default_factory=dict)
    error: str | None = None


class EvaluationReport(EvaluationModel):
    format: int = REPORT_FORMAT
    suite: str
    model: str
    prompt_version: str
    prompt_fingerprint: str
    dataset: DatasetInfo
    runtime: dict[str, Any] = Field(default_factory=dict)
    created_at: datetime = Field(default_factory=lambda: datetime.now(timezone.utc))
    metrics: list[Metric]
    cases: list[CaseResult]

    def metric(self, name: str) -> Metric | None:
        return next((metric for metric in self.metrics if metric.name == name), None)

    def to_json(self) -> str:
        return self.model_dump_json(by_alias=True, indent=2)

    def write(self, directory: Path) -> Path:
        directory.mkdir(parents=True, exist_ok=True)
        stamp = self.created_at.strftime("%Y%m%dT%H%M%SZ")
        model = "".join(character if character.isalnum() else "-" for character in self.model)
        path = directory / f"{self.suite}-{model}-{self.prompt_version}-{stamp}.json"
        path.write_text(self.to_json(), encoding="utf-8")
        return path

    @classmethod
    def read(cls, path: Path) -> EvaluationReport:
        return cls.model_validate_json(path.read_bytes())
