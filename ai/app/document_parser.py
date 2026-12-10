"""Reads the text layer of a PDF (page by page) or a DOCX (paragraph by paragraph) without running anything it holds.

Only text is read: no OCR, no images, no macros. Limits keep a crafted file from exhausting memory or time; a file
that breaks them is refused instead of being read in part, except for text past MAX_TOTAL_CHARACTERS, which is cut
and reported as truncated.
"""

from __future__ import annotations

from dataclasses import dataclass
from io import BytesIO
import re
from zipfile import BadZipFile, ZipFile
from xml.etree import ElementTree

from pypdf import PdfReader

MAX_DOCUMENT_BYTES = 20 * 1024 * 1024
SUPPORTED_EXTENSIONS = frozenset({"pdf", "docx"})
MAX_PAGES = 500
MAX_TOTAL_CHARACTERS = 1_500_000
MAX_DOCX_ENTRIES = 2_000
MAX_DOCX_UNCOMPRESSED_BYTES = 60 * 1024 * 1024
MAX_DOCX_XML_BYTES = 30 * 1024 * 1024
MAX_COMPRESSION_RATIO = 100
# Below this many characters per page on average a PDF is probably scanned: its text layer is thin or missing.
LOW_DENSITY_CHARACTERS_PER_PAGE = 200
WORD_NAMESPACE = "{http://schemas.openxmlformats.org/wordprocessingml/2006/main}"
HEADING_STYLE = re.compile(r"^(heading|ba[sş]l[iı]k|title)\s*\d*$", re.IGNORECASE)

# Warning codes the API knows (ProcessingConstants.Warnings).
LOW_TEXT_DENSITY = "LowTextDensity"
TEXT_TRUNCATED = "TextTruncated"


class DocumentExtractionError(ValueError):
    """Raised when a supported document cannot be safely read; the message is a stable code."""


@dataclass(frozen=True)
class Paragraph:
    """One paragraph (or PDF line); ``page_number`` is None for formats without pages (DOCX)."""

    page_number: int | None
    text: str
    is_heading: bool = False


@dataclass(frozen=True)
class ParsedDocument:
    pages: list[tuple[int | None, str]]
    paragraphs: list[Paragraph]
    warnings: list[str]


def normalize_line(line: str) -> str:
    return re.sub(r"[\t \f\v\u00a0]+", " ", line.replace("\x00", "")).strip()


def parse_document(file_name: str, content: bytes) -> ParsedDocument:
    extension = file_name.rpartition(".")[2].lower()
    if extension == "pdf" and content.startswith(b"%PDF"):
        return _parse_pdf(content)
    if extension == "docx" and content.startswith(b"PK\x03\x04"):
        return _parse_docx(content)
    raise DocumentExtractionError("unsupported_document")


def _parse_pdf(content: bytes) -> ParsedDocument:
    try:
        reader = PdfReader(BytesIO(content), strict=False)
        if reader.is_encrypted:
            raise DocumentExtractionError("encrypted_document")
        if len(reader.pages) > MAX_PAGES:
            raise DocumentExtractionError("document_too_large")

        pages: list[tuple[int | None, str]] = []
        paragraphs: list[Paragraph] = []
        warnings: list[str] = []
        total = 0
        for number, page in enumerate(reader.pages, start=1):
            lines = [normalize_line(line) for line in (page.extract_text() or "").splitlines()]
            text = "\n".join(line for line in lines if line)
            if total + len(text) > MAX_TOTAL_CHARACTERS:
                text = text[: MAX_TOTAL_CHARACTERS - total]
                warnings.append(TEXT_TRUNCATED)
            total += len(text)
            pages.append((number, text))
            paragraphs += [Paragraph(number, line) for line in text.split("\n") if line]
            if TEXT_TRUNCATED in warnings:
                break
    except DocumentExtractionError:
        raise
    except Exception as exception:
        raise DocumentExtractionError("invalid_document") from exception

    if not pages or total / len(pages) < LOW_DENSITY_CHARACTERS_PER_PAGE:
        warnings.insert(0, LOW_TEXT_DENSITY)
    return ParsedDocument(pages, paragraphs, warnings)


def _parse_docx(content: bytes) -> ParsedDocument:
    try:
        with ZipFile(BytesIO(content)) as archive:
            entries = archive.infolist()
            if len(entries) > MAX_DOCX_ENTRIES or sum(entry.file_size for entry in entries) > MAX_DOCX_UNCOMPRESSED_BYTES:
                raise DocumentExtractionError("document_too_large")
            if any(
                entry.file_size > 0
                and (entry.compress_size == 0 or entry.file_size / entry.compress_size > MAX_COMPRESSION_RATIO)
                for entry in entries
            ):
                raise DocumentExtractionError("invalid_document")
            if "[Content_Types].xml" not in archive.namelist():
                raise DocumentExtractionError("invalid_document")

            document_info = archive.getinfo("word/document.xml")
            if document_info.file_size > MAX_DOCX_XML_BYTES:
                raise DocumentExtractionError("document_too_large")
            document_xml = archive.read(document_info)

        # No DTDs: entity expansion is the classic way to make an XML parser exhaust memory.
        if b"<!DOCTYPE" in document_xml.upper() or b"<!ENTITY" in document_xml.upper():
            raise DocumentExtractionError("invalid_document")
        root = ElementTree.fromstring(document_xml)
    except DocumentExtractionError:
        raise
    except (BadZipFile, KeyError, ElementTree.ParseError, OSError, ValueError) as exception:
        raise DocumentExtractionError("invalid_document") from exception

    paragraphs: list[Paragraph] = []
    warnings: list[str] = []
    total = 0
    for node in root.iter(f"{WORD_NAMESPACE}p"):
        text = normalize_line("".join(t.text or "" for t in node.iter(f"{WORD_NAMESPACE}t")))
        if not text:
            continue
        if total + len(text) > MAX_TOTAL_CHARACTERS:
            warnings.append(TEXT_TRUNCATED)
            break
        total += len(text) + 1
        style = node.find(f"{WORD_NAMESPACE}pPr/{WORD_NAMESPACE}pStyle")
        style_name = style.get(f"{WORD_NAMESPACE}val", "") if style is not None else ""
        paragraphs.append(Paragraph(None, text, bool(HEADING_STYLE.match(style_name))))

    if not paragraphs:
        warnings.insert(0, LOW_TEXT_DENSITY)
    return ParsedDocument([(None, "\n".join(p.text for p in paragraphs))], paragraphs, warnings)
