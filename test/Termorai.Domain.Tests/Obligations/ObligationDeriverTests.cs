using System;
using System.Collections.Generic;
using System.Linq;
using Termorai.Enums;
using Shouldly;
using Xunit;
using FieldKeys = Termorai.Extraction.ContractFieldCatalog.Keys;

namespace Termorai.Obligations;

public class ObligationDeriverTests
{
    private static Dictionary<string, ObligationFieldValue> Fields(params (string Key, string? Value, bool Verified)[] values) =>
        values.ToDictionary(v => v.Key, v => new ObligationFieldValue(v.Value, v.Verified));

    [Fact]
    public void An_auto_renewing_contract_gets_its_expiry_and_the_last_day_to_give_notice()
    {
        var derived = ObligationDeriver.Derive(Fields(
            (FieldKeys.EndDate, "2027-06-30", true),
            (FieldKeys.AutoRenewal, "true", true),
            (FieldKeys.NoticePeriodDays, "60", false)));

        derived.Single(d => d.Kind == ObligationKind.ContractExpiry).DueDate.ShouldBe(new DateOnly(2027, 6, 30));
        var notice = derived.Single(d => d.Kind == ObligationKind.RenewalNoticeDeadline);
        notice.DueDate.ShouldBe(new DateOnly(2027, 5, 1));
        notice.SourceFieldKeys.ShouldBe([FieldKeys.EndDate, FieldKeys.AutoRenewal, FieldKeys.NoticePeriodDays]);
        notice.IsHumanVerified.ShouldBeFalse();
    }

    [Fact]
    public void A_contract_that_does_not_renew_automatically_only_gets_its_expiry()
    {
        var derived = ObligationDeriver.Derive(Fields(
            (FieldKeys.EndDate, "2027-06-30", true),
            (FieldKeys.AutoRenewal, "false", true),
            (FieldKeys.NoticePeriodDays, "30", true)));

        derived.Select(d => d.Kind).ShouldBe([ObligationKind.ContractExpiry]);
        derived.Single().IsHumanVerified.ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("30.06.2027")]
    [InlineData("belirsiz")]
    public void Nothing_is_derived_without_a_readable_end_date(string? endDate)
    {
        ObligationDeriver.Derive(Fields(
            (FieldKeys.EndDate, endDate, false),
            (FieldKeys.AutoRenewal, "true", false),
            (FieldKeys.NoticePeriodDays, "30", false))).ShouldBeEmpty();
    }

    [Fact]
    public void A_renewal_without_a_notice_period_gives_no_notice_deadline()
    {
        var derived = ObligationDeriver.Derive(Fields((FieldKeys.EndDate, "2027-06-30", false), (FieldKeys.AutoRenewal, "true", false)));

        derived.Select(d => d.Kind).ShouldBe([ObligationKind.ContractExpiry]);
    }
}
