"""A cheap guess of the document language (Turkish or English) from letters and common words; no model needed."""

from __future__ import annotations

import re

TURKISH_LETTERS = set("çğıöşüÇĞİÖŞÜ")
TURKISH_WORDS = {"ve", "ile", "bir", "bu", "için", "olarak", "veya", "işbu", "madde", "taraf", "sözleşme", "gün"}
ENGLISH_WORDS = {"the", "and", "of", "to", "shall", "agreement", "party", "parties", "this", "with", "for", "days"}
WORD = re.compile(r"[^\W\d_]+", re.UNICODE)


def detect_language(text: str) -> str | None:
    sample = text[:20_000]
    words = [word.lower() for word in WORD.findall(sample)]
    if len(words) < 5:
        return None
    turkish = sum(word in TURKISH_WORDS for word in words) + sum(character in TURKISH_LETTERS for character in sample) / 5
    english = sum(word in ENGLISH_WORDS for word in words)
    if turkish == english:
        return None
    return "tr" if turkish > english else "en"
