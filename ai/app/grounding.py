"""Checks that a quote the model gives really is in the passage it names.

A small model often quotes loosely (changed spacing, case, punctuation or a dropped word). A quote is accepted when
it is in the passage after normalization; otherwise the passage sentence that shares most of its words replaces it,
when that overlap is high enough. Anything else is not supported: a value without a real quote is never returned.
"""

from __future__ import annotations

import re

WORD = re.compile(r"[^\W_]+", re.UNICODE)
SENTENCE = re.compile(r"(?<=[.!?;:])\s+|\n+")
MIN_OVERLAP = 0.6


def fold(text: str) -> str:
    """Case-, punctuation- and space-insensitive form; Turkish dotted and dotless i fold to the same letter."""
    text = text.replace("İ", "i").replace("I", "i").replace("ı", "i").lower()
    return " ".join(WORD.findall(text))


def find_quote(quote: str | None, passage: str, max_length: int) -> tuple[str, bool] | None:
    """The quote as it stands in the passage and whether it matched exactly; None when the passage does not hold it."""
    if not quote or not quote.strip():
        return None
    folded_quote = fold(quote)
    if folded_quote and f" {folded_quote} " in f" {fold(passage)} ":
        return quote.strip()[:max_length], True

    wanted = set(folded_quote.split())
    if not wanted:
        return None
    best, best_overlap = None, 0.0
    for sentence in SENTENCE.split(passage):
        if not sentence.strip():
            continue
        overlap = len(wanted & set(fold(sentence).split())) / len(wanted)
        if overlap > best_overlap:
            best, best_overlap = sentence.strip(), overlap
    if best is None or best_overlap < MIN_OVERLAP:
        return None
    return best[:max_length], False
