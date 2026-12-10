import pytest

from app.chunker import MAX_CHARACTERS, build_chunks, is_heading, split_long
from app.document_parser import LOW_TEXT_DENSITY, DocumentExtractionError, Paragraph, parse_document
from app.document_service import extract_document
from app.language import detect_language
from tests.documents import SERVICE_AGREEMENT_PAGES, docx, pdf


def test_a_pdf_is_split_into_chunks_that_keep_page_and_section() -> None:
    result = extract_document("hizmet.pdf", pdf(*SERVICE_AGREEMENT_PAGES))

    assert [page.page_number for page in result.pages] == [1, 2]
    headings = [(chunk.page_number, chunk.section_heading) for chunk in result.chunks]
    assert headings == [(1, "1. Taraflar"), (1, "2. Sure"), (2, "3. Odeme"), (2, "4. Sorumluluk")]
    # Wrapped lines of one sentence become one paragraph.
    assert result.chunks[0].text == "Bu sozlesme Ornek Yazilim A.S. ile Deneme Lojistik Ltd. Sti. arasinda imzalanmistir."
    assert [chunk.index for chunk in result.chunks] == [0, 1, 2, 3]
    assert all(len(chunk.content_hash) == 64 for chunk in result.chunks)
    liability = result.chunks[3]
    assert result.pages[1].text[liability.start_offset:liability.end_offset] == liability.text


def test_a_chunk_keeps_its_section_heading_on_the_next_page() -> None:
    result = extract_document("x.pdf", pdf(["5. Gizlilik", "Taraflar ticari sirlari aciklamaz."], ["Bu yukumluluk iki yil surer."]))

    assert [(c.page_number, c.section_heading) for c in result.chunks] == [(1, "5. Gizlilik"), (2, "5. Gizlilik")]


def test_a_docx_has_no_page_numbers_and_uses_heading_styles() -> None:
    result = extract_document("nda.docx", docx(("Heading1", "Gizli Bilgi"), "Taraflar işbu sözleşme ile birbirlerinin ticari sırlarını açıklamaz."))

    assert result.pages[0].page_number is None
    assert result.chunks[0].section_heading == "Gizli Bilgi"
    assert result.chunks[0].page_number is None
    assert result.language == "tr"


def test_a_pdf_without_a_text_layer_has_no_chunks_and_is_flagged() -> None:
    result = extract_document("scan.pdf", pdf([]))

    assert result.chunks == []
    assert result.warnings == [LOW_TEXT_DENSITY]


@pytest.mark.parametrize(
    ("name", "content", "code"),
    [
        ("x.pdf", b"PK\x03\x04not a pdf", "unsupported_document"),
        ("x.docx", b"%PDF-1.4", "unsupported_document"),
        ("x.pdf", b"%PDF-1.4 broken", "invalid_document"),
        ("x.docx", b"PK\x03\x04broken", "invalid_document"),
    ],
)
def test_unreadable_files_are_refused_with_a_code(name: str, content: bytes, code: str) -> None:
    with pytest.raises(DocumentExtractionError, match=code):
        parse_document(name, content)


def test_a_docx_with_an_entity_declaration_is_refused() -> None:
    content = docx("x").replace(b"word/document.xml", b"word/document.xml")
    import io
    import zipfile

    buffer = io.BytesIO()
    with zipfile.ZipFile(io.BytesIO(content)) as source, zipfile.ZipFile(buffer, "w", zipfile.ZIP_DEFLATED) as target:
        for item in source.infolist():
            data = source.read(item)
            if item.filename == "word/document.xml":
                data = b"<!DOCTYPE x [<!ENTITY a 'b'>]>" + data
            target.writestr(item, data)

    with pytest.raises(DocumentExtractionError, match="invalid_document"):
        parse_document("x.docx", buffer.getvalue())


@pytest.mark.parametrize(
    ("text", "heading"),
    [
        ("1. Taraflar", True),
        ("MADDE 5 - SÜRE", True),
        ("Article 7 Confidentiality", True),
        ("GENEL HÜKÜMLER", True),
        ("1. Hizmet bedeli fatura tarihinden itibaren 90 gün içinde ödenir ve gecikme faizi uygulanır", False),
        ("Taraflar aşağıdaki hususlarda anlaşmıştır.", False),
    ],
)
def test_headings_are_recognized(text: str, heading: bool) -> None:
    assert is_heading(Paragraph(1, text)) is heading


def test_long_paragraphs_are_split_at_sentence_ends() -> None:
    text = " ".join(f"Cümle numarası {i} burada biter." for i in range(200))

    pieces = split_long(text)

    assert all(len(piece) <= MAX_CHARACTERS for piece in pieces)
    assert all(piece.endswith(".") for piece in pieces)
    assert " ".join(pieces) == text


def test_chunks_never_exceed_the_embedding_input_limit() -> None:
    paragraphs = [Paragraph(1, "kelime " * 900)]

    chunks = build_chunks(paragraphs, {1: paragraphs[0].text})

    assert chunks and all(len(chunk.text) <= MAX_CHARACTERS for chunk in chunks)


@pytest.mark.parametrize(
    ("text", "language"),
    [
        ("İşbu sözleşme taraflar arasında imzalanmış olup bu madde ile yürürlüğe girer.", "tr"),
        ("This agreement shall be governed by the laws of the parties and the terms of this contract.", "en"),
        ("123 456", None),
    ],
)
def test_the_language_is_guessed(text: str, language: str | None) -> None:
    assert detect_language(text) == language
