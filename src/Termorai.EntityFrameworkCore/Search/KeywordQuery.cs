using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Termorai.Search;

/// <summary>
/// Splits a user query into search terms the same way for every keyword search implementation. A question is written
/// in sentences ("… kaç gün ve kendiliğinden yenileniyor mu?"), so question words and conjunctions are dropped and a
/// clause matching any term counts, ranked by how many it matches. Turkish adds suffixes to words, so a longer word is
/// cut to a stem that matches its other forms ("sözleşmesinde" → "sözleşmesi"); words with digits are kept whole.
/// </summary>
public static class KeywordQuery
{
    private const int MinTermLength = 2;
    private const int MaxTerms = 16;
    private const int MinStemLength = 5;
    private const int StemSuffixLength = 3;
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly HashSet<string> StopWords =
    [
        // Turkish question words, conjunctions and particles.
        "ve", "veya", "ya", "ile", "ama", "fakat", "de", "da", "ki", "mi", "mı", "mu", "mü", "ne", "neler", "nedir", "kaç",
        "nasıl", "hangi", "hangisi", "nerede", "niçin", "neden", "bu", "şu", "o", "bir", "için", "gibi", "olarak",
        "var", "yok", "mıdır", "midir", "mudur", "müdür", "göre", "her", "en",
        // English.
        "the", "a", "an", "of", "and", "or", "is", "are", "what", "how", "which", "when", "in", "on", "to", "for", "does",
        "do", "it", "this", "that", "with", "by", "be"
    ];

    public static IReadOnlyList<string> Terms(string query)
    {
        return query
            .ToLower(Turkish)
            .Split(query.Where(c => !char.IsLetterOrDigit(c)).Distinct().ToArray(), StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Length >= MinTermLength && !StopWords.Contains(word))
            .Select(Stem)
            .Distinct()
            .Take(MaxTerms)
            .ToList();
    }

    /// <summary>
    /// A PostgreSQL <c>to_tsquery</c> expression matching any of the terms, words by their beginning; null when the
    /// query has no terms. Terms hold letters and digits only, so nothing in them is tsquery syntax.
    /// </summary>
    public static string? ToTsQuery(string query)
    {
        var terms = Terms(query);
        return terms.Count == 0 ? null : string.Join(" | ", terms.Select(term => term.Any(char.IsDigit) ? term : term + ":*"));
    }

    /// <summary>Share of the terms the text contains, 0..1.</summary>
    public static double Score(string text, IReadOnlyList<string> terms)
    {
        var lower = text.ToLower(Turkish);
        return terms.Count == 0 ? 0 : (double)terms.Count(term => lower.Contains(term, StringComparison.Ordinal)) / terms.Count;
    }

    private static string Stem(string word)
    {
        return word.Any(char.IsDigit) || word.Length <= MinStemLength
            ? word
            : word[..Math.Max(MinStemLength, word.Length - StemSuffixLength)];
    }
}
