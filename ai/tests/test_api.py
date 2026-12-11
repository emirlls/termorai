import httpx
import pytest
from fastapi.testclient import TestClient

from app.assistant_service import AssistantService
from app.config import Settings
from app.contract_service import ContractExtractionService
from app.embedding_service import EmbeddingService
from app.main import (
    app,
    assistant_service_dependency,
    client_dependency,
    embedding_service_dependency,
    extraction_service_dependency,
    settings_dependency,
)
from tests.conftest import model_router, FakeOllama, ollama_answer, ollama_embeddings, unit_vector
from tests.documents import SERVICE_AGREEMENT_PAGES, docx, pdf
from tests.test_contract_service import FIELDS, PASSAGES


@pytest.fixture
def api(settings: Settings, make_client):
    def factory(fake: FakeOllama) -> TestClient:
        client = make_client(fake)
        app.dependency_overrides[settings_dependency] = lambda: settings
        app.dependency_overrides[client_dependency] = lambda: client
        app.dependency_overrides[embedding_service_dependency] = lambda: EmbeddingService(client)
        app.dependency_overrides[extraction_service_dependency] = lambda: ContractExtractionService(client, 12_000)
        app.dependency_overrides[assistant_service_dependency] = lambda: AssistantService(client, 12_000)
        return TestClient(app)

    yield factory
    app.dependency_overrides.clear()


def test_readiness_names_both_models(api) -> None:
    response = api(FakeOllama()).get("/health/ready")

    assert response.status_code == 200
    assert response.json() == {"status": "ready", "runtime": "local-ollama", "chatModel": "qwen3:4b",
                               "embeddingModel": "qwen3-embedding:0.6b", "missingModels": []}


def test_a_pdf_is_extracted_into_pages_and_chunks(api) -> None:
    response = api(FakeOllama()).post(
        "/v1/documents/extract",
        files={"file": ("hizmet.pdf", pdf(*SERVICE_AGREEMENT_PAGES), "application/pdf")},
        headers={"X-Correlation-Id": "abc-123"},
    )

    assert response.status_code == 200
    body = response.json()
    assert body["parserVersion"].startswith("pypdf-docx-")
    assert len(body["pages"]) == 2
    assert set(body["chunks"][0]) == {"index", "text", "pageNumber", "sectionHeading", "paragraphStart", "paragraphEnd",
                                      "startOffset", "endOffset", "contentHash", "tokenCount"}


def test_a_docx_is_extracted(api) -> None:
    response = api(FakeOllama()).post("/v1/documents/extract", files={"file": ("a.docx", docx("Madde metni burada."), "application/octet-stream")})

    assert response.status_code == 200
    assert response.json()["chunks"][0]["pageNumber"] is None


@pytest.mark.parametrize(
    ("name", "content", "status"),
    [("a.txt", b"hello", 415), ("a.pdf", b"", 422), ("a.pdf", b"%PDF-1.4 broken", 422), ("a.pdf", b"PK\x03\x04", 415)],
)
def test_unusable_files_get_a_status_the_api_does_not_retry(api, name: str, content: bytes, status: int) -> None:
    response = api(FakeOllama()).post("/v1/documents/extract", files={"file": (name, content, "application/pdf")})

    assert response.status_code == status


def test_embeddings_report_model_version_and_dimensions(api) -> None:
    client = api(FakeOllama(ollama_embeddings(unit_vector(3))))

    response = client.post("/v1/embeddings", json={"inputType": "document", "inputs": ["Ödeme 90 gün."]})
    info = client.get("/v1/embeddings/info")

    assert response.status_code == 200
    assert response.json()["dimensions"] == 1024
    assert response.json()["inputVersion"] == info.json()["inputVersion"] == "contract-passage-v1"


def test_contract_fields_are_extracted_with_the_requested_schema_version(api) -> None:
    fake = model_router([{"key": "LiabilityCap", "value": "unlimited", "evidence": "üst sınır olmaksızın sorumludur",
                          "passage": 1, "quality": "high"}])

    response = api(fake).post("/v1/contracts/extract", json={"schemaVersion": "contract-fields-v1", "language": "tr",
                                                             "fields": FIELDS, "passages": PASSAGES})

    assert response.status_code == 200
    body = response.json()
    assert (body["schemaVersion"], body["promptVersion"], body["truncated"]) == ("contract-fields-v1", "contract-extract-v5", False)
    assert body["fields"][0] == {"key": "EndDate", "value": "2026-12-31", "evidence": "Sözleşme 01.01.2026 tarihinde başlar ve 31.12.2026 tarihinde sona erer.",
                                 "pageNumber": 1, "chunkIndex": 0, "quality": "high"}
    assert {field["key"] for field in body["fields"]} == {"EndDate", "NoticePeriodDays", "LiabilityCap"}
    assert (body["obligations"], body["obligationsFailed"]) == ([], False)


def test_an_answer_reports_citations_and_evidence(api) -> None:
    fake = FakeOllama(ollama_answer({"answer": "15 gün [S1].", "insufficientEvidence": False, "citations": ["S1"]}))

    response = api(fake).post("/v1/assistant/answer", json={
        "question": "Bildirim süresi?", "language": "tr", "history": [],
        "sources": [{"label": "S1", "documentTitle": "Hizmet", "pageNumber": 1, "sectionHeading": None, "text": PASSAGES[0]["text"]}],
    })

    assert response.status_code == 200
    assert response.json() == {"model": "qwen3:4b", "promptVersion": "contract-answer-v1", "answer": "15 gün [S1].",
                               "insufficientEvidence": False, "citations": ["S1"]}


def test_a_busy_runtime_is_reported_as_retryable(api) -> None:
    response = api(FakeOllama(httpx.Response(503))).post("/v1/embeddings", json={"inputType": "query", "inputs": ["x"]})

    assert response.status_code == 503


def test_invalid_requests_are_refused(api) -> None:
    response = api(FakeOllama()).post("/v1/assistant/answer", json={"question": " ", "sources": []})

    assert response.status_code == 422
