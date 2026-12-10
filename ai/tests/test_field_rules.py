"""Pattern rules on phrasings other than the evaluation cases, so the rules are not only tuned to that set."""

import pytest

from app.field_rules import date_in_evidence, describe, echoes_hint, is_about, is_turkish, normalize_value, rule_fields, supports

ALL = {"StartDate", "EndDate", "EffectiveDate", "NoticePeriodDays", "PaymentDays", "Currency", "ContractValue", "AutoRenewal"}


def values(*texts: str) -> dict[str, str]:
    return {key: found.value for key, found in rule_fields(list(enumerate(texts)), ALL, 200).items()}


def test_dates_are_read_by_what_they_mark() -> None:
    assert values(
        "İşbu sözleşme 10/04/2026 tarihinde imzalanmıştır.",
        "Sözleşme 1.5.2026 tarihinde yürürlüğe girer ve 30.04.2028 tarihinde otomatik olarak sona erer.",
    ) == {"EffectiveDate": "2026-04-10", "StartDate": "2026-05-01", "EndDate": "2028-04-30"}


def test_notice_periods_are_turned_into_days() -> None:
    assert values("Taraflar iki ay önceden yazılı ihbarda bulunarak feshedebilir.")["NoticePeriodDays"] == "60"
    assert values("Fesih için en az 30 gün önce yazılı bildirim gerekir.")["NoticePeriodDays"] == "30"
    assert values("Kiracı bir yıl önceden bildirmek kaydıyla ayrılabilir.")["NoticePeriodDays"] == "365"


def test_a_cure_period_is_not_a_notice_period() -> None:
    assert "NoticePeriodDays" not in values("İhlal yazılı bildirimden itibaren 30 gün içinde giderilmezse sözleşme feshedilebilir.")


def test_payment_days_come_only_from_payment_sentences() -> None:
    assert values("Faturalar teslim tarihinden itibaren 60 gün içinde ödenir.")["PaymentDays"] == "60"
    assert "PaymentDays" not in values("Fesih tazminatı 30 gün içinde ödenir.")
    assert "PaymentDays" not in values("Kira her ayın ilk 5 günü içinde ödenir.")


def test_only_a_total_amount_is_a_contract_value() -> None:
    assert values("Toplam bedel 500.000 TL'dir.") == {"Currency": "TRY", "ContractValue": "500000"}
    assert values("Aylık hizmet bedeli 10.000 TL artı KDV'dir.") == {"Currency": "TRY"}
    assert values("Sözleşme bedeli 75.000,50 USD olup peşin ödenir.")["ContractValue"] == "75000.50"


@pytest.mark.parametrize(("text", "renews"), [
    ("Bildirim yapılmadıkça sözleşme kendiliğinden birer yıl uzar.", "true"),
    ("Sözleşme süre sonunda otomatik olarak yenilenir.", "true"),
    ("Sözleşmenin yenilenmesi tarafların yazılı anlaşmasına bağlıdır.", "false"),
    ("Sözleşme süre sonunda kendiliğinden yenilenmez.", "false"),
])
def test_automatic_renewal(text: str, renews: str) -> None:
    assert values(text)["AutoRenewal"] == renews


def test_the_first_match_wins_and_carries_its_sentence() -> None:
    found = rule_fields([(0, "Sözleşme 01.01.2026 tarihinde başlar."), (1, "Ek süre 01.01.2027 tarihinde başlar.")], ALL, 200)
    assert (found["StartDate"].value, found["StartDate"].passage) == ("2026-01-01", 0)
    assert found["StartDate"].evidence == "Sözleşme 01.01.2026 tarihinde başlar."


def test_only_wanted_fields_and_no_impossible_dates() -> None:
    assert rule_fields([(0, "Sözleşme 31.02.2026 tarihinde başlar ve 31.12.2026 tarihinde sona erer.")], {"EndDate"}, 200).keys() == {"EndDate"}
    assert "StartDate" not in values("Sözleşme 01.13.2026 tarihinde başlar.")


def test_model_values_are_normalized_only_when_unambiguous() -> None:
    assert normalize_value("Date", "05.01.2026") == "2026-01-05"
    assert normalize_value("Date", "2026-01-05") == "2026-01-05"
    assert normalize_value("Boolean", "Evet") == "true"
    assert normalize_value("Boolean", "belki") is None
    assert normalize_value("Text", "true") is None
    assert normalize_value("Text", "Türk hukuku") == "Türk hukuku"


def test_a_quote_must_mention_its_fields_topic() -> None:
    assert supports("DataProtection", "kişisel verileri 6698 sayılı Kanun'a uygun işler", None)
    assert not supports("DataProtection", "ticari bilgileri gizli tutar", "7. Gizlilik")
    assert supports("Confidentiality", "iki yıl boyunca saklar", "7. Gizlilik")  # the heading counts
    assert supports("ContractTitle", "anything", None)  # fields without topic words are not checked


def test_passages_are_matched_to_topic_groups() -> None:
    assert is_about("payment", "4. Ücret", "Bedel fatura tarihinden itibaren ödenir.")
    assert not is_about("payment", "7. Gizlilik", "Taraflar bilgileri gizli tutar.")
    assert is_about("other", None, "anything")


def test_a_value_copied_from_the_hint_is_recognized() -> None:
    assert echoes_hint("DataProtection", "Yalnızca kişisel veri")
    assert not echoes_hint("DataProtection", "Kişisel veriler 6698 sayılı Kanun'a uygun işlenir.")
    assert not echoes_hint("Parties", "Yalnızca kişisel veri")  # fields without a hint


def test_hints_are_given_for_turkish_contracts_only() -> None:
    assert "KVKK" in describe("DataProtection", "Personal data.", True)
    assert describe("DataProtection", "Personal data.", False) == "Personal data."
    assert is_turkish("tr", []) and not is_turkish("en", ["şçğ"])
    assert is_turkish(None, ["Taraflar kişisel verileri işler, gizliliği korur."])
    assert not is_turkish(None, ["The parties keep information confidential."])


def test_a_date_must_agree_with_its_quote() -> None:
    assert date_in_evidence("2026-02-02", "made on 2 February 2026")
    assert not date_in_evidence("2026-02-01", "made on 2 February 2026")
    assert date_in_evidence("2026-01-05", "05.01.2026 tarihinde imzalanmıştır")
    assert not date_in_evidence("2028-03-15", "otuz altı (36) ay devam eder")  # computed, not written


def test_parties_are_read_with_their_roles() -> None:
    found = rule_fields([(0, "Bu sözleşme Örnek Gıda Sanayi A.Ş. (Alıcı) ile Deneme Ambalaj Ticaret Ltd. Şti. (Tedarikçi) "
                             "arasında 15.02.2025 tarihinde akdedilmiştir.")], {"Parties", "EffectiveDate"}, 200)
    assert found["Parties"].value == "Örnek Gıda Sanayi A.Ş. (Alıcı); Deneme Ambalaj Ticaret Ltd. Şti. (Tedarikçi)"
    assert found["EffectiveDate"].value == "2025-02-15"  # the company abbreviations do not end the sentence
    named = rule_fields([(0, 'İşbu Kira Sözleşmesi, Mavi Gayrimenkul A.Ş. (bundan böyle "Kiraya Veren") ile Ada Kafe '
                             'Ltd. Şti. (bundan böyle "Kiracı") arasında imzalanmıştır.')], {"Parties"}, 200)
    assert named["Parties"].value == "Mavi Gayrimenkul A.Ş. (Kiraya Veren); Ada Kafe Ltd. Şti. (Kiracı)"
    assert "Parties" not in values("Taraflar (birlikte) ile ilgili hükümler aşağıdadır.")
    service = rule_fields([(0, "İşbu Danışmanlık Sözleşmesi Örnek Enerji A.Ş. (Müşteri) ile Deneme Danışmanlık Ltd. Şti. "
                               "(Danışman) arasında imzalanmıştır.")], {"Parties"}, 200)
    assert service["Parties"].value == "Örnek Enerji A.Ş. (Müşteri); Deneme Danışmanlık Ltd. Şti. (Danışman)"


def test_the_renewal_sentence_is_the_renewal_terms() -> None:
    found = rule_fields([(0, "Sözleşme 01.01.2026 tarihinde başlar. Taraflardan biri 30 gün önceden bildirimde "
                             "bulunmadıkça sözleşme kendiliğinden bir yıl uzar.")], {"RenewalTerms"}, 200)
    assert found["RenewalTerms"].value.startswith("Taraflardan biri 30 gün")


def test_liability_limits_are_quoted_and_unlimited_liability_is_named() -> None:
    assert values_of("Yüklenici zararlardan sınırsız olarak sorumludur.")["LiabilityCap"] == "Sınırsız"
    assert values_of("Liability shall be unlimited for fraud.")["LiabilityCap"] == "Unlimited"
    limited = "Tarafların toplam sorumluluğu, son on iki ayda ödenen bedel toplamı ile sınırlıdır."
    assert values_of(limited)["LiabilityCap"] == limited
    assert "LiabilityCap" not in values_of("Taraflar sözleşmeye uygun davranmaktan sorumludur.")


def values_of(text: str) -> dict[str, str]:
    return {key: found.value for key, found in rule_fields([(0, text)], {"LiabilityCap"}, 200).items()}


def test_in_shared_sections_the_quote_itself_must_mention_the_topic() -> None:
    assert not supports("RenewalTerms", "Sözleşme 01.01.2026 tarihinde başlar.", "2. Süre ve Yenileme")
    assert supports("RenewalTerms", "sözleşme kendiliğinden bir yıl uzar", "2. Süre")


EN = ALL | {"DataProtection", "Assignment"}


def en_values(*texts: str) -> dict[str, str]:
    return {key: found.value for key, found in rule_fields(list(enumerate(texts)), EN, 200).items()}


def test_english_dates_in_both_orders() -> None:
    assert en_values("This Agreement is dated as of March 15, 2026.", "The services start on 1 April 2026.",
                     "This Agreement expires on 31 March 2028.") == {
        "EffectiveDate": "2026-03-15", "StartDate": "2026-04-01", "EndDate": "2028-03-31"}


def test_english_notice_payment_and_renewal() -> None:
    found = en_values("The term renews automatically unless either party gives three (3) months' prior written notice.",
                      "All invoices are due within forty-five (45) days.")
    assert (found["AutoRenewal"], found["NoticePeriodDays"], found["PaymentDays"]) == ("true", "90", "45")
    assert en_values("This Agreement will not renew automatically.")["AutoRenewal"] == "false"
    assert "NoticePeriodDays" not in en_values("A breach must be cured within 30 days of written notice.")


def test_data_protection_and_assignment_sentences_are_quoted() -> None:
    found = en_values("Müşteri verileri KVKK hükümlerine uygun olarak saklanır.",
                      "Yüklenici, sözleşmeden doğan alacaklarını üçüncü kişilere temlik edemez.")
    assert found["DataProtection"].startswith("Müşteri verileri KVKK")
    assert found["Assignment"].startswith("Yüklenici, sözleşmeden doğan alacaklarını")
    assert "DataProtection" not in en_values("Taraflar ticari bilgileri gizli tutar.")
    assert "Assignment" not in en_values("Each party shall designate a project manager.")


FULL = EN | {"Parties", "Penalties", "TerminationTerms", "LiabilityCap", "Indemnity", "IntellectualProperty",
             "GoverningLaw", "DisputeResolution", "RenewalTerms"}


def full(*texts: str) -> dict[str, str]:
    return {key: found.value for key, found in rule_fields(list(enumerate(texts)), FULL, 200).items()}


def values_with(texts: list[str], headings: list[str | None]) -> dict[str, str]:
    found = rule_fields(list(enumerate(texts)), FULL, 200, headings=dict(enumerate(headings)))
    return {key: value.value for key, value in found.items()}


def test_turkish_month_names_and_written_numbers_are_read() -> None:
    found = full("Sözleşme 3 Şubat 2027 tarihinde imzalanmış olup imza tarihinde yürürlüğe girer.",
                   "Süre 1 MART 2027 tarihinde başlar.",
                   "Taraflardan biri dört (4) ay önceden yazılı bildirimde bulunarak sözleşmeyi feshedebilir.",
                   "Distribütör faturaları kırk beş (45) gün içinde öder.")
    assert (found["EffectiveDate"], found["StartDate"], found["NoticePeriodDays"], found["PaymentDays"]) == (
        "2027-02-03", "2027-03-01", "120", "45")
    assert full("Kiracı en az on beş gün önce bildirimde bulunmalıdır.")["NoticePeriodDays"] == "15"


def test_signing_and_end_dates_in_longer_sentences() -> None:
    found = full("Sözleşme 31.12.2027 tarihinde başkaca bir bildirime gerek olmaksızın sona erer.",
                   "İşbu sözleşme 10.01.2027 tarihinde iki nüsha olarak düzenlenip imza altına alınmıştır.")
    assert (found["EndDate"], found["EffectiveDate"]) == ("2027-12-31", "2027-01-10")
    assert full("Sözleşme 30 Haziran 2028 tarihine kadar yürürlükte kalır.")["EndDate"] == "2028-06-30"
    assert full("This Agreement is made on 4th May 2027 between the parties.")["EffectiveDate"] == "2027-05-04"


def test_notice_by_notary_and_deemed_renewal() -> None:
    found = full("Taraflardan biri bitiş tarihinden en geç altmış (60) gün önce noter aracılığıyla ihtarname "
                   "göndermediği takdirde sözleşme bir yıl için kendiliğinden yenilenir.")
    assert (found["NoticePeriodDays"], found["AutoRenewal"]) == ("60", "true")
    assert full("Bildirim yapılmazsa sözleşme bir yıl uzamış sayılır.")["AutoRenewal"] == "true"
    english = full("This Agreement will renew for successive one-year terms unless either party notifies the other "
                     "at least sixty (60) days before the end of the term.")
    assert (english["AutoRenewal"], english["NoticePeriodDays"]) == ("true", "60")


def test_a_notice_about_prices_is_not_the_notice_period() -> None:
    assert "NoticePeriodDays" not in full("Satıcı fiyat listesini otuz (30) gün önceden yazılı bildirimle günceller.")
    assert "NoticePeriodDays" not in full("Provider may increase the fees by giving notice at least 30 days before renewal.")


def test_parties_introduced_side_by_side() -> None:
    found = full("1.1. Bir tarafta Atatürk Cad. No: 5 Konak/İzmir adresinde mukim Örnek Yazılım Anonim Şirketi "
                   "(bundan böyle kısaca “Satıcı” olarak anılacaktır), diğer tarafta 1203. Sokak No: 7 adresinde mukim "
                   "Deneme Gıda Ltd. Şti. (bundan böyle kısaca “Alıcı” olarak anılacaktır) arasında akdedilmiştir.")
    assert found["Parties"] == "Örnek Yazılım Anonim Şirketi (Satıcı); Deneme Gıda Ltd. Şti. (Alıcı)"


def test_a_passing_mention_of_transfer_or_personal_data_is_not_the_clause() -> None:
    assert "Assignment" not in full("Alıcıya münhasır olmayan ve devredilemez bir kullanım hakkı tanınır.")
    assert "Assignment" not in full("Customer may assign each user license to a named employee.")
    assert "DataProtection" not in full('"Customer Personal Data" means personal data in Customer Data.')
    found = values_with(["Lisans Alan, Lisans Veren'in onayı olmadan sözleşmeyi devredemez.",
                         "Satıcı, alacaklarını yazılı onay olmadan temlik edemez."], ["Lisans", "Devir"])
    assert found["Assignment"].startswith("Satıcı, alacaklarını")  # the section about assignment wins


def test_clause_sentences_are_quoted_without_their_number() -> None:
    found = full("10.1. Satıcının toplam sorumluluğu, son on iki ayda ödenen bedellerle sınırlıdır.",
                   "7.2. Hizmet seviyesinin sağlanamaması halinde Satıcı aylık bedelin %5'i oranında cezai şart öder.",
                   "11.1. Taraflardan biri ihlalin otuz gün içinde giderilmemesi halinde sözleşmeyi feshedebilir.",
                   "5.1. Yazılım üzerindeki fikri mülkiyet hakları Satıcı'ya aittir.",
                   "8. Satıcı, üçüncü kişilerin taleplerinden doğan zararları tazmin eder.",
                   "12. Bu sözleşmede hüküm bulunmayan hallerde Türk Borçlar Kanunu hükümleri uygulanır.",
                   "13. Uyuşmazlıklar İstanbul Tahkim Merkezi kurallarına göre çözülür.")
    assert found["LiabilityCap"].startswith("Satıcının toplam sorumluluğu")
    assert found["Penalties"].startswith("Hizmet seviyesinin")
    assert found["TerminationTerms"].startswith("Taraflardan biri")
    assert found["IntellectualProperty"].startswith("Yazılım üzerindeki")
    assert found["Indemnity"].startswith("Satıcı, üçüncü kişilerin")
    assert "Borçlar Kanunu" in found["GoverningLaw"]
    assert "Tahkim" in found["DisputeResolution"]
    assert full("Danışmanın sorumluluğu son altı ayda ödenen ücretlerin toplamını aşamaz.")["LiabilityCap"]


def test_a_cezai_sart_wins_over_a_late_payment_penalty() -> None:
    found = full("Geciken ödemeler için günlük binde üç gecikme cezası uygulanır.",
                   "Gizlilik ihlalinde 100.000 TL cezai şart ödenir.")
    assert found["Penalties"].startswith("Gizlilik ihlalinde")


def test_parties_listed_as_labels_or_lines() -> None:
    labelled = full("Kiraya Veren: Ayşe Yılmaz (T.C. Kimlik No: 1***) Kiracı: Mavi Kafe Limited Şirketi "
                    "Kiralananın Adresi: Konak/İzmir")
    assert labelled["Parties"] == "Ayşe Yılmaz (Kiraya Veren); Mavi Kafe Limited Şirketi (Kiracı)"
    with_address = full("Hizmet Alan: Örnek Lojistik A.Ş., Tuzla/İstanbul.\nDanışman: Deneme Danışmanlık Ltd. Şti., Ankara.")
    assert with_address["Parties"] == "Örnek Lojistik A.Ş. (Hizmet Alan); Deneme Danışmanlık Ltd. Şti. (Danışman)"
    lines = full("1.1. ÖRNEK KOZMETİK A.Ş., Kayseri (“Üretici”).\n1.2. DENEME DAĞITIM LTD. ŞTİ., İzmir (“Distribütör”).")
    assert lines["Parties"] == "ÖRNEK KOZMETİK A.Ş. (Üretici); DENEME DAĞITIM LTD. ŞTİ. (Distribütör)"


def test_a_pdf_line_break_inside_a_name_does_not_end_the_sentence() -> None:
    found = full("İşbu Sözleşme, Örnek Enerji Sanayi ve Ticaret A.Ş. (“Örnek”) ile 1203.\nCadde No: 9 adresinde yerleşik "
                 "Deneme Mühendislik Ltd. Şti.\n(“Deneme”) arasında imzalanmıştır.")
    assert found["Parties"] == "Örnek Enerji Sanayi ve Ticaret A.Ş. (Örnek); Deneme Mühendislik Ltd. Şti. (Deneme)"

