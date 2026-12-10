using System.Linq;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Localization;
using Microsoft.Extensions.Localization;
using Shouldly;
using Volo.Abp.Localization;
using Volo.Abp.Reflection;
using Xunit;

namespace Termorai.Localization;

/// <summary>Every message a user can see exists in Turkish and English.</summary>
public class LocalizationTests : TermoraiApplicationTestBase
{
    [Theory]
    [InlineData("en")]
    [InlineData("tr")]
    public void Every_error_code_rule_message_and_warning_is_localized(string culture)
    {
        var localizer = GetRequiredService<IStringLocalizer<TermoraiResource>>();
        var keys = ReflectionHelper.GetPublicConstantsRecursively(typeof(ExceptionCodes))
            .Concat(System.Enum.GetValues<RiskRuleType>().Select(type => $"Risk:{type}"))
            .Concat(ReflectionHelper.GetPublicConstantsRecursively(typeof(ProcessingConstants.Warnings)).Select(w => $"Warning:{w}"));

        using (CultureHelper.Use(culture))
        {
            foreach (var key in keys)
            {
                localizer[key].ResourceNotFound.ShouldBeFalse($"'{key}' has no '{culture}' text.");
            }
        }
    }
}
