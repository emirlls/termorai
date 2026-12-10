"""Text extraction and chunking of one uploaded document: pure CPU work, run in a thread by the API."""

from __future__ import annotations

from app.chunker import CHUNKER_VERSION, build_chunks
from app.document_parser import parse_document
from app.document_schemas import DocumentExtractionResponse, ExtractedChunk, ExtractedPage
from app.language import detect_language

PARSER_VERSION = f"pypdf-docx-{CHUNKER_VERSION}"


def extract_document(file_name: str, content: bytes) -> DocumentExtractionResponse:
    parsed = parse_document(file_name, content)
    chunks = build_chunks(parsed.paragraphs, dict(parsed.pages))
    return DocumentExtractionResponse(
        parser_version=PARSER_VERSION,
        language=detect_language("\n".join(text for _, text in parsed.pages)),
        pages=[ExtractedPage(page_number=number, text=text) for number, text in parsed.pages],
        chunks=[
            ExtractedChunk(
                index=chunk.index,
                text=chunk.text,
                page_number=chunk.page_number,
                section_heading=chunk.section_heading,
                paragraph_start=chunk.paragraph_start,
                paragraph_end=chunk.paragraph_end,
                start_offset=chunk.start_offset,
                end_offset=chunk.end_offset,
                content_hash=chunk.content_hash,
                token_count=chunk.token_count,
            )
            for chunk in chunks
        ],
        warnings=list(dict.fromkeys(parsed.warnings)),
    )
