using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Termorai.Search;

/// <summary>Splits a user query into search terms the same way for every keyword search implementation.</summary>
public static class KeywordQuery
{
    private const int MinTermLength = 2;
    private const int MaxTerms = 16;
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static IReadOnlyList<string> Terms(string query)
    {
        return query
            .ToLower(Turkish)
            .Split(query.Where(c => !char.IsLetterOrDigit(c)).Distinct().ToArray(), StringSplitOptions.RemoveEmptyEntries)
            .Where(term => term.Length >= MinTermLength)
            .Distinct()
            .Take(MaxTerms)
            .ToList();
    }

    /// <summary>Share of the terms the text contains, 0..1.</summary>
    public static double Score(string text, IReadOnlyList<string> terms)
    {
        var lower = text.ToLower(Turkish);
        return terms.Count == 0 ? 0 : (double)terms.Count(term => lower.Contains(term, StringComparison.Ordinal)) / terms.Count;
    }
}
