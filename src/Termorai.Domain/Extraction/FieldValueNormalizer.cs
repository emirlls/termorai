using System;
using System.Globalization;
using System.Linq;
using Termorai.Constants;
using Termorai.Enums;

namespace Termorai.Extraction;

/// <summary>
/// Validates and normalizes a value for its field type. Used for model output (an invalid value is dropped, never
/// "repaired" into a guess) and for human corrections (an invalid value is rejected).
/// </summary>
public static class FieldValueNormalizer
{
    public static bool TryNormalize(FieldValueType type, string? value, out string? normalized)
    {
        normalized = null;
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > ExtractionConstants.ValueMaxLength)
        {
            return false;
        }

        normalized = type switch
        {
            FieldValueType.Date => DateOnly.TryParseExact(trimmed, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : null,
            FieldValueType.Number or FieldValueType.Money =>
                decimal.TryParse(trimmed, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) && number >= 0
                    ? number.ToString(CultureInfo.InvariantCulture)
                    : null,
            FieldValueType.Duration => int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out var days)
                                       && days is >= 0 and <= 36_500
                ? days.ToString(CultureInfo.InvariantCulture)
                : null,
            FieldValueType.Boolean => bool.TryParse(trimmed, out var flag) ? (flag ? "true" : "false") : null,
            FieldValueType.Currency => trimmed.Length == 3 && trimmed.All(char.IsAsciiLetter) ? trimmed.ToUpperInvariant() : null,
            _ => trimmed
        };

        return normalized is not null;
    }
}
