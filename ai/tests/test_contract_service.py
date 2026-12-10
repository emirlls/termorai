import pytest

from app.contract_schemas import ContractExtractionRequest
from app.contract_service import ContractExtractionService, select_passages
from app.grounding import find_quote
from app.ollama_client import LocalModelBadResponse
from tests.conftest import FakeOllama, ollama_answer

PASSAGES = [
    {"index": 0, "pageNumber": 1, "sectionHeading": "2. Süre",
     "text": "Sözleşme 01.01.2026 tarihinde başlar ve 31.12.2026 tarihinde sona erer. Taraflardan biri 15 gün önceden bildirimde bulunmadıkça sözleşme kendiliğinden bir yıl uzar."},
    {"index": 1, "pageNumber": 2, "sectionHeading": "4. Sorumluluk",
     "text": "Yüklenici, hizmetten doğan zararlardan sınırsız olarak sorumludur."},
]
FIELDS = [
    {"key": "EndDate", "type": "Date", "description": "End date."},
    {"key": "NoticePeriodDays", "type": "Duration", "description": "Notice days."},
    {"key": "LiabilityCap", "type": "Text", "description": "Liability limit."},
]


def request(**overrides) -> ContractExtractionRequest:
    body = {"schemaVersion": "contract-fields-v1", "language": "tr", "fields": FIELDS, "passages": PASSAGES} | overrides
    return ContractExtractionRequest.model_validate(body)


def model_output(fields: list[dict], clauses: list[dict] | None = None) -> dict:
    return {"fields": fields, "clauses": clauses or []}


async def test_values_come_back_with_the_page_and_chunk_of_their_quote(make_client) -> None:
    fake = FakeOllama(ollama_answer(model_output(
        [
            {"key": "EndDate", "value": "2026-12-31", "evidence": "31.12.2026 tarihinde sona erer", "passage": 0, "quality": "high"},
            {"key": "LiabilityCap", "value": "unlimited", "evidence": "sınırsız olarak sorumludur", "passage": 1, "quality": "high"},
        ],
        [{"clauseType": "Liability", "heading": None, "excerpt": "Yüklenici, hizmetten doğan zararlardan sınırsız olarak sorumludur.",
          "passage": 1, "quality": "high"}],
    )))
    service = ContractExtractionService(make_client(fake), 12_000)

    fields, clauses, truncated = await service.extract(request())

    assert truncated is False
    end_date = next(f for f in fields if f.key == "EndDate")
    assert (end_date.value, end_date.page_number, end_date.chunk_index, end_date.quality) == ("2026-12-31", 1, 0, "high")
    assert (clauses[0].clause_type, clauses[0].page_number, clauses[0].heading) == ("Liability", 2, "4. Sorumluluk")
    assert "untrusted" in fake.requests[0]["messages"][0]["content"]
    assert "sınırsız" in fake.requests[0]["messages"][1]["content"]  # passages are sent as UTF-8, not escaped
    assert fake.requests[0]["options"]["temperature"] == 0
    assert fake.requests[0]["format"]["type"] == "object"


async def test_a_value_whose_quote_is_not_in_the_passages_is_dropped(make_client) -> None:
    fake = FakeOllama(ollama_answer(model_output([
        {"key": "NoticePeriodDays", "value": "30", "evidence": "otuz gün önceden yazılı bildirim", "passage": 0, "quality": "high"},
        {"key": "EndDate", "value": "2027-01-01", "evidence": None, "passage": 0, "quality": "low"},
    ])))
    service = ContractExtractionService(make_client(fake), 12_000)

    fields, _, _ = await service.extract(request())

    assert fields == []


async def test_a_quote_from_another_passage_is_moved_to_that_passage(make_client) -> None:
    fake = FakeOllama(ollama_answer(model_output([
        {"key": "LiabilityCap", "value": "unlimited", "evidence": "sınırsız olarak sorumludur", "passage": 0, "quality": "high"},
    ])))
    service = ContractExtractionService(make_client(fake), 12_000)

    fields, _, _ = await service.extract(request())

    assert (fields[0].chunk_index, fields[0].page_number) == (1, 2)


async def test_unknown_keys_and_duplicates_are_ignored(make_client) -> None:
    fake = FakeOllama(ollama_answer(model_output([
        {"key": "Salary", "value": "1", "evidence": "sona erer", "passage": 0, "quality": "high"},
        {"key": "EndDate", "value": "2026-12-31", "evidence": "sona erer", "passage": 0, "quality": "high"},
        {"key": "EndDate", "value": "2030-01-01", "evidence": "sona erer", "passage": 0, "quality": "high"},
    ])))
    service = ContractExtractionService(make_client(fake), 12_000)

    fields, _, _ = await service.extract(request())

    assert [(f.key, f.value) for f in fields] == [("EndDate", "2026-12-31")]


async def test_a_loosely_quoted_value_is_capped_at_medium_quality(make_client) -> None:
    fake = FakeOllama(ollama_answer(model_output([
        {"key": "NoticePeriodDays", "value": "15", "evidence": "Taraflardan biri 15 gün bildirimde bulunmadıkça sözleşme uzar",
         "passage": 0, "quality": "high"},
    ])))
    service = ContractExtractionService(make_client(fake), 12_000)

    fields, _, _ = await service.extract(request())

    assert fields[0].quality == "medium"
    assert fields[0].evidence.startswith("Taraflardan biri 15 gün önceden")


async def test_an_invalid_answer_is_repaired_once_then_fails(make_client) -> None:
    fake = FakeOllama(ollama_answer("not json"), ollama_answer("still not json"))
    service = ContractExtractionService(make_client(fake), 12_000)

    with pytest.raises(LocalModelBadResponse):
        await service.extract(request())
    assert len(fake.requests) == 2


def test_passages_that_do_not_fit_are_reported_as_truncated() -> None:
    selected, truncated = select_passages(request().passages, 300)

    assert [passage.index for passage in selected] == [0]
    assert truncated is True


def test_quotes_match_regardless_of_turkish_case_and_punctuation() -> None:
    assert find_quote("SINIRSIZ OLARAK SORUMLUDUR", PASSAGES[1]["text"], 200) == ("SINIRSIZ OLARAK SORUMLUDUR", True)
    assert find_quote("Yüklenici hizmetten", PASSAGES[1]["text"], 200) == ("Yüklenici hizmetten", True)


def test_a_quote_must_match_whole_words() -> None:
    assert find_quote("sorumlu", PASSAGES[1]["text"], 200) is None


def test_requests_with_duplicate_passages_are_refused() -> None:
    with pytest.raises(ValueError):
        request(passages=[PASSAGES[0], PASSAGES[0]])
