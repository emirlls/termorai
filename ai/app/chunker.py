"""Splits parsed paragraphs into retrieval chunks that keep their page, section heading and position.

A chunk never spans two pages (a citation names one page) or two sections; a heading always starts a new chunk and
is carried as the chunk's section heading, also onto the next page while the section continues. Long paragraphs are
split at sentence ends. Every chunk keeps the paragraphs it covers and its character offsets in the page text, so a
citation can be traced back to the exact place in the document.
"""

from __future__ import annotations

from dataclasses import dataclass
import hashlib
import re

from app.document_parser import Paragraph

CHUNKER_VERSION = "chunker-v1"
TARGET_CHARACTERS = 1_000
MAX_CHARACTERS = 1_500
MAX_HEADING_CHARACTERS = 120

# "1. Taraflar", "12.3 Ödeme", "MADDE 5 - SÜRE", "Article 7", "Bölüm II"
NUMBERED_HEADING = re.compile(
    r"^((madde|article|section|clause|b[öo]l[üu]m|ek|annex)\s+[0-9IVXLC]+\b|\d{1,3}(\.\d{1,3}){0,3}[.)]?\s+\S)",
    re.IGNORECASE,
)
SENTENCE_END = re.compile(r"(?<=[.!?;:])\s+")


@dataclass(frozen=True)
class Chunk:
    index: int
    text: str
    page_number: int | None
    section_heading: str | None
    paragraph_start: int
    paragraph_end: int
    start_offset: int
    end_offset: int
    content_hash: str
    token_count: int


def is_heading(paragraph: Paragraph) -> bool:
    text = paragraph.text
    if paragraph.is_heading:
        return len(text) <= MAX_HEADING_CHARACTERS * 2
    if len(text) > MAX_HEADING_CHARACTERS or text.endswith((".", ",", ";")):
        return False
    if NUMBERED_HEADING.match(text):
        # "1. Hizmet bedeli fatura tarihinden itibaren 90 gün içinde ödenir" is a numbered clause, not a heading.
        return len(text.split()) <= 8
    letters = [character for character in text if character.isalpha()]
    return len(letters) >= 3 and all(character.isupper() for character in letters) and len(text.split()) <= 10


def merge_lines(paragraphs: list[Paragraph]) -> list[Paragraph]:
    """Joins PDF lines that wrap inside one sentence into a paragraph; headings stay on their own."""
    merged: list[Paragraph] = []
    for paragraph in paragraphs:
        heading = is_heading(paragraph)
        previous = merged[-1] if merged else None
        if (
            previous is not None
            and not heading
            and not previous.is_heading
            and previous.page_number is not None
            and previous.page_number == paragraph.page_number
            and not previous.text.endswith((".", "!", "?", ":", ";"))
            and len(previous.text) + len(paragraph.text) < MAX_CHARACTERS
        ):
            merged[-1] = Paragraph(previous.page_number, f"{previous.text} {paragraph.text}")
        else:
            merged.append(Paragraph(paragraph.page_number, paragraph.text, heading))
    return merged


def split_long(text: str) -> list[str]:
    """Pieces of at most MAX_CHARACTERS, cut at sentence ends where possible, else at word ends."""
    if len(text) <= MAX_CHARACTERS:
        return [text]
    pieces: list[str] = []
    current = ""
    for sentence in SENTENCE_END.split(text):
        while len(sentence) > MAX_CHARACTERS:
            cut = sentence.rfind(" ", 0, MAX_CHARACTERS)
            cut = cut if cut > 0 else MAX_CHARACTERS
            if current:
                pieces.append(current)
                current = ""
            pieces.append(sentence[:cut].strip())
            sentence = sentence[cut:].strip()
        if current and len(current) + 1 + len(sentence) > MAX_CHARACTERS:
            pieces.append(current)
            current = sentence
        else:
            current = f"{current} {sentence}".strip()
    if current:
        pieces.append(current)
    return [piece for piece in pieces if piece]


def content_hash(text: str) -> str:
    return hashlib.sha256(text.encode("utf-8")).hexdigest()


class _PageLocator:
    """Finds where a piece of text stands in its page text, moving forward so repeated text maps to the right place.

    PDF lines merged into one paragraph are joined by a space but by a line break in the page text, so lookups
    compare with line breaks turned into spaces (both have the same length)."""

    def __init__(self, page_texts: dict[int | None, str]) -> None:
        self._texts = {page: text.replace("\n", " ") for page, text in page_texts.items()}
        self._positions: dict[int | None, int] = {}

    def find(self, page: int | None, text: str) -> int | None:
        page_text = self._texts.get(page, "")
        start = page_text.find(text, self._positions.get(page, 0))
        if start < 0:
            return None
        self._positions[page] = start + len(text)
        return start


def build_chunks(paragraphs: list[Paragraph], page_texts: dict[int | None, str]) -> list[Chunk]:
    chunks: list[Chunk] = []
    locator = _PageLocator(page_texts)
    heading: str | None = None
    buffer: list[tuple[int, str, int | None]] = []  # (paragraph number, text, offset in the page) of the chunk being built
    buffer_page: int | None = None

    def flush() -> None:
        nonlocal buffer
        if not buffer:
            return
        joined = "\n".join(text for _, text, _ in buffer)
        start = buffer[0][2] if buffer[0][2] is not None else 0
        last_offset = buffer[-1][2]
        end = last_offset + len(buffer[-1][1]) if last_offset is not None else start + len(buffer[0][1])
        chunks.append(
            Chunk(
                index=len(chunks),
                text=joined,
                page_number=buffer_page,
                section_heading=heading,
                paragraph_start=buffer[0][0],
                paragraph_end=buffer[-1][0],
                start_offset=start,
                end_offset=max(end, start),
                content_hash=content_hash(joined),
                token_count=len(joined.split()),
            )
        )
        buffer = []

    for number, paragraph in enumerate(merge_lines(paragraphs)):
        if paragraph.page_number != buffer_page:
            flush()
            buffer_page = paragraph.page_number
        if paragraph.is_heading:
            flush()
            heading = paragraph.text[:512]
            locator.find(paragraph.page_number, paragraph.text)
            continue
        for piece in split_long(paragraph.text):
            if buffer and sum(len(text) + 1 for _, text, _ in buffer) + len(piece) > TARGET_CHARACTERS:
                flush()
            buffer.append((number, piece, locator.find(paragraph.page_number, piece)))
    flush()
    return chunks
