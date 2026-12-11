"""Termorai local AI service: document text extraction and chunking, embeddings, contract field extraction and
source-citing answers, on free self-hosted models (Ollama).

Status codes are part of the contract with the .NET API: 503/504/502 are retried there, 413/415/422 are not.
Request and response bodies hold contract text and are never logged; a log line names the route, status, duration
and the caller's correlation id only.
"""

from __future__ import annotations

import asyncio
from contextlib import asynccontextmanager
import logging
import re
import time
from typing import Annotated

from fastapi import Depends, FastAPI, File, HTTPException, Request, Response, UploadFile, status
from fastapi.responses import JSONResponse
from starlette.concurrency import run_in_threadpool

from app.assistant_schemas import AssistantRequest, AssistantResponse
from app.assistant_service import PROMPT_VERSION as ASSISTANT_PROMPT_VERSION
from app.assistant_service import AssistantService
from app.config import Settings, get_settings
from app.contract_schemas import ContractExtractionRequest, ContractExtractionResponse
from app.contract_service import PROMPT_VERSION as EXTRACTION_PROMPT_VERSION
from app.contract_service import ContractExtractionService
from app.document_parser import MAX_DOCUMENT_BYTES, SUPPORTED_EXTENSIONS, DocumentExtractionError
from app.document_schemas import DocumentExtractionResponse
from app.document_service import extract_document
from app.embedding_schemas import EMBEDDING_DIMENSIONS, EmbeddingModelInfo, EmbeddingRequest, EmbeddingResponse
from app.embedding_service import INPUT_VERSION as EMBEDDING_INPUT_VERSION
from app.embedding_service import EmbeddingService
from app.ollama_client import LocalModelError, LocalModelTimeout, OllamaClient

# Below the API's Ai:DocumentExtractTimeoutSeconds (180), so a slow file ends in a clean 422 here.
EXTRACTION_TIMEOUT_SECONDS = 150
CORRELATION_HEADER = "X-Correlation-Id"
CORRELATION_ID = re.compile(r"^[A-Za-z0-9._:-]{1,64}$")

logger = logging.getLogger("termorai.ai")


@asynccontextmanager
async def lifespan(app: FastAPI):
    logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(name)s %(message)s")
    settings = get_settings()
    client = OllamaClient(settings)
    app.state.settings = settings
    app.state.client = client
    app.state.embedding_service = EmbeddingService(client)
    app.state.extraction_service = ContractExtractionService(client, settings.max_prompt_characters)
    app.state.assistant_service = AssistantService(client, settings.max_prompt_characters)
    try:
        yield
    finally:
        await client.close()


app = FastAPI(title="Termorai Local AI", version="0.1.0", lifespan=lifespan)


@app.middleware("http")
async def log_request(request: Request, call_next):
    raw = request.headers.get(CORRELATION_HEADER, "")
    correlation_id = raw if CORRELATION_ID.match(raw) else "-"
    started = time.perf_counter()
    response = await call_next(request)
    if not request.url.path.startswith("/health"):
        logger.info(
            "%s %s -> %s in %.0f ms (correlation %s)",
            request.method, request.url.path, response.status_code, (time.perf_counter() - started) * 1000, correlation_id,
        )
    return response


def settings_dependency(request: Request) -> Settings:
    return request.app.state.settings


def client_dependency(request: Request) -> OllamaClient:
    return request.app.state.client


def embedding_service_dependency(request: Request) -> EmbeddingService:
    return request.app.state.embedding_service


def extraction_service_dependency(request: Request) -> ContractExtractionService:
    return request.app.state.extraction_service


def assistant_service_dependency(request: Request) -> AssistantService:
    return request.app.state.assistant_service


@app.exception_handler(LocalModelError)
async def local_model_error_handler(_: Request, error: LocalModelError) -> JSONResponse:
    return JSONResponse(status_code=error.status_code, content={"detail": error.detail})


async def within_deadline(settings: Settings, operation):
    try:
        async with asyncio.timeout(settings.timeout_seconds):
            return await operation
    except TimeoutError as exception:
        raise LocalModelTimeout("Local model request timed out") from exception


@app.get("/health/live")
async def live() -> dict[str, str]:
    return {"status": "healthy"}


@app.get("/health/ready")
async def ready(response: Response, client: Annotated[OllamaClient, Depends(client_dependency)]) -> dict[str, object]:
    missing = await client.missing_models()
    if missing:
        response.status_code = status.HTTP_503_SERVICE_UNAVAILABLE
    return {
        "status": "not_ready" if missing else "ready",
        "runtime": "local-ollama",
        "chatModel": client.model,
        "embeddingModel": client.embedding_model,
        "missingModels": missing,
    }


DOCUMENT_ERROR_STATUS = {
    "unsupported_document": status.HTTP_415_UNSUPPORTED_MEDIA_TYPE,
    "document_too_large": status.HTTP_413_CONTENT_TOO_LARGE,
}


@app.post("/v1/documents/extract", response_model=DocumentExtractionResponse, response_model_by_alias=True)
async def extract_document_text(file: UploadFile = File(...)) -> DocumentExtractionResponse:
    file_name = file.filename or ""
    if file_name.rpartition(".")[2].lower() not in SUPPORTED_EXTENSIONS:
        raise HTTPException(status_code=status.HTTP_415_UNSUPPORTED_MEDIA_TYPE, detail="unsupported_document")

    content = await file.read(MAX_DOCUMENT_BYTES + 1)
    if not content:
        raise HTTPException(status_code=status.HTTP_422_UNPROCESSABLE_CONTENT, detail="empty_document")
    if len(content) > MAX_DOCUMENT_BYTES:
        raise HTTPException(status_code=status.HTTP_413_CONTENT_TOO_LARGE, detail="document_too_large")

    try:
        async with asyncio.timeout(EXTRACTION_TIMEOUT_SECONDS):
            return await run_in_threadpool(extract_document, file_name, content)
    except TimeoutError as exception:
        raise HTTPException(status_code=422, detail="extraction_timed_out") from exception
    except DocumentExtractionError as exception:
        code = str(exception)
        raise HTTPException(status_code=DOCUMENT_ERROR_STATUS.get(code, 422), detail=code) from exception


@app.get("/v1/embeddings/info", response_model=EmbeddingModelInfo, response_model_by_alias=True)
async def embedding_info(service: Annotated[EmbeddingService, Depends(embedding_service_dependency)]) -> EmbeddingModelInfo:
    """What vectors made now are made with, without running the model: the API checks its stored vectors against it."""
    return EmbeddingModelInfo(model=service.model, input_version=EMBEDDING_INPUT_VERSION, dimensions=EMBEDDING_DIMENSIONS)


@app.post("/v1/embeddings", response_model=EmbeddingResponse, response_model_by_alias=True)
async def embed(
    request: EmbeddingRequest,
    settings: Annotated[Settings, Depends(settings_dependency)],
    service: Annotated[EmbeddingService, Depends(embedding_service_dependency)],
) -> EmbeddingResponse:
    embeddings = await within_deadline(settings, service.embed(request))
    return EmbeddingResponse(
        model=service.model, input_version=EMBEDDING_INPUT_VERSION, dimensions=EMBEDDING_DIMENSIONS, embeddings=embeddings
    )


@app.post("/v1/contracts/extract", response_model=ContractExtractionResponse, response_model_by_alias=True)
async def extract_contract_fields(
    request: ContractExtractionRequest,
    settings: Annotated[Settings, Depends(settings_dependency)],
    service: Annotated[ContractExtractionService, Depends(extraction_service_dependency)],
) -> ContractExtractionResponse:
    async def run():
        extracted = await service.extract(request)
        obligations = await service.extract_obligations(request)
        return extracted, obligations

    (fields, clauses, truncated), (obligations, obligations_truncated, obligations_failed) = await within_deadline(settings, run())
    return ContractExtractionResponse(
        model=service.model,
        prompt_version=EXTRACTION_PROMPT_VERSION,
        schema_version=request.schema_version,
        truncated=truncated or obligations_truncated,
        fields=fields,
        clauses=clauses,
        obligations=obligations,
        obligations_failed=obligations_failed,
    )


@app.post("/v1/assistant/answer", response_model=AssistantResponse, response_model_by_alias=True)
async def answer_question(
    request: AssistantRequest,
    settings: Annotated[Settings, Depends(settings_dependency)],
    service: Annotated[AssistantService, Depends(assistant_service_dependency)],
) -> AssistantResponse:
    answer = await within_deadline(settings, service.answer(request))
    return AssistantResponse(
        model=service.model,
        prompt_version=ASSISTANT_PROMPT_VERSION,
        answer=answer.answer,
        insufficient_evidence=answer.insufficient_evidence,
        citations=answer.citations,
    )
