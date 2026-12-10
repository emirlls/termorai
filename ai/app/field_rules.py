"""Deterministic help for a small extraction model: topic groups, Turkish hints, pattern rules and consistency checks.

A 1-2B model reads contracts well but confuses fields when it is asked for many at once (the confidentiality clause
lands in DataProtection, a cure period in NoticePeriodDays). So:
- fields are asked in small topic groups, each with only the passages about that topic (``FIELD_GROUPS``);
- fields that are easily confused carry a Turkish hint (``FIELD_HINTS``);
- formulaic facts of Turkish contracts (dates, notice and payment periods, amounts, currency, automatic renewal) are
  read by patterns, which win over the model (``rule_fields``);
- a model value whose quote does not even mention its topic is dropped (``supports``).
Nothing here guesses: every rule value comes with the sentence it was read from.
"""

from __future__ import annotations

import re
from dataclasses import dataclass

from app.grounding import fold

# ---------------------------------------------------------------------------------------------------------- groups

FIELD_GROUPS: dict[str, tuple[str, ...]] = {
    "parties-term": ("ContractTitle", "ContractType", "Parties", "EffectiveDate", "StartDate", "EndDate"),
    "renewal-termination": ("RenewalTerms", "AutoRenewal", "NoticePeriodDays", "TerminationTerms", "Penalties"),
    "payment": ("PaymentTerms", "PaymentDays", "PriceAdjustment", "Currency", "ContractValue"),
    "obligations": ("LiabilityCap", "Indemnity", "Confidentiality", "DataProtection", "IntellectualProperty"),
    "law-other": ("GoverningLaw", "Jurisdiction", "DisputeResolution", "Assignment", "ForceMajeure"),
}
GROUP_OF = {key: group for group, keys in FIELD_GROUPS.items() for key in keys}
OTHER_GROUP = "other"

# Words (folded, matched as substrings) that mark a passage as being about a group's topic.
GROUP_KEYWORDS: dict[str, tuple[str, ...]] = {
    "parties-term": ("taraf", "arasında", "imza", "akded", "sözleşme no", "başlar", "sona erer", "yürürlü", "süre",
                     "party", "parties", "between", "dated", "effective", "commence", "term", "expire"),
    "renewal-termination": ("uza", "yenile", "fesih", "feshe", "sona er", "bildirim", "ihbar", "cezai", "ceza",
                            "tazminat", "renew", "terminat", "notice", "penalt", "liquidated"),
    "payment": ("öde", "fatura", "bedel", "ücret", "fiyat", "toplam tutar", "kdv", "try", "eur", "usd", "türk lirası",
                "payment", "payable", "invoice", "fee", "price", "dollar", "euro"),
    "obligations": ("sorumlu", "tazmin", "zarar", "gizli", "ticari sır", "sırrı", "kişisel", "kvkk", "6698", "veri", "fikri", "telif",
                    "lisans", "liabil", "indemn", "confidential", "personal data", "gdpr", "intellectual", "licen"),
    "law-other": ("hukuk", "kanun", "mahkeme", "icra", "tahkim", "arabulucu", "uyuşmazlık", "devir", "devred", "devret",
                  "temlik", "mücbir", "afet", "law", "court", "arbitra", "dispute", "assign", "force majeure",
                  "jurisdiction"),
}

# ----------------------------------------------------------------------------------------------------------- hints

FIELD_HINTS: dict[str, str] = {
    "EffectiveDate": "İmza ya da yürürlük tarihi.",
    "StartDate": "Sözleşme süresinin başladığı tarih.",
    "EndDate": "Sözleşme süresinin bittiği tarih; yazmıyorsa hesaplama.",
    "AutoRenewal": "Bildirim yapılmadıkça kendiliğinden uzuyorsa true; yenileme ayrı bir anlaşma gerektiriyorsa false.",
    "NoticePeriodDays": "Yenilemeyi durdurmak ya da feshetmek için önceden verilecek bildirim süresi "
                        "(ör. 'en az 15 gün önce yazılı bildirim', 'üç ay önceden'). İhlalin giderilmesi için tanınan "
                        "süre ya da ödeme süresi değildir.",
    "TerminationTerms": "Hangi durumda feshedilebileceği.",
    "Penalties": "Cezai şart, gecikme cezası ya da fesih tazminatı.",
    "PaymentDays": "Fatura ya da teslimattan sonra ödeme için tanınan gün sayısı.",
    "ContractValue": "Sözleşmenin toplam bedeli. Yalnızca aylık ya da birim ücret yazıyorsa bu alanı boş bırak.",
    "PriceAdjustment": "Fiyatın değişip değişemeyeceği, kimin değiştirebileceği.",
    "LiabilityCap": "Sorumluluğun üst sınırı.",
    "Indemnity": "Bir tarafın diğerinin zararını tazmin etme yükümlülüğü.",
    "Confidentiality": "Ticari ya da gizli bilgilerin gizli tutulması ve süresi.",
    "DataProtection": "Yalnızca kişisel veri, KVKK, 6698 sayılı Kanun ya da GDPR geçen hüküm. Ticari bilgilerin "
                      "gizliliği bu alana girmez.",
    "IntellectualProperty": "Fikri mülkiyet, telif, lisans, patent ya da marka hükmü. Sorumluluk hükmü bu alana girmez.",
    "GoverningLaw": "Sözleşmeye uygulanacak hukuk.",
    "Jurisdiction": "Yetkili mahkemeler ya da icra daireleri.",
    "DisputeResolution": "Uyuşmazlığın çözüm yolu: mahkeme, tahkim ya da arabuluculuk.",
    "Assignment": "Sözleşmenin ya da hakların devri hakkındaki hüküm, bir cümle.",
    "ForceMajeure": "Mücbir sebep (doğal afet, savaş, salgın) hükmü.",
}

# A model value is kept only when its quote (or the heading of its passage) mentions the field's topic.
SUPPORT_KEYWORDS: dict[str, tuple[str, ...]] = {
    "StartDate": ("başla", "yürürlü", "commence", "start", "effective", "from"),
    "EndDate": ("sona er", "bitiş", "kadar", "expire", "end", "until", "terminat"),
    "AutoRenewal": ("uza", "yenile", "renew"),
    "RenewalTerms": ("uza", "yenile", "renew"),
    "NoticePeriodDays": ("bildirim", "ihbar", "önceden", "notice"),
    "TerminationTerms": ("fesih", "feshe", "sona erdir", "terminat"),
    "Penalties": ("ceza", "fesih tazminat", "tazminat", "penalt", "liquidated"),
    "PaymentDays": ("öde", "fatura", "payment", "payable", "invoice", "paid"),
    "PaymentTerms": ("öde", "fatura", "payment", "payable", "invoice", "paid"),
    "PriceAdjustment": ("fiyat", "bedel", "ücret", "artış", "endeks", "price", "fee"),
    "ContractValue": ("toplam", "sözleşme bedeli", "total", "contract value", "contract price"),
    "LiabilityCap": ("sorumlu", "liab"),
    "Indemnity": ("tazmin", "indemn"),
    "Confidentiality": ("gizli", "ticari sır", "sırrı", "ifşa", "confidential"),
    "DataProtection": ("kişisel", "kvkk", "6698", "gdpr", "veri koruma", "personal data", "data protection"),
    "IntellectualProperty": ("fikri", "sınai", "telif", "lisans", "patent", "marka", "intellectual", "copyright",
                             "licen", "trademark"),
    "GoverningLaw": ("hukuk", "kanun", "law"),
    "Jurisdiction": ("mahkeme", "icra", "court", "jurisdiction"),
    "DisputeResolution": ("uyuşmazlık", "ihtilaf", "mahkeme", "tahkim", "arabulucu", "dispute", "arbitra", "court",
                          "mediat"),
    "Assignment": ("devir", "devred", "devret", "temlik", "assign", "transfer"),
    "ForceMajeure": ("mücbir", "afet", "force majeure"),
}


def _has_any(text: str, words: tuple[str, ...]) -> bool:
    """Whether a word of the text starts with one of the words (Turkish suffixes follow the stem)."""
    folded = f" {fold(text)}"
    return any(f" {fold(word)}" in folded for word in words)


def is_about(group: str, heading: str | None, text: str) -> bool:
    """Whether a passage concerns a group's topic (always true for fields outside the known groups)."""
    words = GROUP_KEYWORDS.get(group)
    return words is None or _has_any(f"{heading or ''} {text}", words)


# Fields that share a section with others ("Süre ve Yenileme" holds the term, renewal and notice): for these the
# quote itself must mention the topic, the section heading is not enough.
STRICT_FIELDS = frozenset({"RenewalTerms", "AutoRenewal", "NoticePeriodDays", "TerminationTerms", "Penalties",
                           "PaymentDays", "PriceAdjustment", "ContractValue", "LiabilityCap", "Indemnity"})


def supports(key: str, evidence: str, heading: str | None) -> bool:
    """Whether a quote (with its passage heading, except for ``STRICT_FIELDS``) mentions its field's topic."""
    words = SUPPORT_KEYWORDS.get(key)
    if words is None:
        return True
    return _has_any(evidence if key in STRICT_FIELDS else f"{heading or ''} {evidence}", words)


def echoes_hint(key: str, value: str) -> bool:
    """Whether the model copied (part of) the field's hint as its value instead of reading the contract."""
    hint = FIELD_HINTS.get(key)
    return hint is not None and len(value.strip()) >= 4 and fold(value.strip().rstrip(".")) in fold(hint)


def describe(key: str, description: str, turkish: bool) -> str:
    """The field's description, with its Turkish hint for Turkish contracts only: a small model reading an English
    contract copies Turkish hint text into its answer."""
    hint = FIELD_HINTS.get(key) if turkish else None
    return f"{description} {hint}" if hint else description


TURKISH_LETTERS = re.compile(r"[çğışöüÇĞİŞÖÜ]")


def is_turkish(language: str | None, texts: list[str]) -> bool:
    if language:
        return language.lower().startswith("tr")
    sample = " ".join(texts)[:4000]
    return len(TURKISH_LETTERS.findall(sample)) > len(sample) / 200


def date_in_evidence(value: str, evidence: str) -> bool:
    """Whether the quote states the date's year and day, so a misread day (2 February read as 1 February) is caught.
    A quote with no year in it is not checked."""
    match = re.fullmatch(r"(\d{4})-(\d{2})-(\d{2})", value)
    if match is None or not re.search(r"\b\d{4}\b", evidence):
        return True
    year, _, day = match.groups()
    numbers = {int(n) for n in re.findall(r"\d+", evidence)}
    return int(year) in numbers and int(day) in numbers


# ---------------------------------------------------------------------------------------------- value normalization

_DAY_FIRST = re.compile(r"^(\d{1,2})[./](\d{1,2})[./](\d{4})$")


def normalize_value(field_type: str, value: str) -> str | None:
    """The model's value in the format of its type where it is unambiguous; None when it cannot be the type."""
    value = value.strip()
    if field_type == "Date":
        match = _DAY_FIRST.match(value)
        if match:
            day, month, year = (int(part) for part in match.groups())
            return f"{year:04d}-{month:02d}-{day:02d}" if 1 <= month <= 12 and 1 <= day <= 31 else None
        return value
    if field_type == "Boolean":
        lowered = fold(value)
        if lowered in ("true", "evet", "yes"):
            return "true"
        if lowered in ("false", "hayir", "no"):
            return "false"
        return None
    if field_type in ("Text", "PartyList") and fold(value) in ("true", "false", "evet", "hayir", "yes", "no"):
        return None  # a yes/no answer where a sentence is expected is a misplaced Boolean
    return value


# ---------------------------------------------------------------------------------------------------------- rules

@dataclass(frozen=True)
class RuleValue:
    key: str
    value: str
    passage: int
    evidence: str


_DATE = r"(\d{1,2})[./](\d{1,2})[./](\d{4})"
_NUMBER_WORDS = {
    "bir": 1, "iki": 2, "üç": 3, "dört": 4, "beş": 5, "altı": 6, "yedi": 7, "sekiz": 8, "dokuz": 9, "on": 10,
    "on bir": 11, "on iki": 12, "on beş": 15, "yirmi": 20, "otuz": 30, "kırk beş": 45, "altmış": 60, "doksan": 90,
}
_UNIT_DAYS = {"gün": 1, "hafta": 7, "ay": 30, "yıl": 365}
_AMOUNT_NUMBER = r"\d{1,3}(?:\.\d{3})+(?:,\d+)?|\d+(?:,\d+)?"
_CURRENCIES = (
    (re.compile(r"\bTRY\b|\bTL\b|Türk Lirası", re.IGNORECASE), "TRY"),
    (re.compile(r"\bEUR\b|\bAvro\b|\bEuro", re.IGNORECASE), "EUR"),
    (re.compile(r"\bUSD\b|ABD Doları|US dollars?|U\.S\. dollars?", re.IGNORECASE), "USD"),
    (re.compile(r"\bGBP\b|İngiliz Sterlini|pounds? sterling", re.IGNORECASE), "GBP"),
)
_SENTENCE = re.compile(r"(?<=[.!?])\s+|\n+")

_START = re.compile(_DATE + r"\s+tarihinde\s+(başlar|yürürlüğe girer)", re.IGNORECASE)
_END = re.compile(_DATE + r"\s+tarihinde\s+(?:\w+\s+){0,2}sona\s+erer", re.IGNORECASE)
_SIGNED = re.compile(_DATE + r"\s+tarihinde\s+(imzalanmıştır|imzalanmış|akdedilmiştir|yürürlüğe girer)", re.IGNORECASE)
_SIGNED_ON = re.compile(r"imza\s+tarihi\s+olan\s+" + _DATE, re.IGNORECASE)
_NOTICE = re.compile(
    r"(?:en az\s+)?(\d+|" + "|".join(sorted(_NUMBER_WORDS, key=len, reverse=True)) + r")\s+(gün|hafta|ay|yıl)\s+"
    r"(?:önce(?:den)?)\b[^.]{0,60}?\b(?:yazılı\s+)?(?:bildir|ihbar)",
    re.IGNORECASE,
)
_PAYMENT_DAYS = re.compile(r"(\d+)\s+gün\s+içinde", re.IGNORECASE)
_AUTO_RENEWAL_ON = re.compile(r"kendiliğinden[^.]{0,60}?(uzar|yenilen)|otomatik(?:man)?\s+olarak[^.]{0,40}?(uzar|yenilen)"
                              r"|automatically\s+renew|renews?\s+automatically|shall\s+be\s+renewed\s+automatically",
                              re.IGNORECASE)
_AUTO_RENEWAL_OFF = re.compile(r"yenile(?:nmesi|me)[^.]{0,60}?(mutabakat|anlaşma|onay)|kendiliğinden\s+(uzamaz|yenilenmez)"
                               r"|(?:shall|will|does)\s+not\s+(?:be\s+)?(?:automatically\s+)?renew", re.IGNORECASE)
# English dates: "2 February 2026", "February 2, 2026".
_MONTHS = {"january": 1, "february": 2, "march": 3, "april": 4, "may": 5, "june": 6, "july": 7, "august": 8,
           "september": 9, "october": 10, "november": 11, "december": 12}
_EN_DATE = r"(?:(\d{1,2})\s+(" + "|".join(_MONTHS) + r")\s+(\d{4})|(" + "|".join(_MONTHS) + r")\s+(\d{1,2}),?\s+(\d{4}))"
_EN_SIGNED = re.compile(r"\b(?:made|dated|entered\s+into|signed|effective)\s+(?:on|as\s+of)\s+" + _EN_DATE, re.IGNORECASE)
_EN_START = re.compile(r"\b(?:commences?|starts?|begins?)\s+on\s+" + _EN_DATE, re.IGNORECASE)
_EN_END = re.compile(r"\b(?:ends?|expires?|terminates?)\s+on\s+" + _EN_DATE, re.IGNORECASE)
_EN_NUMBER = r"(?:[a-z-]+\s+)?\(?(\d+)\)?"
_EN_NOTICE = re.compile(_EN_NUMBER + r"\s+(days?|months?)['’]?\s+(?:prior\s+|advance\s+)?(?:written\s+)?notice", re.IGNORECASE)
_EN_PAYMENT_DAYS = re.compile(r"\b(?:payable|paid|due)\s+within\s+" + _EN_NUMBER + r"\s+days", re.IGNORECASE)
_DATA_PROTECTION = re.compile(r"kişisel\s+veri|\b6698\b|\bKVKK\b|\bGDPR\b|personal\s+data|data\s+protection", re.IGNORECASE)
_ASSIGNMENT = re.compile(r"\bdevr(?:ed|et|in)\w*|\btemlik\w*|\bassign(?:s|ed|ment)?\b", re.IGNORECASE)
_LIABILITY_UNLIMITED = re.compile(r"sınırsız\s+(?:olarak\s+)?sorumlu|sorumluluğu\s+sınırsız|unlimited\s+liability"
                                  r"|liability\s+shall\s+be\s+unlimited", re.IGNORECASE)
_LIABILITY_LIMITED = re.compile(r"sorumlulu\w*\b[^.]{0,160}?\bile\s+sınırlı|liability[^.]{0,160}?\b(?:shall\s+not\s+exceed|"
                                r"is\s+limited\s+to|limited\s+to)", re.IGNORECASE)
_PARTY = r"([^,;:()]+?)\s*\((?:bundan\s+(?:böyle|sonra)\s*)?[\"“']?([^)\"”']+?)[\"”']?\)"
_PARTIES = re.compile(_PARTY + r"\s+ile\s+" + _PARTY + r"\s+arasında", re.IGNORECASE)
_NAME_STOP = re.compile(r"^(?:işbu|bu|sözleşme\w*|agreement|this)[,:]?$", re.IGNORECASE)
_COMPANY_SUFFIXES = frozenset({"a.ş.", "ltd.", "şti.", "ltd", "inc.", "gmbh", "llc", "limited", "anonim", "şirketi"})
_TOTAL_VALUE = re.compile(r"toplam\s+(bedel|tutar)|sözleşme\s+bedeli|total\s+(contract\s+)?(value|price|fees)", re.IGNORECASE)
_PERIODIC = re.compile(r"aylık|yıllık|haftalık|günlük|birim|monthly|annual|per\s+(month|year)", re.IGNORECASE)


def _iso(day: str, month: str, year: str) -> str | None:
    d, m, y = int(day), int(month), int(year)
    return f"{y:04d}-{m:02d}-{d:02d}" if 1 <= m <= 12 and 1 <= d <= 31 else None


def _en_iso(groups: tuple) -> str | None:
    day, month, year = (groups[0], groups[1], groups[2]) if groups[0] else (groups[4], groups[3], groups[5])
    return _iso(day, str(_MONTHS[month.lower()]), year)


def _days(amount: str, unit: str) -> int | None:
    count = int(amount) if amount.isdigit() else _NUMBER_WORDS.get(amount.lower())
    return None if count is None else count * _UNIT_DAYS[unit.lower()]


def _amount(text: str) -> str:
    """Turkish-written amount (1.250.000,00) as digits with a dot decimal separator (1250000.00)."""
    return text.replace(".", "").replace(",", ".")


def _party_name(text: str) -> str:
    """The company name at the end of the text before a role in brackets: the capitalized words, without the opening
    words of the sentence ("İşbu Hizmet Sözleşmesi Örnek Yazılım A.Ş." -> "Örnek Yazılım A.Ş.")."""
    words = text.split()
    name: list[str] = []
    for word in reversed(words):
        if not word[:1].isupper() or _NAME_STOP.match(word):
            break
        name.insert(0, word)
    # A name must start with a word of its own, not with a company suffix ("Ltd. Şti." alone is a cut-off name).
    while name and name[0].lower() in ("ve", "and"):
        name.pop(0)
    return " ".join(name) if name and name[0].lower() not in _COMPANY_SUFFIXES else ""


def _parties(sentence: str) -> str | None:
    match = _PARTIES.search(sentence)
    if match is None:
        return None
    first, first_role, second, second_role = (part.strip() for part in match.groups())
    names = _party_name(first), _party_name(second)
    if not all(names):
        return None
    return f"{names[0]} ({first_role}); {names[1]} ({second_role})"


_ABBREVIATIONS = frozenset({"a.ş.", "ltd.", "şti.", "no.", "inc.", "co.", "corp.", "vb.", "vs.", "md.", "s.", "e.g.", "i.e."})


def _sentences(text: str) -> list[str]:
    """Sentences of a passage; company abbreviations (A.Ş., Ltd. Şti.) and a lowercase continuation do not end one."""
    sentences, start = [], 0
    for match in _SENTENCE.finditer(text):
        before = text[start:match.start()].split()
        after = text[match.end():match.end() + 1]
        if match.group(0).strip(" \t") == "" and before and (before[-1].lower() in _ABBREVIATIONS or not (after.isupper() or after.isdigit())):
            continue
        sentences.append(text[start:match.start()])
        start = match.end()
    sentences.append(text[start:])
    return [sentence.strip() for sentence in sentences if sentence.strip()]


def rule_fields(passages: list[tuple[int, str]], wanted: set[str], evidence_limit: int,
                value_limit: int = 300) -> dict[str, RuleValue]:
    """Values read by patterns, first match per field in document order, each with the sentence it came from."""
    found: dict[str, RuleValue] = {}

    def add(key: str, value: str | None, passage: int, sentence: str) -> None:
        if value is not None and key in wanted and key not in found:
            found[key] = RuleValue(key, value, passage, sentence[:evidence_limit])

    for index, text in passages:
        for sentence in _sentences(text):
            folded = fold(sentence)
            if match := _START.search(sentence):
                add("StartDate", _iso(*match.groups()[:3]), index, sentence)
                if match.group(4).lower().startswith("yürürlüğe"):
                    add("EffectiveDate", _iso(*match.groups()[:3]), index, sentence)
            if match := _END.search(sentence):
                add("EndDate", _iso(*match.groups()), index, sentence)
            if match := _SIGNED.search(sentence):
                add("EffectiveDate", _iso(*match.groups()[:3]), index, sentence)
            if match := _SIGNED_ON.search(sentence):
                add("EffectiveDate", _iso(*match.groups()), index, sentence)
            if match := _NOTICE.search(sentence):
                days = _days(match.group(1), match.group(2))
                add("NoticePeriodDays", None if days is None else str(days), index, sentence)
            if match := _EN_SIGNED.search(sentence):
                add("EffectiveDate", _en_iso(match.groups()), index, sentence)
            if match := _EN_START.search(sentence):
                add("StartDate", _en_iso(match.groups()), index, sentence)
            if match := _EN_END.search(sentence):
                add("EndDate", _en_iso(match.groups()), index, sentence)
            if match := _EN_NOTICE.search(sentence):
                days = _days(match.group(1), "ay" if match.group(2).lower().startswith("month") else "gün")
                add("NoticePeriodDays", None if days is None else str(days), index, sentence)
            if match := _EN_PAYMENT_DAYS.search(sentence):
                add("PaymentDays", match.group(1), index, sentence)
            if _DATA_PROTECTION.search(sentence):
                add("DataProtection", sentence[:value_limit], index, sentence)
            if _ASSIGNMENT.search(sentence):
                add("Assignment", sentence[:value_limit], index, sentence)
            if "öde" in folded and not any(word in folded for word in ("fesih", "tazminat", "ceza")):
                if match := _PAYMENT_DAYS.search(sentence):
                    add("PaymentDays", match.group(1), index, sentence)
            if _AUTO_RENEWAL_OFF.search(sentence):
                add("AutoRenewal", "false", index, sentence)
                add("RenewalTerms", sentence[:value_limit], index, sentence)
            elif _AUTO_RENEWAL_ON.search(sentence):
                add("AutoRenewal", "true", index, sentence)
                add("RenewalTerms", sentence[:value_limit], index, sentence)
            if _LIABILITY_UNLIMITED.search(sentence):
                add("LiabilityCap", "Sınırsız" if fold("sınırsız") in folded else "Unlimited", index, sentence)
            elif _LIABILITY_LIMITED.search(sentence):
                add("LiabilityCap", sentence[:value_limit], index, sentence)
            add("Parties", _parties(sentence), index, sentence)
            for pattern, code in _CURRENCIES:
                currency = pattern.search(sentence)
                if currency is None:
                    continue
                add("Currency", code, index, sentence)
                if _TOTAL_VALUE.search(sentence) and not _PERIODIC.search(sentence):
                    before = sentence[: currency.start()]
                    amounts = re.findall(_AMOUNT_NUMBER, before)
                    if amounts:
                        add("ContractValue", _amount(amounts[-1]), index, sentence)
                break
    return found
