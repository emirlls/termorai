using System;
using Termorai.Entities.Extraction;
using Termorai.Enums;
using Termorai.Extraction;
using Shouldly;
using Xunit;

namespace Termorai.Extraction;

public class ExtractedFieldTests
{
    private static readonly DateTime Now = new(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc);

    private static ExtractedField NewField() =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ContractFieldCatalog.Keys.EndDate, FieldValueType.Date);

    private static void Apply(ExtractedField field, string? value) =>
        field.ApplyAiResult(value, "evidence", 2, null, ExtractionQuality.High, "model", "prompt-v1", "schema-v1", Now);

    [Fact]
    public void A_human_correction_survives_a_new_model_result_and_the_change_is_flagged()
    {
        var field = NewField();
        Apply(field, "2026-12-31");
        field.Correct(Guid.NewGuid(), "2027-06-30", "Ek protokol", Now);

        Apply(field, "2026-11-30");

        field.ReviewStatus.ShouldBe(FieldReviewStatus.Corrected);
        field.EffectiveValue.ShouldBe("2027-06-30");
        field.AiChangedSinceReview.ShouldBeTrue();
    }

    [Fact]
    public void A_rejected_value_has_no_effective_value()
    {
        var field = NewField();
        Apply(field, "2026-12-31");

        field.Reject(Guid.NewGuid(), null, Now);

        field.EffectiveValue.ShouldBeNull();
    }

    [Fact]
    public void A_value_the_model_did_not_find_is_marked_not_found()
    {
        var field = NewField();

        Apply(field, null);

        field.ReviewStatus.ShouldBe(FieldReviewStatus.NotFound);
    }

    [Theory]
    [InlineData(FieldValueType.Date, "2026-02-30", false, null)]
    [InlineData(FieldValueType.Date, "2026-02-28", true, "2026-02-28")]
    [InlineData(FieldValueType.Boolean, "TRUE", true, "true")]
    [InlineData(FieldValueType.Duration, "-5", false, null)]
    public void Human_values_are_validated_against_the_field_type(FieldValueType type, string value, bool valid, string? expected)
    {
        FieldValueNormalizer.TryNormalize(type, value, out var normalized).ShouldBe(valid);
        if (valid)
        {
            normalized.ShouldBe(expected);
        }
    }
}
