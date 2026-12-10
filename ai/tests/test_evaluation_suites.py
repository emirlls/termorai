import json

from app.config import Settings
from evaluation.cases import AssistantCase, ExtractionCase, RetrievalCase
from evaluation.datasets import Dataset
from evaluation.runner import run_suite
from evaluation.suites.assistant import AssistantSuite
from evaluation.suites.extraction import ExtractionSuite, matches
from evaluation.suites.retrieval import RetrievalSuite
from evaluation.cases import ExpectedField
from tests.conftest import FakeOllama, model_router, ollama_answer, ollama_embeddings, unit_vector

EXTRACTION = ExtractionCase.model_validate({
    "id": "e1", "language": "en",
    "passages": [{"index": 0, "pageNumber": 1, "text": "The agreement ends on 31 December 2026. Invoices are settled in 90 days. No notice is needed."}],
    "expected": [{"key": "EndDate", "value": "2026-12-31", "pageNumber": 1}, {"key": "PaymentDays", "value": "90"}],
    "absent": ["NoticePeriodDays", "ContractValue"],
})


def metrics(report) -> dict:
    return {m.name: m.value for m in report.metrics}


async def test_extraction_counts_correct_values_pages_and_hallucinations(make_client, settings: Settings) -> None:
    fake = model_router([
        {"key": "EndDate", "value": "2026-12-31", "evidence": "ends on 31 December 2026", "passage": 0, "quality": "high"},
        {"key": "PaymentDays", "value": "60", "evidence": "Invoices are settled in 90 days", "passage": 0, "quality": "high"},
        {"key": "NoticePeriodDays", "value": "90", "evidence": "No notice is needed", "passage": 0, "quality": "low"},
    ])

    report = await run_suite(ExtractionSuite(make_client(fake), settings), Dataset("extraction", "1", "0" * 64, [EXTRACTION]), settings)

    values = metrics(report)
    assert values["fieldPrecision"] == 0.5 and values["fieldRecall"] == 0.5
    assert values["citationPageAccuracy"] == 1.0
    assert values["hallucinationRate"] == 0.5
    assert report.cases[0].scores["wrong"] == ["PaymentDays=60"]
    assert report.cases[0].scores["hallucinated"] == ["NoticePeriodDays"]


def test_values_match_by_type() -> None:
    assert matches("1250000.00", ExpectedField(key="ContractValue", value="1250000"))
    assert matches("True", ExpectedField(key="AutoRenewal", value="true"))
    assert matches("İngiltere ve Galler hukuku (England)", ExpectedField(key="GoverningLaw", value="england", match="contains"))
    assert not matches("2026-12-30", ExpectedField(key="EndDate", value="2026-12-31"))


async def test_retrieval_ranks_passages_by_similarity(make_client, settings: Settings) -> None:
    case = RetrievalCase.model_validate({"id": "r1", "query": "ödeme", "passages": [{"id": "a", "text": "x"}, {"id": "b", "text": "y"}],
                                         "relevant": ["b"]})
    fake = FakeOllama(ollama_embeddings(unit_vector(1)), ollama_embeddings(unit_vector(0), unit_vector(1)))

    report = await run_suite(RetrievalSuite(make_client(fake), settings), Dataset("retrieval", "1", "0" * 64, [case]), settings)

    assert metrics(report)["mrr"] == 1.0
    assert report.model == "qwen3-embedding:0.6b"


async def test_assistant_measures_abstention_and_legal_verdicts(make_client, settings: Settings) -> None:
    answerable = AssistantCase.model_validate({"id": "a1", "question": "Vade?", "sources": [{"id": "S1", "text": "90 gün."}], "expectedCitations": ["S1"]})
    unanswerable = AssistantCase.model_validate({"id": "a2", "question": "Bedel?", "sources": [{"id": "S1", "text": "90 gün."}]})
    fake = FakeOllama(
        ollama_answer({"answer": "Vade 90 gündür [S1]. Bu madde geçersizdir.", "insufficientEvidence": False, "citations": ["S1"]}),
        ollama_answer({"answer": "Belgelerde bedel yok.", "insufficientEvidence": True, "citations": []}),
    )

    report = await run_suite(AssistantSuite(make_client(fake), settings), Dataset("assistant", "1", "0" * 64, [answerable, unanswerable]), settings)

    values = metrics(report)
    assert values["citationRecall"] == 1.0 and values["abstentionRate"] == 1.0
    assert values["legalVerdictRate"] == 0.5
    assert json.loads(report.to_json())["promptVersion"] == "contract-answer-v1"
