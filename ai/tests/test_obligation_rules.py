import pytest

from app.obligation_rules import clause_number, read_date_rule, states_duty


@pytest.mark.parametrize(
    ("sentence", "expected"),
    [
        ("Sözleşme bitiş tarihinden en az 60 gün önce fesih bildirimi yapılmazsa sözleşme bir yıl uzar.",
         ("None", "EndDate", -60, "Days", None, None)),
        ("Yüklenici, malın teslimatından itibaren 10 (on) iş günü içinde kabul tutanağını imzalatmakla yükümlüdür.",
         ("None", "Event", 10, "BusinessDays", None, "malın teslimatından")),
        ("The Supplier shall deliver the report within 30 days after acceptance.",
         ("None", "Event", 30, "Days", None, "acceptance")),
        ("Müşteri faturayı 15.03.2027 tarihine kadar öder.", ("None", "FixedDate", None, None, "2027-03-15", None)),
        ("Fiyatlar üç ayda bir gözden geçirilir.", ("Quarterly", None, None, None, None, None)),
        ("Hizmet bedeli her yıl ÜFE oranında güncellenir.", ("Yearly", None, None, None, None, None)),
        ("Kiracı, işyerini iki hafta önceden haber vererek denetime açar.", ("None", "Event", -14, "Days", None, None)),
    ],
)
def test_the_date_rule_is_read_from_the_sentence(sentence: str, expected: tuple) -> None:
    rule = read_date_rule(sentence)
    assert (rule.recurrence, rule.anchor, rule.offset_value, rule.offset_unit, rule.fixed_date, rule.reference_event) == expected


def test_a_day_of_the_month_is_kept_as_text_with_the_recurrence() -> None:
    rule = read_date_rule("Sağlayıcı, her takvim ayını takip eden ayın ilk beş iş günü içerisinde raporu gönderecektir.")
    assert (rule.recurrence, rule.anchor, rule.offset_value) == ("Monthly", None, None)
    assert rule.rule_text == "ayın ilk beş iş günü"
    assert rule.ambiguities == []


def test_an_event_date_is_never_made_up() -> None:
    rule = read_date_rule("Müşteri, teslimattan sonra 15 gün içinde itirazını bildirir.")
    assert rule.fixed_date is None and rule.reference_event == "teslimattan"
    assert rule.ambiguities == ["UnresolvedReference"]


def test_the_object_of_the_duty_is_not_part_of_the_event() -> None:
    assert read_date_rule("Sağlayıcı, kurulumu teslimattan itibaren 10 iş günü içinde tamamlar.").reference_event == "teslimattan"
    assert read_date_rule("Müşteri, fatura tarihinden itibaren 30 gün içinde öder.").reference_event == "fatura tarihinden"


def test_what_cannot_be_dated_is_reported() -> None:
    assert read_date_rule("Kiracı sigorta poliçesini yenilemekle yükümlüdür.").ambiguities == ["NoDate"]
    hours = read_date_rule("Sağlayıcı kritik olayları 4 saat içinde bildirir.")
    assert (hours.rule_text, hours.ambiguities) == ("4 saat", ["HoursDeadline"])


def test_clause_numbers_and_duties() -> None:
    assert clause_number("7. Raporlama", "7.2 Sağlayıcı ...") == "7.2"
    assert clause_number("7.2 Raporlama", "Sağlayıcı ...") == "7.2"
    assert clause_number(None, "Madde 12 - Sigorta ...") == "12"
    assert clause_number("Raporlama", "Sağlayıcı ...") is None
    assert states_duty("Sağlayıcı raporu göndermekle yükümlüdür.")
    assert states_duty("The Supplier shall notify the Customer.")
    assert not states_duty("Bu sözleşmede geçen terimler aşağıdaki anlamlara gelir.")
