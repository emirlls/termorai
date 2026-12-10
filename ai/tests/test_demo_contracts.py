"""The synthetic demo contracts (demo/contracts) must keep parsing the way docs/DEMO.md describes them."""

from pathlib import Path

import pytest

from app.document_parser import DocumentExtractionError
from app.document_service import extract_document

DEMO = Path(__file__).resolve().parents[2] / "demo" / "contracts"


def _extract(name: str):
    path = DEMO / name
    return extract_document(path.name, path.read_bytes())


def _chunk(result, heading_start: str):
    return next(chunk for chunk in result.chunks if (chunk.section_heading or "").startswith(heading_start))


def test_service_contract_keeps_clauses_on_the_documented_pages():
    result = _extract("01-hizmet-sozlesmesi-v1.pdf")

    assert result.language == "tr"
    assert len(result.pages) == 3
    assert _chunk(result, "3. Süre").page_number == 1
    payment = _chunk(result, "4. Ücret")
    assert payment.page_number == 2
    assert "90 gün" in payment.text
    assert "tek taraflı" in payment.text
    assert "sınırsız" in _chunk(result, "5. Sorumluluk").text


def test_revision_adds_the_data_protection_clause():
    result = _extract("02-hizmet-sozlesmesi-v2.pdf")

    assert "6698" in _chunk(result, "8. Kişisel Verilerin").text
    assert "45 gün" in _chunk(result, "4. Ücret").text


def test_docx_demo_is_english_without_page_numbers():
    result = _extract("04-mutual-nda.docx")

    assert result.language == "en"
    assert all(chunk.page_number is None for chunk in result.chunks)


def test_scanned_demo_has_no_text():
    try:
        result = _extract("06-taranmis-sozlesme.pdf")
    except DocumentExtractionError:
        return
    assert result.chunks == []


@pytest.mark.parametrize("name", sorted(path.name for path in DEMO.iterdir()))
def test_every_demo_file_is_within_limits(name):
    assert (DEMO / name).stat().st_size < 1_000_000
