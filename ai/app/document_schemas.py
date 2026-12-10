from app.api_model import ApiModel


class ExtractedPage(ApiModel):
    page_number: int | None
    text: str


class ExtractedChunk(ApiModel):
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


class DocumentExtractionResponse(ApiModel):
    # Changes whenever parsing or chunking changes; the API stores it with every processing run.
    parser_version: str
    language: str | None
    pages: list[ExtractedPage]
    chunks: list[ExtractedChunk]
    warnings: list[str]
