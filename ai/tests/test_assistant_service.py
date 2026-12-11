from app.assistant_schemas import AssistantAnswer, AssistantRequest
from app.assistant_service import AssistantService, ground_answer
from tests.conftest import FakeOllama, ollama_answer

SOURCES = [
    {"label": "S1", "documentTitle": "Hizmet Sözleşmesi", "pageNumber": 2, "sectionHeading": "3. Ödeme",
     "text": "Hizmet bedeli fatura tarihinden itibaren 90 gün içinde ödenir."},
]


def request(**overrides) -> AssistantRequest:
    return AssistantRequest.model_validate({"question": "Ödeme vadesi nedir?", "language": "tr", "history": [], "sources": SOURCES} | overrides)


async def test_an_answer_keeps_its_citations_of_offered_sources(make_client) -> None:
    fake = FakeOllama(ollama_answer({"answer": "Ödeme 90 gün içinde yapılır [S1].", "insufficientEvidence": False, "citations": ["S1"]}))
    service = AssistantService(make_client(fake), 12_000)

    answer = await service.answer(request(history=[{"question": "Merhaba", "answer": "Merhaba, nasıl yardımcı olabilirim?"}]))

    assert answer.citations == ["S1"]
    assert answer.insufficient_evidence is False
    messages = fake.requests[0]["messages"]
    assert [m["role"] for m in messages] == ["system", "user", "assistant", "user"]
    assert "legal advice" in messages[0]["content"]
    assert "90 gün" in messages[-1]["content"]


def test_unknown_citations_are_removed_and_an_answer_without_any_is_marked_unsupported() -> None:
    answer = AssistantAnswer(answer="Süre 60 gündür [S7].", insufficient_evidence=False, citations=["S7"])

    grounded = ground_answer(answer, {"S1"})

    assert grounded.citations == []
    assert "[S7]" not in grounded.answer
    assert grounded.insufficient_evidence is True


def test_inline_citations_count_even_when_the_list_is_empty() -> None:
    grounded = ground_answer(AssistantAnswer(answer="90 gün [S1].", insufficient_evidence=False, citations=[]), {"S1"})

    assert grounded.citations == ["S1"] and grounded.insufficient_evidence is False


async def test_without_sources_the_model_is_told_there_are_none(make_client) -> None:
    fake = FakeOllama(ollama_answer({"answer": "Belgelerde bu bilgi yok.", "insufficientEvidence": True, "citations": []}))
    service = AssistantService(make_client(fake), 12_000)

    answer = await service.answer(request(sources=[]))

    assert answer.insufficient_evidence is True
    assert "No passages were found" in fake.requests[0]["messages"][-1]["content"]


def test_characters_of_other_scripts_are_removed_from_the_answer() -> None:
    answer = AssistantAnswer(answer="Bildirim süresi 15 gün也 [S1].", insufficient_evidence=False, citations=["S1"])

    grounded = ground_answer(answer, {"S1"})

    assert grounded.answer == "Bildirim süresi 15 gün [S1]."


async def test_passages_of_different_documents_are_kept_apart(make_client) -> None:
    fake = FakeOllama(ollama_answer({"answer": "90 gün [S1].", "insufficientEvidence": False, "citations": ["S1"]}))
    service = AssistantService(make_client(fake), 12_000)
    other = {"label": "S2", "documentTitle": "02 Hizmet Sözleşmesi", "pageNumber": 2, "sectionHeading": "3. Ödeme",
             "text": "Hizmet bedeli fatura tarihinden itibaren 45 gün içinde ödenir."}

    await service.answer(request(question="Hizmet Sözleşmesi'nde ödeme vadesi nedir?", sources=[*SOURCES, other]))

    system, question = fake.requests[0]["messages"][0]["content"], fake.requests[0]["messages"][-1]["content"]
    assert "names a document" in system and "per document" in system
    assert '"document": "Hizmet Sözleşmesi"' in question and '"document": "02 Hizmet Sözleşmesi"' in question
