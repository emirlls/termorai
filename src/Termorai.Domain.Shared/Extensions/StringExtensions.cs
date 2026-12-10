namespace Termorai.Extensions;

public static class StringExtensions
{
    /// <summary>Trims the value and turns empty / whitespace-only strings into <c>null</c>.</summary>
    public static string? TrimToNull(this string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>
    /// A case-insensitive key that also matches the Turkish dotted and dotless i (İ/i/I/ı), so "İngilizce" and
    /// "ingilizce" are the same entry whatever culture typed them. Meant for duplicate detection, not for display.
    /// </summary>
    public static string ToComparisonKey(this string? value)
    {
        var trimmed = value.TrimToNull();
        if (trimmed is null)
        {
            return string.Empty;
        }

        return trimmed
            .Replace('İ', 'i')
            .Replace('I', 'i')
            .Replace('ı', 'i')
            .ToLowerInvariant();
    }
}
