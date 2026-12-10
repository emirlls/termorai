using System;
using FluentValidation;

namespace Termorai.Validations.Common;

public static class ValidationRuleExtensions
{
    /// <summary>Accepts an empty value or an absolute http/https address.</summary>
    public static IRuleBuilderOptions<T, string?> HttpUrl<T>(this IRuleBuilder<T, string?> ruleBuilder)
    {
        return ruleBuilder
            .Must(value => string.IsNullOrWhiteSpace(value) || IsHttpUrl(value))
            .WithMessage("'{PropertyName}' must be an absolute http or https address.");
    }

    private static bool IsHttpUrl(string value)
    {
        return Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
