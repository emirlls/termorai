using System.Linq;
using System.Threading.Tasks;
using Termorai.AiServices;
using Termorai.Constants;
using Termorai.Dtos.Comparisons;
using Termorai.Dtos.Documents;
using Termorai.Enums;
using Termorai.Extraction;
using Termorai.Security;
using Shouldly;
using Xunit;

namespace Termorai.Comparisons;

public class VersionComparisonTests : TermoraiApplicationTestBase
{
    [Fact]
    public async Task Two_versions_are_compared_by_section_field_and_finding()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var collection = await CreateCollectionAsync();
        var first = await UploadAsync(collection.Id);
        await ProcessAllAsync();

        TextExtractor.Register("hizmet-v2.pdf", SyntheticContracts.ServiceAgreementV2);
        ExtractionProvider.Values[ContractFieldCatalog.Keys.EndDate] = ("2027-12-31", 1);
        ExtractionProvider.Values[ContractFieldCatalog.Keys.NoticePeriodDays] = ("60", 1);
        ExtractionProvider.Values[ContractFieldCatalog.Keys.PaymentDays] = ("30", 2);
        var second = await DocumentAppService.UploadVersionAsync(first.Document.Id, new DocumentVersionUploadDto
        {
            File = File("hizmet-v2.pdf", ContractDocumentConstants.PdfContentType, [.. TestDocuments.Pdf, (byte)'\n'])
        });
        await ProcessAllAsync();

        var baseVersion = first.Versions.Single().Id;
        var targetVersion = second.Document.CurrentVersionId!.Value;
        var comparison = await ComparisonAppService.CompareAsync(first.Document.Id,
            new VersionComparisonInput { BaseVersionId = baseVersion, TargetVersionId = targetVersion });

        comparison.Changes.ShouldContain(c => c.Heading == "2. Süre" && c.ChangeType == ChangeType.Modified);
        comparison.Changes.ShouldContain(c => c.ChangeType == ChangeType.Added && c.TargetText!.Contains("KVKK"));
        comparison.Changes.ShouldContain(c => c.ChangeType == ChangeType.Removed && c.BaseText!.Contains("sınırsız"));
        comparison.Changes.ShouldNotContain(c => c.ChangeType == ChangeType.Unchanged);
        comparison.FieldChanges.ShouldContain(f => f.FieldKey == ContractFieldCatalog.Keys.EndDate && f.TargetValue == "2027-12-31");
        comparison.FindingChanges.ShouldContain(f => f.RuleType == RiskRuleType.UnlimitedLiability && f.ChangeType == ChangeType.Removed);

        var change = comparison.Changes.First(c => c.ChangeType == ChangeType.Modified);
        await ComparisonAppService.MarkReviewedAsync(first.Document.Id,
            new ChangeReviewCreateDto(baseVersion, targetVersion, change.ChangeKey, change.ChangeType, null));
        (await ComparisonAppService.CompareAsync(first.Document.Id, new VersionComparisonInput { BaseVersionId = baseVersion, TargetVersionId = targetVersion }))
            .Changes.Single(c => c.ChangeKey == change.ChangeKey).IsReviewed.ShouldBeTrue();
    }
}
