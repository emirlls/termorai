using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Termorai.Constants;
using Termorai.Enums;
using FieldKeys = Termorai.Extraction.ContractFieldCatalog.Keys;

namespace Termorai.Obligations;

/// <summary>An effective field value and whether a person confirmed or corrected it.</summary>
public sealed record ObligationFieldValue(string? Value, bool IsHumanVerified);

/// <summary>A deadline that follows from the contract fields, with the fields it came from.</summary>
public sealed record DerivedObligation(ObligationKind Kind, DateOnly DueDate, IReadOnlyList<string> SourceFieldKeys, bool IsHumanVerified, int ReminderDaysBefore);

/// <summary>
/// Turns the extracted contract fields into deadlines with fixed rules; no model is involved. A deadline is only
/// derived from values that are written in the contract: a missing or unreadable field gives no obligation.
/// </summary>
public static class ObligationDeriver
{
    public static IReadOnlyList<DerivedObligation> Derive(IReadOnlyDictionary<string, ObligationFieldValue> fields)
    {
        var result = new List<DerivedObligation>();
        var end = Date(fields, FieldKeys.EndDate);
        if (end is null)
        {
            return result;
        }

        result.Add(Create(fields, ObligationKind.ContractExpiry, end.Value, ObligationConstants.ExpiryReminderDays, FieldKeys.EndDate));

        var notice = Days(fields, FieldKeys.NoticePeriodDays);
        if (IsTrue(fields, FieldKeys.AutoRenewal) && notice is > 0)
        {
            result.Add(Create(fields, ObligationKind.RenewalNoticeDeadline, end.Value.AddDays(-notice.Value), ObligationConstants.RenewalNoticeReminderDays,
                FieldKeys.EndDate, FieldKeys.AutoRenewal, FieldKeys.NoticePeriodDays));
        }

        return result;
    }

    private static DerivedObligation Create(
        IReadOnlyDictionary<string, ObligationFieldValue> fields,
        ObligationKind kind,
        DateOnly dueDate,
        int reminderDays,
        params string[] keys
    )
    {
        return new DerivedObligation(kind, dueDate, keys, keys.All(key => fields[key].IsHumanVerified), reminderDays);
    }

    private static string? Value(IReadOnlyDictionary<string, ObligationFieldValue> fields, string key) => fields.GetValueOrDefault(key)?.Value;

    /// <summary>The contract date a relative obligation is counted from, when the field holds a date.</summary>
    public static DateOnly? AnchorValue(IReadOnlyDictionary<string, ObligationFieldValue> fields, ObligationAnchor anchor) => anchor switch
    {
        ObligationAnchor.StartDate => Date(fields, FieldKeys.StartDate),
        ObligationAnchor.EffectiveDate => Date(fields, FieldKeys.EffectiveDate),
        ObligationAnchor.EndDate => Date(fields, FieldKeys.EndDate),
        _ => null
    };

    private static DateOnly? Date(IReadOnlyDictionary<string, ObligationFieldValue> fields, string key) =>
        DateOnly.TryParseExact(Value(fields, key), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    private static int? Days(IReadOnlyDictionary<string, ObligationFieldValue> fields, string key) =>
        int.TryParse(Value(fields, key), NumberStyles.None, CultureInfo.InvariantCulture, out var days) ? days : null;

    private static bool IsTrue(IReadOnlyDictionary<string, ObligationFieldValue> fields, string key) =>
        string.Equals(Value(fields, key), "true", StringComparison.OrdinalIgnoreCase);
}
