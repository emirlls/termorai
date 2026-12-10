"""Loads the labelled datasets listed in ``eval/manifest.json``.

The manifest is the single place that says which file belongs to a suite, its version and its provenance. A dataset
is loaded only if the manifest declares it synthetic and free of personal data: real contracts must never end up in an
evaluation or training set without consent.
"""

from __future__ import annotations

import hashlib
from dataclasses import dataclass
from pathlib import Path
from typing import Generic, Literal, TypeVar

from pydantic import Field, ValidationError

from evaluation.cases import EvaluationCase, EvaluationModel

MANIFEST_FILE = "manifest.json"
DEFAULT_EVAL_DIRECTORY = Path(__file__).resolve().parent.parent / "eval"

C = TypeVar("C", bound=EvaluationCase)


class DatasetError(ValueError):
    """Raised when a manifest or dataset file is missing, invalid or not allowed."""


class DatasetEntry(EvaluationModel):
    file: str = Field(pattern=r"^[a-z0-9_]+\.jsonl$")
    version: str = Field(min_length=1)
    description: str = Field(min_length=1)
    labelled_by: str = Field(min_length=1)
    # Literal types make the manifest itself refuse anything but synthetic, personal-data-free data.
    synthetic: Literal[True]
    contains_personal_data: Literal[False]


class Manifest(EvaluationModel):
    datasets: dict[str, DatasetEntry]


@dataclass(frozen=True)
class Dataset(Generic[C]):
    name: str
    version: str
    sha256: str
    cases: list[C]


def load_manifest(directory: Path = DEFAULT_EVAL_DIRECTORY) -> Manifest:
    path = directory / MANIFEST_FILE
    try:
        return Manifest.model_validate_json(path.read_bytes())
    except FileNotFoundError as error:
        raise DatasetError(f"{path} was not found") from error
    except ValidationError as error:
        raise DatasetError(f"{path} is invalid: {error}") from error


def load_dataset(name: str, case_type: type[C], directory: Path = DEFAULT_EVAL_DIRECTORY) -> Dataset[C]:
    entry = load_manifest(directory).datasets.get(name)
    if entry is None:
        raise DatasetError(f"the manifest has no dataset named {name!r}")

    path = directory / entry.file
    try:
        content = path.read_bytes()
    except FileNotFoundError as error:
        raise DatasetError(f"{path} was not found") from error

    # Hashed with normalized line endings: a Windows checkout (CRLF) and the VDS (LF) must give the same identity,
    # or their reports could never be compared.
    text = content.decode("utf-8").replace("\r\n", "\n")
    cases = _parse_cases(path, text, case_type)
    return Dataset(name, entry.version, hashlib.sha256(text.encode("utf-8")).hexdigest(), cases)


def _parse_cases(path: Path, text: str, case_type: type[C]) -> list[C]:
    cases: list[C] = []
    for number, line in enumerate(text.splitlines(), start=1):
        if not line.strip():
            continue
        try:
            cases.append(case_type.model_validate_json(line))
        except ValidationError as error:
            raise DatasetError(f"{path.name} line {number}: {error}") from error

    if not cases:
        raise DatasetError(f"{path.name} has no cases")
    ids = [case.id for case in cases]
    duplicates = sorted({case_id for case_id in ids if ids.count(case_id) > 1})
    if duplicates:
        raise DatasetError(f"{path.name} repeats case ids: {', '.join(duplicates)}")
    return cases
