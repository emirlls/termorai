import pytest

from app.contract_schemas import ContractExtractionRequest
from app.contract_service import ContractExtractionService, excerpt_of, select_passages
from app.grounding import find_quote
from app.ollama_client import LocalModelBadResponse
from tests.conftest import FakeOllama, asked_fields, model_router, ollama_answer, sent_passages

PASSAGES = [
    {"index": 0, "pageNumber": 1, "sectionHeading": "2. Süre",
     "text": "Sözleşme 01.01.2026 tarihinde başlar ve 31.12.2026 tarihinde sona erer. Taraflardan biri 15 gün önceden bildirimde bulunmadıkça sözleşme kendiliğinden bir yıl uzar."},
    {"index": 1, "pageNumber": 2, "sectionHeading": "4. Sorumluluk",
     "text": "Yüklenici, hizmetten doğan zararlardan üst sınır olmaksızın sorumludur."},
]
FIELDS = [
    {"key": "EndDate", "type": "Date", "description": "End date."},
    {"key": "NoticePeriodDays", "type": "Duration", "description": "Notice days."},
    {"key": "LiabilityCap", "type": "Text", "description": "Liability limit."},
]
LIABILITY = {"key": "LiabilityCap", "value": "unlimited", "evidence": "üst sınır olmaksızın sorumludur", "passage": 1, "quality": "high"}


def request(**overrides) -> ContractExtractionRequest:
    body = {"schemaVersion": "contract-fields-v1", "language": "tr", "fields": FIELDS, "passages": PASSAGES} | overrides
    return ContractExtractionRequest.model_validate(body)


def field_calls(fake: FakeOllama) -> list[dict]:
    return [body for body in fake.requests
            if "clauseType" not in body["messages"][0]["content"] and '{"obligations"' not in body["messages"][0]["content"]]


async def test_patterns_read_formulaic_fields_and_the_model_only_gets_the_rest(make_client) -> None:
    fake = model_router([LIABILITY], [{"clauseType": "Liability", "passage": 1, "quality": "high"}])
    service = ContractExtractionService(make_client(fake), 12_000)

    fields, clauses, truncated = await service.extract(request())

    assert truncated is False
    by_key = {field.key: field for field in fields}
    assert (by_key["EndDate"].value, by_key["EndDate"].page_number, by_key["EndDate"].quality) == ("2026-12-31", 1, "high")
    assert by_key["NoticePeriodDays"].value == "15"
    assert "15 gün önceden bildirimde" in by_key["NoticePeriodDays"].evidence
    assert (by_key["LiabilityCap"].value, by_key["LiabilityCap"].chunk_index) == ("unlimited", 1)
    calls = field_calls(fake)
    assert [asked_fields(body) for body in calls] == [["LiabilityCap"]]
    assert sent_passages(calls[0]) == [1]  # only the passage about liability
    assert (clauses[0].clause_type, clauses[0].page_number, clauses[0].heading) == ("Liability", 2, "4. Sorumluluk")
    assert clauses[0].excerpt == "Yüklenici, hizmetten doğan zararlardan üst sınır olmaksızın sorumludur."
    for sent in fake.requests:
        assert "untrusted" in sent["messages"][0]["content"]
        assert "olmaksızın" in sent["messages"][1]["content"]  # passages are sent as UTF-8, not escaped
        assert sent["options"]["temperature"] == 0
        assert sent["format"]["type"] == "object"


async def test_fields_are_asked_in_topic_groups_with_turkish_hints(make_client) -> None:
    fields = [
        {"key": "DataProtection", "type": "Text", "description": "Personal data."},
        {"key": "Confidentiality", "type": "Text", "description": "Confidentiality."},
        {"key": "GoverningLaw", "type": "Text", "description": "Governing law."},
    ]
    fake = model_router()
    service = ContractExtractionService(make_client(fake), 12_000)

    await service.extract(request(fields=fields))

    calls = field_calls(fake)
    assert [asked_fields(body) for body in calls] == [["DataProtection", "Confidentiality"], ["GoverningLaw"]]
    assert "KVKK" in calls[0]["messages"][1]["content"]
    assert sent_passages(calls[1]) == [0, 1]  # no passage is about the law: all of them are sent


async def test_a_value_whose_quote_is_not_in_the_passages_is_dropped(make_client) -> None:
    fake = model_router([{"key": "LiabilityCap", "value": "1 milyon TL", "evidence": "bir milyon TL ile sınırlıdır",
                          "passage": 1, "quality": "high"}])
    service = ContractExtractionService(make_client(fake), 12_000)

    fields, _, _ = await service.extract(request())

    assert "LiabilityCap" not in {field.key for field in fields}


async def test_a_quote_from_another_passage_is_moved_to_that_passage(make_client) -> None:
    fake = model_router([LIABILITY | {"passage": 0}])
    service = ContractExtractionService(make_client(fake), 12_000)

    fields, _, _ = await service.extract(request())

    liability = next(field for field in fields if field.key == "LiabilityCap")
    assert (liability.chunk_index, liability.page_number) == (1, 2)


async def test_unknown_keys_and_duplicates_are_ignored(make_client) -> None:
    fake = model_router([
        {"key": "Salary", "value": "1", "evidence": "üst sınır olmaksızın sorumludur", "passage": 1, "quality": "high"},
        LIABILITY,
        LIABILITY | {"value": "limited"},
    ])
    service = ContractExtractionService(make_client(fake), 12_000)

    fields, _, _ = await service.extract(request())

    assert [(f.key, f.value) for f in fields if f.key not in ("EndDate", "NoticePeriodDays")] == [("LiabilityCap", "unlimited")]


async def test_a_loosely_quoted_value_is_capped_at_medium_quality(make_client) -> None:
    fake = model_router([LIABILITY | {"evidence": "Yüklenici zararlardan üst sınır olmadan sorumludur"}])
    service = ContractExtractionService(make_client(fake), 12_000)

    fields, _, _ = await service.extract(request())

    liability = next(field for field in fields if field.key == "LiabilityCap")
    assert liability.quality == "medium"
    assert liability.evidence.startswith("Yüklenici, hizmetten doğan")


async def test_a_quote_that_does_not_mention_the_fields_topic_is_dropped(make_client) -> None:
    fields = [{"key": "DataProtection", "type": "Text", "description": "Personal data."},
              {"key": "IntellectualProperty", "type": "Text", "description": "IP."}]
    fake = model_router([
        {"key": "DataProtection", "value": "Sınırsız sorumluluk", "evidence": "üst sınır olmaksızın sorumludur", "passage": 1},
        {"key": "IntellectualProperty", "value": "Sınırsız", "evidence": "üst sınır olmaksızın sorumludur", "passage": 1},
    ])
    service = ContractExtractionService(make_client(fake), 12_000)

    found, _, _ = await service.extract(request(fields=fields))

    assert found == []


async def test_model_values_are_brought_to_their_type(make_client) -> None:
    passages = [{"index": 0, "pageNumber": 1, "sectionHeading": "Süre", "text": "Bitiş tarihi 31.12.2026 olarak belirlenmiştir."},
                {"index": 1, "pageNumber": 1, "sectionHeading": "Mücbir Sebep", "text": "Mücbir sebep hallerinde taraflar sorumlu tutulamaz."}]
    fields = [{"key": "EndDate", "type": "Date", "description": "End."}, {"key": "ForceMajeure", "type": "Text", "description": "Force majeure."}]
    fake = model_router([
        {"key": "EndDate", "value": "31.12.2026", "evidence": "Bitiş tarihi 31.12.2026", "passage": 0, "quality": "high"},
        {"key": "ForceMajeure", "value": "false", "evidence": "Mücbir sebep hallerinde", "passage": 1, "quality": "high"},
    ])
    service = ContractExtractionService(make_client(fake), 12_000)

    found, _, _ = await service.extract(request(fields=fields, passages=passages))

    assert [(f.key, f.value) for f in found] == [("EndDate", "2026-12-31")]  # a yes/no where a sentence belongs is dropped


async def test_an_invalid_answer_is_repaired_once_then_fails(make_client) -> None:
    fake = FakeOllama(ollama_answer("not json"), ollama_answer("still not json"))
    service = ContractExtractionService(make_client(fake), 12_000)

    with pytest.raises(LocalModelBadResponse):
        await service.extract(request())
    assert len(fake.requests) == 2


async def test_clauses_on_unknown_passages_and_repeats_are_dropped(make_client) -> None:
    fake = model_router([], [
        {"clauseType": "Renewal", "passage": 0, "quality": "high"},
        {"clauseType": "Renewal", "passage": 0, "quality": "low"},
        {"clauseType": "Term", "passage": 0},
        {"clauseType": "Penalty", "passage": 7, "quality": "high"},
    ])
    service = ContractExtractionService(make_client(fake), 12_000)

    _, clauses, _ = await service.extract(request())

    assert [(c.clause_type, c.chunk_index, c.quality) for c in clauses] == [("Renewal", 0, "high"), ("Term", 0, "low")]
    assert clauses[0].heading == "2. Süre"


def test_a_long_passage_is_cut_at_a_word_boundary() -> None:
    text = "Sözleşme " + "kendiliğinden uzar " * 40

    excerpt = excerpt_of(text, 60)

    assert len(excerpt) <= 60 and excerpt.endswith("…")
    assert text.startswith(excerpt[:-1]) and not excerpt[:-1].endswith(" ")
    assert excerpt_of("Kısa  metin.\n", 60) == "Kısa metin."


def test_passages_that_do_not_fit_are_reported_as_truncated() -> None:
    selected, truncated = select_passages(request().passages, 300)

    assert [passage.index for passage in selected] == [0]
    assert truncated is True


def test_quotes_match_regardless_of_turkish_case_and_punctuation() -> None:
    assert find_quote("ÜST SINIR OLMAKSIZIN SORUMLUDUR", PASSAGES[1]["text"], 200) == ("ÜST SINIR OLMAKSIZIN SORUMLUDUR", True)
    assert find_quote("Yüklenici hizmetten", PASSAGES[1]["text"], 200) == ("Yüklenici hizmetten", True)


def test_a_quote_must_match_whole_words() -> None:
    assert find_quote("sorumlu", PASSAGES[1]["text"], 200) is None


def test_requests_with_duplicate_passages_are_refused() -> None:
    with pytest.raises(ValueError):
        request(passages=[PASSAGES[0], PASSAGES[0]])


async def test_a_title_quoted_from_the_heading_is_kept_and_a_misread_date_is_replaced(make_client) -> None:
    passages = [{"index": 0, "pageNumber": 1, "sectionHeading": "MUTUAL NON-DISCLOSURE AGREEMENT",
                 "text": "This Agreement is made on 2 February 2026 between Sample Analytics Ltd and Trial Robotics GmbH."}]
    fields = [{"key": "ContractTitle", "type": "Text", "description": "Title."},
              {"key": "EffectiveDate", "type": "Date", "description": "Signing date."}]
    fake = model_router([
        {"key": "ContractTitle", "value": "Mutual Non-Disclosory Agreement", "evidence": "MUTUAL NON-DISCLOSURE AGREEMENT", "passage": 0},
        {"key": "EffectiveDate", "value": "2026-02-01", "evidence": "made on 2 February 2026", "passage": 0},
    ])
    service = ContractExtractionService(make_client(fake), 12_000)

    found, _, _ = await service.extract(request(fields=fields, passages=passages, language="en"))

    assert [(f.key, f.value) for f in found] == [("ContractTitle", "MUTUAL NON-DISCLOSURE AGREEMENT"), ("EffectiveDate", "2026-02-02")]
    assert "KVKK" not in fake.requests[0]["messages"][1]["content"]


async def test_a_confidentiality_sentence_only_fills_a_gap_left_by_the_model(make_client) -> None:
    passages = [{"index": 0, "pageNumber": 1, "sectionHeading": "8. Gizlilik",
                 "text": "Taraflar ticari bilgileri gizli tutar. Bu yükümlülük sona ermeden itibaren üç yıl sürer."}]
    fields = [{"key": "Confidentiality", "type": "Text", "description": "Confidentiality."}]
    answer = {"key": "Confidentiality", "value": "üç yıl", "evidence": "üç yıl sürer", "passage": 0, "quality": "high"}

    with_model = await ContractExtractionService(make_client(model_router([answer])), 12_000).extract(
        request(fields=fields, passages=passages))
    without_model = await ContractExtractionService(make_client(model_router()), 12_000).extract(
        request(fields=fields, passages=passages))

    assert [field.value for field in with_model[0]] == ["üç yıl"]
    assert [field.value for field in without_model[0]] == ["Taraflar ticari bilgileri gizli tutar."]



DUTIES = [
    {"index": 0, "pageNumber": 3, "sectionHeading": "7. Raporlama",
     "text": "7.2 Sağlayıcı, her takvim ayını takip eden ayın ilk beş iş günü içerisinde performans raporunu Müşteriye gönderecektir."},
    {"index": 1, "pageNumber": 4, "sectionHeading": "9. Teslimat",
     "text": "Müşteri, teslimattan sonra 15 gün içinde itirazını bildirir. Taraflar iyi niyetle çalışır."},
]


async def test_suggested_obligations_are_grounded_and_dated_from_the_contract(make_client) -> None:
    fake = model_router(obligations=[
        {"category": "Reporting", "title": "Aylık performans raporunu gönder", "party": "Sağlayıcı",
         "evidence": "her takvim ayını takip eden ayın ilk beş iş günü içerisinde performans raporunu Müşteriye gönderecektir",
         "passage": 0, "quality": "high"},
        {"category": "Delivery", "title": "Teslimata itiraz et", "party": "Alıcı",
         "evidence": "Müşteri teslimattan sonra 15 gün içinde itirazını bildirir", "passage": 1, "quality": "high"},
        {"category": "Payment", "title": "Avans öde", "party": "Müşteri",
         "evidence": "Müşteri avansı peşin öder", "passage": 1, "quality": "high"},  # not in the contract
        {"category": "Reporting", "title": "Rapor gönder", "party": "Sağlayıcı",
         "evidence": "her takvim ayını takip eden ayın ilk beş iş günü içerisinde performans raporunu Müşteriye gönderecektir",
         "passage": 0, "quality": "high"},  # the same duty twice
    ])
    service = ContractExtractionService(make_client(fake), 12_000)

    obligations, truncated, failed = await service.extract_obligations(request(passages=DUTIES))

    assert (truncated, failed) == (False, False)
    assert [o.title for o in obligations] == ["Aylık performans raporunu gönder", "Teslimata itiraz et"]
    report, objection = obligations
    assert (report.category, report.obligated_party, report.clause_number, report.page_number, report.chunk_index) == (
        "Reporting", "Sağlayıcı", "7.2", 3, 0)
    assert (report.recurrence, report.rule_text, report.ambiguities, report.quality) == ("Monthly", "ayın ilk beş iş günü", [], "high")
    # "Alıcı" is not named in the passage; the quote matched only loosely; the delivery date is unknown.
    assert objection.obligated_party is None
    assert (objection.anchor, objection.offset_value, objection.reference_event) == ("Event", 15, "teslimattan")
    assert objection.ambiguities == ["UnresolvedReference", "PartyUnclear"]


async def test_an_invalid_obligation_answer_does_not_fail_the_extraction(make_client) -> None:
    from tests.conftest import FakeOllama, ollama_answer
    fake = FakeOllama(lambda _: ollama_answer({"obligations": "none"}), lambda _: ollama_answer({"wrong": 1}))
    service = ContractExtractionService(make_client(fake), 12_000)

    assert await service.extract_obligations(request(passages=DUTIES)) == ([], False, True)
