using System;
using System.Collections.Generic;
using Termorai.Entities.Risks;
using Termorai.Enums;
using Termorai.Extraction;
using Termorai.Models.Risks;
using Shouldly;
using Xunit;

namespace Termorai.Risks;

public class RiskRuleEvaluatorTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private readonly RiskRuleEvaluator _evaluator = new();

    private static RiskRule Rule(RiskRuleType type, int? thresholdDays = null, IReadOnlyList<string>? keywords = null) =>
        new(Guid.NewGuid(), TenantId, type, type.ToString(), null, RiskSeverity.High, new RiskRuleParameters(thresholdDays, keywords));

    private static RiskEvaluationInput Input(Dictionary<string, string?> fields, params string[] passages)
    {
        var list = new List<RiskTextPassage>();
        for (var i = 0; i < passages.Length; i++)
        {
            list.Add(new RiskTextPassage(Guid.NewGuid(), i + 1, passages[i]));
        }

        return new RiskEvaluationInput(fields, list);
    }

    private static Dictionary<string, string?> Fields(params (string Key, string? Value)[] values)
    {
        var fields = new Dictionary<string, string?>();
        foreach (var (key, value) in values)
        {
            fields[key] = value;
        }

        return fields;
    }

    [Fact]
    public void Missing_end_date_is_reported_unless_the_contract_renews_automatically()
    {
        var rule = Rule(RiskRuleType.MissingEndDate);

        _evaluator.Evaluate(rule, Input(Fields())).ShouldNotBeNull();
        _evaluator.Evaluate(rule, Input(Fields((ContractFieldCatalog.Keys.EndDate, "2027-01-31")))).ShouldBeNull();
        _evaluator.Evaluate(rule, Input(Fields((ContractFieldCatalog.Keys.AutoRenewal, "true")))).ShouldBeNull();
    }

    [Fact]
    public void Automatic_renewal_with_a_notice_shorter_than_the_threshold_is_reported_with_its_values()
    {
        var rule = Rule(RiskRuleType.AutoRenewalShortNotice, thresholdDays: 30);
        var input = Input(Fields((ContractFieldCatalog.Keys.AutoRenewal, "true"), (ContractFieldCatalog.Keys.NoticePeriodDays, "15")));

        var match = _evaluator.Evaluate(rule, input);

        match.ShouldNotBeNull();
        match.MessageArguments["noticeDays"].ShouldBe("15");
        match.MessageArguments["minDays"].ShouldBe("30");
        _evaluator.Evaluate(rule, Input(Fields((ContractFieldCatalog.Keys.AutoRenewal, "true"), (ContractFieldCatalog.Keys.NoticePeriodDays, "45")))).ShouldBeNull();
        _evaluator.Evaluate(rule, Input(Fields((ContractFieldCatalog.Keys.AutoRenewal, "false"), (ContractFieldCatalog.Keys.NoticePeriodDays, "5")))).ShouldBeNull();
    }

    [Theory]
    [InlineData("Yüklenici, işbu sözleşmeden doğan zararlardan SINIRSIZ OLARAK SORUMLUDUR.")]
    [InlineData("The Supplier accepts unlimited liability for all damages.")]
    public void Unlimited_liability_wording_is_found_in_turkish_and_english_text_with_its_page(string text)
    {
        var match = _evaluator.Evaluate(Rule(RiskRuleType.UnlimitedLiability), Input(Fields(), "Genel hükümler.", text));

        match.ShouldNotBeNull();
        match.Evidence.ShouldContain(e => e.PageNumber == 2 && e.Excerpt != null);
    }

    [Fact]
    public void Extra_keywords_of_a_rule_extend_its_phrase_list()
    {
        var rule = Rule(RiskRuleType.BroadTerminationPenalty, keywords: ["cayma bedeli"]);

        _evaluator.Evaluate(rule, Input(Fields(), "Erken ayrılışta cayma bedeli ödenir.")).ShouldNotBeNull();
        _evaluator.Evaluate(Rule(RiskRuleType.BroadTerminationPenalty), Input(Fields(), "Erken ayrılışta cayma bedeli ödenir.")).ShouldBeNull();
    }

    [Fact]
    public void Missing_data_protection_is_reported_only_when_neither_field_nor_text_mentions_it()
    {
        var rule = Rule(RiskRuleType.MissingDataProtection);

        _evaluator.Evaluate(rule, Input(Fields(), "Taraflar gizlilik yükümlülüğüne uyar.")).ShouldNotBeNull();
        _evaluator.Evaluate(rule, Input(Fields(), "Kişisel veriler 6698 sayılı KVKK kapsamında işlenir.")).ShouldBeNull();
    }

    [Fact]
    public void A_payment_term_longer_than_the_threshold_is_reported()
    {
        var rule = Rule(RiskRuleType.LongPaymentTerm, thresholdDays: 60);

        _evaluator.Evaluate(rule, Input(Fields((ContractFieldCatalog.Keys.PaymentDays, "90")))).ShouldNotBeNull();
        _evaluator.Evaluate(rule, Input(Fields((ContractFieldCatalog.Keys.PaymentDays, "30")))).ShouldBeNull();
    }

    [Fact]
    public void A_start_date_after_the_end_date_is_reported()
    {
        var rule = Rule(RiskRuleType.ConflictingDates);

        _evaluator.Evaluate(rule, Input(Fields((ContractFieldCatalog.Keys.StartDate, "2026-05-01"), (ContractFieldCatalog.Keys.EndDate, "2026-01-01"))))
            .ShouldNotBeNull();
        _evaluator.Evaluate(rule, Input(Fields((ContractFieldCatalog.Keys.StartDate, "2026-01-01"), (ContractFieldCatalog.Keys.EndDate, "2026-12-31"))))
            .ShouldBeNull();
    }

    [Fact]
    public void A_disabled_rule_never_matches()
    {
        var rule = Rule(RiskRuleType.MissingEndDate);
        rule.Update(rule.Name, null, rule.Severity, isEnabled: false, rule.Parameters);

        _evaluator.Evaluate(rule, Input(Fields())).ShouldBeNull();
    }

    [Fact]
    public void Changing_a_rule_raises_its_version()
    {
        var rule = Rule(RiskRuleType.LongPaymentTerm, thresholdDays: 60);
        var version = rule.Version;

        rule.Update(rule.Name, null, RiskSeverity.Low, true, new RiskRuleParameters(45));

        rule.Version.ShouldBe(version + 1);
        rule.Parameters.ThresholdDays.ShouldBe(45);
    }
}
