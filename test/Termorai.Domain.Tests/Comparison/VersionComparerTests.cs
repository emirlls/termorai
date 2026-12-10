using System.Linq;
using Termorai.Enums;
using Termorai.Models.Comparison;
using Shouldly;
using Xunit;

namespace Termorai.Comparison;

public class VersionComparerTests
{
    [Fact]
    public void Sections_are_aligned_by_heading_and_classified()
    {
        ComparableSection[] baseSections =
        [
            new("1. Taraflar", "ABC A.Ş. ile XYZ Ltd. arasında yapılmıştır.", 1),
            new("2. Süre", "Sözleşme 12 ay süreyle geçerlidir.", 1),
            new("3. Gizlilik", "Taraflar bilgileri gizli tutar.", 2)
        ];
        ComparableSection[] targetSections =
        [
            new("1. Taraflar", "ABC A.Ş. ile XYZ Ltd. arasında yapılmıştır.", 1),
            new("2. Süre", "Sözleşme 24 ay süreyle geçerlidir ve kendiliğinden yenilenir.", 1),
            new("4. Kişisel Veriler", "Kişisel veriler KVKK kapsamında işlenir.", 3)
        ];

        var changes = VersionComparer.Compare(baseSections, targetSections);

        changes.Single(c => c.Heading == "1. Taraflar").ChangeType.ShouldBe(ChangeType.Unchanged);
        changes.Single(c => c.Heading == "2. Süre").ChangeType.ShouldBe(ChangeType.Modified);
        changes.Single(c => c.ChangeType == ChangeType.Removed).BaseText!.ShouldContain("gizli");
        changes.Single(c => c.ChangeType == ChangeType.Added).TargetPage.ShouldBe(3);
    }

    [Fact]
    public void Change_keys_are_stable_across_runs()
    {
        ComparableSection[] baseSections = [new("Ödeme", "30 gün içinde ödenir.", 1)];
        ComparableSection[] targetSections = [new("Ödeme", "90 gün içinde ödenir.", 1)];

        var first = VersionComparer.Compare(baseSections, targetSections).Single();
        var second = VersionComparer.Compare(baseSections, targetSections).Single();

        first.ChangeKey.ShouldBe(second.ChangeKey);
        first.ChangeType.ShouldBe(ChangeType.Modified);
    }

    [Fact]
    public void Identical_text_has_similarity_one()
    {
        VersionComparer.Similarity("aynı metin burada", "aynı metin burada").ShouldBe(1);
        VersionComparer.Similarity("tamamen farklı", "bambaşka içerik").ShouldBeLessThan(VersionComparer.MatchThreshold);
    }
}
