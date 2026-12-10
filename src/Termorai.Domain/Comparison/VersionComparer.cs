using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Termorai.Enums;
using Termorai.Models.Comparison;

namespace Termorai.Comparison;

/// <summary>
/// Deterministic, explainable comparison of two versions: sections are aligned by their normalized heading, then
/// remaining sections by text similarity; each aligned pair is unchanged, modified, added or removed. No model is
/// involved, so the result can be reproduced exactly.
/// </summary>
public static class VersionComparer
{
    /// <summary>Two sections without a common heading are treated as the same section from this word similarity on.</summary>
    public const double MatchThreshold = 0.5;

    public static List<SectionChange> Compare(IReadOnlyList<ComparableSection> baseSections, IReadOnlyList<ComparableSection> targetSections)
    {
        var changes = new List<SectionChange>();
        var unmatchedTargets = targetSections.Select((section, index) => (section, index)).ToList();
        var unmatchedBases = new List<ComparableSection>();

        foreach (var baseSection in baseSections)
        {
            var key = NormalizeHeading(baseSection.Heading);
            var match = key is null ? default : unmatchedTargets.FirstOrDefault(t => NormalizeHeading(t.section.Heading) == key);
            if (match.section is null)
            {
                unmatchedBases.Add(baseSection);
                continue;
            }

            unmatchedTargets.Remove(match);
            changes.Add(Pair(baseSection, match.section));
        }

        foreach (var baseSection in unmatchedBases)
        {
            var best = unmatchedTargets
                .Select(t => (t.section, t.index, similarity: Similarity(baseSection.Text, t.section.Text)))
                .OrderByDescending(t => t.similarity)
                .FirstOrDefault();
            if (best.section is not null && best.similarity >= MatchThreshold)
            {
                unmatchedTargets.RemoveAll(t => t.index == best.index);
                changes.Add(Pair(baseSection, best.section));
                continue;
            }

            changes.Add(new SectionChange(Key("removed", baseSection.Heading, baseSection.Text), ChangeType.Removed,
                baseSection.Heading, baseSection.Text, null, baseSection.PageNumber, null, 0));
        }

        changes.AddRange(unmatchedTargets.Select(t => new SectionChange(Key("added", t.section.Heading, t.section.Text), ChangeType.Added,
            t.section.Heading, null, t.section.Text, null, t.section.PageNumber, 0)));

        return changes;
    }

    /// <summary>Jaccard similarity of the word sets (case-insensitive).</summary>
    public static double Similarity(string left, string right)
    {
        var a = Words(left);
        var b = Words(right);
        if (a.Count == 0 && b.Count == 0)
        {
            return 1;
        }

        var intersection = a.Intersect(b).Count();
        var union = a.Union(b).Count();
        return union == 0 ? 0 : (double)intersection / union;
    }

    private static SectionChange Pair(ComparableSection baseSection, ComparableSection target)
    {
        var identical = NormalizeText(baseSection.Text) == NormalizeText(target.Text);
        var similarity = identical ? 1 : Similarity(baseSection.Text, target.Text);
        return new SectionChange(
            Key("pair", baseSection.Heading ?? target.Heading, baseSection.Text),
            identical ? ChangeType.Unchanged : ChangeType.Modified,
            target.Heading ?? baseSection.Heading,
            baseSection.Text,
            target.Text,
            baseSection.PageNumber,
            target.PageNumber,
            Math.Round(similarity, 3));
    }

    private static string Key(string kind, string? heading, string text)
    {
        var source = $"{kind}|{NormalizeHeading(heading)}|{(heading is null ? NormalizeText(text) : string.Empty)}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)))[..32].ToLowerInvariant();
    }

    private static string? NormalizeHeading(string? heading)
    {
        var normalized = NormalizeText(heading ?? string.Empty);
        return normalized.Length == 0 ? null : normalized;
    }

    private static string NormalizeText(string text) =>
        string.Join(' ', text.ToLower(CultureInfo.GetCultureInfo("tr-TR")).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static HashSet<string> Words(string text) =>
        text.ToLower(CultureInfo.GetCultureInfo("tr-TR"))
            .Split(text.Where(c => !char.IsLetterOrDigit(c)).Distinct().ToArray(), StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet();
}
