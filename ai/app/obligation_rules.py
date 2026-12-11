"""Reads the date rule of an obligation from the contract's own words, without the model.

A small model is unreliable at turning "within 10 business days after delivery" into a structured rule, so the rule
is read here from the sentence the model quoted: a fixed date, a recurrence, and an offset from a contract date
(start, effective or end date) or from an event the contract names (delivery, acceptance...). An event is never
turned into a calendar date: its date is unknown until it happens, so the rule is kept and the reference is
reported as unresolved. Anything not found is reported as an ambiguity for the reviewer instead of guessed.
"""

from __future__ import annotations

import re
from dataclasses import dataclass, field

from app.grounding import fold

_NUMBER_WORDS = {
    "bir": 1, "iki": 2, "üç": 3, "dört": 4, "beş": 5, "altı": 6, "yedi": 7, "sekiz": 8, "dokuz": 9, "on": 10,
    "on beş": 15, "yirmi": 20, "otuz": 30, "kırk beş": 45, "altmış": 60, "doksan": 90,
    "one": 1, "two": 2, "three": 3, "five": 5, "seven": 7, "ten": 10, "fifteen": 15, "thirty": 30, "sixty": 60,
    "ninety": 90,
}
_COUNT = r"(?:(\d{1,4})|(" + "|".join(sorted(_NUMBER_WORDS, key=len, reverse=True)) + r"))"
# "10 (on) iş günü", "on (10) gün", "30 days", "2 months"
_OFFSET = re.compile(
    r"\b" + _COUNT + r"\s*(?:\(\s*(?:\d{1,4}|[^\W\d_]+(?:\s[^\W\d_]+)?)\s*\)\s*)?"
    r"(iş\s+gün\w*|takvim\s+gün\w*|gün\w*|hafta\w*|ay(?:\b|da|lık|dan|ı\b)|"
    r"business\s+days?|working\s+days?|calendar\s+days?|days?|weeks?|months?)",
    re.IGNORECASE,
)
_HOURS = re.compile(r"\b\d{1,3}\s*(?:\(\s*[^)]{1,20}\)\s*)?(?:saat|hours?)\b", re.IGNORECASE)
_BEFORE = re.compile(r"^\W*(?:\S+\s+){0,6}?(?:önce\w*|evvel|before|prior\s+to|in\s+advance)", re.IGNORECASE)
_DATE = re.compile(r"\b(\d{1,2})[./](\d{1,2})[./](\d{4})\b")

_RECURRENCE = (
    ("Quarterly", re.compile(r"üç\s+ayda\s+bir|3\s+ayda\s+bir|her\s+çeyrek|çeyrek\s+dönem|quarterly|every\s+(?:three|3)\s+months",
                             re.IGNORECASE)),
    ("Monthly", re.compile(r"her\s+ay\b|her\s+takvim\s+ay|aylık|ayda\s+bir|monthly|every\s+month|each\s+(?:calendar\s+)?month",
                           re.IGNORECASE)),
    ("Yearly", re.compile(r"her\s+yıl|yıllık|yılda\s+bir|annual(?:ly)?|every\s+year|each\s+year|yearly", re.IGNORECASE)),
)

_ANCHORS = (
    ("EndDate", re.compile(r"bitiş|sona\s+er|süre(?:nin|si)\s+(?:sonu|bitim)|bitim|end\s+date|expir|end\s+of\s+the\s+term",
                           re.IGNORECASE)),
    ("StartDate", re.compile(r"başlangıç|başla(?:dığı|ma)|commencement|start\s+date", re.IGNORECASE)),
    ("EffectiveDate", re.compile(r"yürürlü|imza\s+tarih|effective\s+date|date\s+of\s+signature", re.IGNORECASE)),
)
# The words just before an offset that name what it counts from: "teslimattan itibaren 10 gün", "kabulünden sonra".
# A lowercase word before it belongs to the event ("malın teslimatından"); a capitalized one is a party name.
# An optional word before the event joins it ("fatura tarihinden"), unless it is the object of the duty
# ("kurulumu teslimattan": accusative, ending in ı/i/u/ü).
_EVENT_BEFORE = re.compile(r"\b((?-i:[a-zçğıöşü]*[a-hj-tv-zçğöş]\s+)?[^\W\d_]+(?:d[ae]n|t[ae]n))\s+(?:itibaren\s+|sonra(?:ki)?\s+|önce\s+)?(?:en\s+(?:geç|az)\s+)?$",
                           re.IGNORECASE)
_EVENT_AFTER = re.compile(r"^\W*(?:içinde|içerisinde)?\s*(?:after|following|of|from)\s+(?:the\s+)?([a-z]+(?:\s+[a-z]+)?)",
                          re.IGNORECASE)
_PERIODIC = re.compile(r"^\s*bir\b", re.IGNORECASE)
# Not the start of a clock: "ayın ilk beş iş günü" is a day of the month, kept as the rule text with the recurrence.
_OF_MONTH = re.compile(r"ay(?:ın|ı\s+takip\s+eden\s+ay(?:ın)?)\s+(?:ilk\s+)?$", re.IGNORECASE)


@dataclass
class DateRule:
    recurrence: str = "None"
    anchor: str | None = None
    offset_value: int | None = None
    offset_unit: str | None = None
    fixed_date: str | None = None
    reference_event: str | None = None
    rule_text: str | None = None
    ambiguities: list[str] = field(default_factory=list)


def _count(match: re.Match) -> int | None:
    digits, words = match.group(1), match.group(2)
    if digits:
        return int(digits)
    return _NUMBER_WORDS.get(words.lower()) if words else None


def _unit(text: str) -> tuple[str, int] | None:
    """The offset unit and the factor to it: weeks are counted as 7 days."""
    word = fold(text)
    if word.startswith(("iş gün", "business", "working")):
        return "BusinessDays", 1
    if word.startswith(("hafta", "week")):
        return "Days", 7
    if word.startswith(("gün", "takvim", "calendar", "day")):
        return "Days", 1
    if word.startswith(("ay", "month")):
        return "Months", 1
    return None


def _around(sentence: str, start: int, end: int, before: int = 40, after: int = 30) -> str:
    """The words around a match, cut at word boundaries: what the reviewer reads as the rule."""
    left = max(0, start - before)
    if left > 0:
        space = sentence.find(" ", left)
        left = space + 1 if 0 <= space < start else start
    right = min(len(sentence), end + after)
    if right < len(sentence):
        space = sentence.rfind(" ", end, right)
        right = space if space > end else end
    return sentence[left:right].strip(" ,;")


def read_date_rule(sentence: str) -> DateRule:
    """The date rule one contract sentence states; ``sentence`` is the quote the model gave, as it stands there."""
    rule = DateRule()
    for name, pattern in _RECURRENCE:
        if pattern.search(sentence):
            rule.recurrence = name
            break

    date = _DATE.search(sentence)
    if date:
        day, month, year = (int(part) for part in date.groups())
        if 1 <= month <= 12 and 1 <= day <= 31:
            rule.fixed_date = f"{year:04d}-{month:02d}-{day:02d}"
            rule.anchor = "FixedDate"
            rule.rule_text = date.group(0)
            return rule

    for match in _OFFSET.finditer(sentence):
        if _OF_MONTH.search(sentence[: match.start()]):
            rule.rule_text = _around(sentence, match.start(), match.end(), before=12, after=0)
            continue
        if _PERIODIC.match(sentence[match.end():]):
            continue  # "üç ayda bir": a recurrence, not an offset
        count = _count(match)
        unit = _unit(match.group(3))
        if not count or unit is None:
            continue
        name, factor = unit
        before = sentence[: match.start()]
        after = sentence[match.end():]
        signed = count * factor
        rule.offset_unit = name
        rule.rule_text = _around(sentence, match.start(), match.end())
        anchor = next((anchor for anchor, pattern in _ANCHORS if pattern.search(sentence)), None)
        rule.offset_value = -signed if _BEFORE.search(after) else signed
        if anchor:
            rule.anchor = anchor
            return rule
        event = _EVENT_BEFORE.search(before) or _EVENT_AFTER.search(after)
        if event:
            rule.anchor = "Event"
            rule.reference_event = event.group(1).strip()[:80]
            rule.ambiguities.append("UnresolvedReference")
            return rule
        # "within 10 days" with nothing it counts from: kept as a period, the reviewer says from when.
        rule.anchor = "Event"
        rule.ambiguities.append("UnresolvedReference")
        return rule

    if _HOURS.search(sentence):
        rule.rule_text = _HOURS.search(sentence).group(0)
        rule.ambiguities.append("HoursDeadline")
        return rule

    if rule.recurrence == "None" and rule.rule_text is None:
        rule.ambiguities.append("NoDate")
    return rule


_CLAUSE_NUMBER = re.compile(r"^\s*(?:madde|article|section|md\.?)?\s*(\d{1,3}(?:\.\d{1,3}){0,3})\b", re.IGNORECASE)


def clause_number(heading: str | None, text: str) -> str | None:
    """The clause number the heading or the passage starts with ("7.2"), when there is one."""
    for candidate in (text, heading or ""):
        match = _CLAUSE_NUMBER.match(candidate)
        if match:
            return match.group(1).rstrip(".")
    return None


# Passages worth sending to the model: those that say someone has to do something.
_DUTY = re.compile(
    r"yükümlü|zorunda|zorunlu|mecbur|\w+(?:mak|mek)la\s+yükümlü|\w+(?:acak|ecek)(?:tır|tir|tur|tür)\b|\w+(?:malı|meli)(?:dır|dir)?\b"
    r"|gönder|bildir|teslim|öde|rapor|sigorta|denetim|bakım|sertifika|ceza|fesih|yenile|fiyat"
    r"|\bshall\b|\bmust\b|\bwill\s+(?:provide|deliver|pay|notify|send|submit|maintain)\b|\bagrees?\s+to\b",
    re.IGNORECASE,
)


def states_duty(text: str) -> bool:
    return bool(_DUTY.search(text))
