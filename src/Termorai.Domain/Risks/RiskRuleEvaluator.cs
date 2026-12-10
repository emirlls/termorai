using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Termorai.Entities.Risks;
using Termorai.Enums;
using Termorai.Models.Risks;
using Volo.Abp.DependencyInjection;
using FieldKeys = Termorai.Extraction.ContractFieldCatalog.Keys;

namespace Termorai.Risks;

/// <summary>
/// Evaluates one rule against the extracted fields and the text of a version. Deterministic: the same input and rule
/// version always give the same result, and every match carries the field or excerpt it is based on. A rule that
/// lacks the data to decide does not report anything.
/// </summary>
public class RiskRuleEvaluator : ISingletonDependency
{
    public const int DefaultMinNoticeDays = 30;
    public const int DefaultMaxPaymentDays = 60;

    private static readonly string[] UnlimitedLiabilityPhrases =
        ["sınırsız sorumlu", "sınırsız olarak sorumlu", "sorumluluğu sınırsız", "unlimited liability", "without limitation of liability", "liability shall be unlimited"];

    private static readonly string[] UnilateralPricePhrases =
        ["tek taraflı olarak fiyat", "fiyatları tek taraflı", "tek taraflı olarak değiştir", "unilaterally change the price", "unilaterally adjust", "may change prices at its sole discretion", "unilaterally increase"];

    private static readonly string[] DataProtectionPhrases =
        ["kvkk", "kişisel veri", "6698", "gdpr", "personal data", "data protection"];

    private static readonly string[] TerminationPenaltyPhrases =
        ["fesih halinde cezai şart", "feshi halinde cezai şart", "erken fesih bedeli", "fesih tazminatı", "termination fee", "early termination penalty", "liquidated damages upon termination"];

    public RiskRuleMatch? Evaluate(RiskRule rule, RiskEvaluationInput input)
    {
        if (!rule.IsEnabled)
        {
            return null;
        }

        var parameters = rule.Parameters;
        return rule.RuleType switch
        {
            RiskRuleType.MissingEndDate => MissingEndDate(input),
            RiskRuleType.AutoRenewalShortNotice => AutoRenewalShortNotice(input, parameters.ThresholdDays ?? DefaultMinNoticeDays),
            RiskRuleType.UnlimitedLiability => PhraseMatch(input, FieldKeys.LiabilityCap, UnlimitedLiabilityPhrases, parameters, checkField: true),
            RiskRuleType.UnilateralPriceChange => PhraseMatch(input, FieldKeys.PriceAdjustment, UnilateralPricePhrases, parameters, checkField: true),
            RiskRuleType.MissingDataProtection => MissingDataProtection(input, parameters),
            RiskRuleType.LongPaymentTerm => LongPaymentTerm(input, parameters.ThresholdDays ?? DefaultMaxPaymentDays),
            RiskRuleType.BroadTerminationPenalty => PhraseMatch(input, FieldKeys.Penalties, TerminationPenaltyPhrases, parameters, checkField: false),
            RiskRuleType.ConflictingDates => ConflictingDates(input),
            _ => null
        };
    }

    private static RiskRuleMatch? MissingEndDate(RiskEvaluationInput input)
    {
        if (Value(input, FieldKeys.EndDate) is not null || IsTrue(Value(input, FieldKeys.AutoRenewal)))
        {
            return null;
        }

        return new RiskRuleMatch(FieldKeys.EndDate, new Dictionary<string, string>(), [new RiskEvidence(FieldKeys.EndDate, null, null, null, null)]);
    }

    private static RiskRuleMatch? AutoRenewalShortNotice(RiskEvaluationInput input, int minDays)
    {
        if (!IsTrue(Value(input, FieldKeys.AutoRenewal)))
        {
            return null;
        }

        var notice = Value(input, FieldKeys.NoticePeriodDays);
        var noticeDays = ParseInt(notice);
        if (noticeDays is not null && noticeDays >= minDays)
        {
            return null;
        }

        return new RiskRuleMatch(
            FieldKeys.NoticePeriodDays,
            new Dictionary<string, string> { ["noticeDays"] = notice ?? "-", ["minDays"] = Format(minDays) },
            [
                new RiskEvidence(FieldKeys.AutoRenewal, "true", null, null, null),
                new RiskEvidence(FieldKeys.NoticePeriodDays, notice, null, null, null)
            ]);
    }

    private static RiskRuleMatch? LongPaymentTerm(RiskEvaluationInput input, int maxDays)
    {
        var value = Value(input, FieldKeys.PaymentDays);
        var days = ParseInt(value);
        if (days is null || days <= maxDays)
        {
            return null;
        }

        return new RiskRuleMatch(
            FieldKeys.PaymentDays,
            new Dictionary<string, string> { ["paymentDays"] = value!, ["maxDays"] = Format(maxDays) },
            [new RiskEvidence(FieldKeys.PaymentDays, value, null, null, null)]);
    }

    private static RiskRuleMatch? ConflictingDates(RiskEvaluationInput input)
    {
        var end = ParseDate(Value(input, FieldKeys.EndDate));
        if (end is null)
        {
            return null;
        }

        foreach (var key in new[] { FieldKeys.StartDate, FieldKeys.EffectiveDate })
        {
            var start = ParseDate(Value(input, key));
            if (start is not null && start > end)
            {
                return new RiskRuleMatch(
                    FieldKeys.EndDate,
                    new Dictionary<string, string> { ["startDate"] = Value(input, key)!, ["endDate"] = Value(input, FieldKeys.EndDate)! },
                    [
                        new RiskEvidence(key, Value(input, key), null, null, null),
                        new RiskEvidence(FieldKeys.EndDate, Value(input, FieldKeys.EndDate), null, null, null)
                    ]);
            }
        }

        return null;
    }

    private static RiskRuleMatch? MissingDataProtection(RiskEvaluationInput input, RiskRuleParameters parameters)
    {
        if (Value(input, FieldKeys.DataProtection) is not null || input.Passages.Count == 0)
        {
            return null;
        }

        var phrases = Phrases(DataProtectionPhrases, parameters);
        return input.Passages.Any(passage => FindPhrase(passage.Text, phrases) >= 0)
            ? null
            : new RiskRuleMatch(FieldKeys.DataProtection, new Dictionary<string, string>(), [new RiskEvidence(FieldKeys.DataProtection, null, null, null, null)]);
    }

    private static RiskRuleMatch? PhraseMatch(
        RiskEvaluationInput input,
        string fieldKey,
        IReadOnlyList<string> builtInPhrases,
        RiskRuleParameters parameters,
        bool checkField
    )
    {
        var phrases = Phrases(builtInPhrases, parameters);
        var evidence = new List<RiskEvidence>();

        var fieldValue = Value(input, fieldKey);
        if (checkField && fieldValue is not null && (FindPhrase(fieldValue, phrases) >= 0 || IsUnlimitedValue(fieldKey, fieldValue)))
        {
            evidence.Add(new RiskEvidence(fieldKey, fieldValue, null, null, null));
        }

        foreach (var passage in input.Passages)
        {
            var index = FindPhrase(passage.Text, phrases);
            if (index >= 0)
            {
                evidence.Add(new RiskEvidence(null, null, Excerpt(passage.Text, index), passage.PageNumber, passage.ChunkId));
            }
        }

        return evidence.Count == 0 ? null : new RiskRuleMatch(fieldKey, new Dictionary<string, string>(), evidence);
    }

    private static bool IsUnlimitedValue(string fieldKey, string value) =>
        fieldKey == FieldKeys.LiabilityCap
        && (value.Contains("unlimited", StringComparison.OrdinalIgnoreCase) || value.Contains("sınırsız", StringComparison.OrdinalIgnoreCase));

    private static IReadOnlyList<string> Phrases(IReadOnlyList<string> builtIn, RiskRuleParameters parameters) =>
        builtIn.Concat(parameters.ExtraKeywords?.Where(k => !string.IsNullOrWhiteSpace(k)).Select(k => k.Trim()) ?? []).ToList();

    private static int FindPhrase(string text, IReadOnlyList<string> phrases)
    {
        var culture = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
        foreach (var phrase in phrases)
        {
            var index = culture.IndexOf(text, phrase, CompareOptions.IgnoreCase);
            if (index >= 0)
            {
                return index;
            }
        }

        return -1;
    }

    private static string Excerpt(string text, int index)
    {
        const int Context = 160;
        var start = Math.Max(0, index - Context);
        var end = Math.Min(text.Length, index + Context);
        return text[start..end].Trim();
    }

    private static string? Value(RiskEvaluationInput input, string key) => input.FieldValues.GetValueOrDefault(key);

    private static bool IsTrue(string? value) => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    private static int? ParseInt(string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;

    private static DateOnly? ParseDate(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    private static string Format(int value) => value.ToString(CultureInfo.InvariantCulture);
}
