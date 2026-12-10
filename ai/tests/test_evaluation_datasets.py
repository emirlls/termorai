import json
from pathlib import Path

import pytest

from evaluation.cases import AssistantCase, ExtractionCase, RetrievalCase
from evaluation.datasets import DatasetError, load_dataset, load_manifest
from evaluation.suites import SUITES

LINE = json.dumps({"id": "c1", "language": "tr", "passages": [{"index": 0, "text": "Metin"}], "expected": [], "absent": []})


def write_manifest(directory: Path, **overrides) -> None:
    entry = {"file": "extraction_cases.jsonl", "version": "1", "description": "x", "labelledBy": "manual",
             "synthetic": True, "containsPersonalData": False} | overrides
    (directory / "manifest.json").write_text(json.dumps({"datasets": {"extraction": entry}}), encoding="utf-8")


def test_every_shipped_dataset_loads_with_its_suite() -> None:
    for suite in SUITES.values():
        dataset = load_dataset(suite.dataset, suite.case_type)
        assert dataset.cases and len(dataset.sha256) == 64


def test_the_manifest_refuses_data_that_is_not_synthetic(tmp_path: Path) -> None:
    write_manifest(tmp_path, synthetic=False)

    with pytest.raises(DatasetError):
        load_manifest(tmp_path)


def test_the_manifest_refuses_personal_data(tmp_path: Path) -> None:
    write_manifest(tmp_path, containsPersonalData=True)

    with pytest.raises(DatasetError):
        load_manifest(tmp_path)


def test_repeated_case_ids_are_refused(tmp_path: Path) -> None:
    write_manifest(tmp_path)
    (tmp_path / "extraction_cases.jsonl").write_text(LINE + "\n" + LINE + "\n", encoding="utf-8")

    with pytest.raises(DatasetError, match="repeats"):
        load_dataset("extraction", ExtractionCase, tmp_path)


def test_line_endings_do_not_change_the_dataset_identity(tmp_path: Path) -> None:
    write_manifest(tmp_path)
    path = tmp_path / "extraction_cases.jsonl"
    path.write_bytes((LINE + "\n").encode())
    unix = load_dataset("extraction", ExtractionCase, tmp_path).sha256
    path.write_bytes((LINE + "\r\n").encode())

    assert load_dataset("extraction", ExtractionCase, tmp_path).sha256 == unix


def test_a_field_cannot_be_both_expected_and_absent() -> None:
    with pytest.raises(ValueError):
        ExtractionCase.model_validate({"id": "c", "language": "tr", "passages": [{"index": 0, "text": "x"}],
                                       "expected": [{"key": "EndDate", "value": "2026-01-01"}], "absent": ["EndDate"]})


def test_relevant_ids_and_citations_must_name_given_passages() -> None:
    with pytest.raises(ValueError):
        RetrievalCase.model_validate({"id": "r", "query": "q", "passages": [{"id": "a", "text": "x"}, {"id": "b", "text": "y"}], "relevant": ["c"]})
    with pytest.raises(ValueError):
        AssistantCase.model_validate({"id": "a", "question": "q", "sources": [{"id": "S1", "text": "x"}], "expectedCitations": ["S2"]})
