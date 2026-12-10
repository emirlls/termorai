using System.Linq;
using System.Threading.Tasks;
using Termorai.AiServices;
using Termorai.AiServices.Models;
using Termorai.Constants;
using Termorai.Dtos.Risks;
using Termorai.Enums;
using Termorai.Extraction;
using Termorai.Security;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Termorai.Documents;

public class DocumentProcessingTests : TermoraiApplicationTestBase
{
    [Fact]
    public async Task An_uploaded_contract_is_extracted_indexed_analyzed_and_ready()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);

        var collection = await CreateCollectionAsync();
        var uploaded = await UploadAsync(collection.Id);
        uploaded.Document.Status.ShouldBe(DocumentStatus.Queued);

        await ProcessAllAsync();

        var document = await DocumentAppService.GetAsync(uploaded.Document.Id);
        document.Document.Status.ShouldBe(DocumentStatus.Ready);
        document.CurrentProcessing!.ParserVersion.ShouldBe(FakeDocumentTextExtractor.ParserVersion);
        document.CurrentProcessing.EmbeddingModel.ShouldBe(FakeEmbeddingProvider.ModelName);
        document.CurrentProcessing.ExtractionSchemaVersion.ShouldBe(ContractFieldCatalog.SchemaVersion);
        document.CurrentProcessing.Attempts.Count.ShouldBe(4);

        var extraction = await ExtractionAppService.GetAsync(document.Document.Id, null);
        var endDate = extraction.Fields.Single(f => f.FieldKey == ContractFieldCatalog.Keys.EndDate);
        endDate.AiValue.ShouldBe("2026-12-31");
        endDate.PageNumber.ShouldBe(1);
        endDate.ReviewStatus.ShouldBe(FieldReviewStatus.Unreviewed);

        var findings = await RiskFindingAppService.GetByDocumentAsync(document.Document.Id, null);
        findings.Select(f => f.RuleType).ShouldBe(
            [RiskRuleType.AutoRenewalShortNotice, RiskRuleType.UnlimitedLiability, RiskRuleType.MissingDataProtection, RiskRuleType.LongPaymentTerm],
            ignoreOrder: true);
        findings.Single(f => f.RuleType == RiskRuleType.UnlimitedLiability).Evidence.ShouldContain(e => e.PageNumber == 2);

        var pages = await DocumentAppService.GetPagesAsync(document.Document.Id, document.Document.CurrentVersionId!.Value);
        pages.Pages.Count.ShouldBe(2);
    }

    [Fact]
    public async Task A_transient_ai_failure_is_retried_and_succeeds()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var collection = await CreateCollectionAsync();
        EmbeddingProvider.Enqueue(EmbeddingResult.Failed(LocalAiResponseClassifier.Unavailable));

        var uploaded = await UploadAsync(collection.Id);
        await ProcessAllAsync(waitOutBackoff: true);

        var document = await DocumentAppService.GetAsync(uploaded.Document.Id);
        document.Document.Status.ShouldBe(DocumentStatus.Ready);
        document.CurrentProcessing!.Attempts.Count(a => a.Succeeded == false).ShouldBe(1);
    }

    [Fact]
    public async Task A_document_without_text_fails_without_retrying()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var collection = await CreateCollectionAsync();
        TextExtractor.Enqueue(DocumentTextExtractionResult.Success("fake-parser-v1", null, [new ExtractedPage(1, "")], [], []));

        var uploaded = await UploadAsync(collection.Id);
        await ProcessAllAsync(waitOutBackoff: true);

        var document = await DocumentAppService.GetAsync(uploaded.Document.Id);
        document.Document.Status.ShouldBe(DocumentStatus.Failed);
        document.CurrentProcessing!.FailureCode.ShouldBe(ExceptionCodes.Processing.NoExtractableText);
        TextExtractor.CallCount.ShouldBe(1);
    }

    [Fact]
    public async Task A_failed_field_extraction_leaves_a_searchable_partially_ready_document_that_can_be_retried()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.TenantAdmin);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var collection = await CreateCollectionAsync();
        ExtractionProvider.Enqueue(ContractExtractionOutcome.Failed(LocalAiResponseClassifier.InvalidResponse));

        var uploaded = await UploadAsync(collection.Id);
        await ProcessAllAsync();

        var document = await DocumentAppService.GetAsync(uploaded.Document.Id);
        document.Document.Status.ShouldBe(DocumentStatus.PartiallyReady);
        document.CurrentProcessing!.Warnings.ShouldContain(ProcessingConstants.Warnings.FieldExtractionFailed);

        await DocumentAppService.RetryProcessingAsync(uploaded.Document.Id);
        await ProcessAllAsync();

        (await DocumentAppService.GetAsync(uploaded.Document.Id)).Document.Status.ShouldBe(DocumentStatus.Ready);
        TextExtractor.CallCount.ShouldBe(1);
    }

    [Fact]
    public async Task The_same_file_cannot_be_uploaded_again_as_a_new_version()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var collection = await CreateCollectionAsync();
        var uploaded = await UploadAsync(collection.Id);

        var exception = await Should.ThrowAsync<BusinessException>(DocumentAppService.UploadVersionAsync(uploaded.Document.Id,
            new Dtos.Documents.DocumentVersionUploadDto { File = File("hizmet-v2.pdf", ContractDocumentConstants.PdfContentType, TestDocuments.Pdf) }));

        exception.Code.ShouldBe(ExceptionCodes.Document.DuplicateVersion);
    }

    [Fact]
    public async Task Correcting_a_field_evaluates_the_rules_again()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var collection = await CreateCollectionAsync();
        var uploaded = await UploadAsync(collection.Id);
        await ProcessAllAsync();

        var notice = (await ExtractionAppService.GetAsync(uploaded.Document.Id, null)).Fields
            .Single(f => f.FieldKey == ContractFieldCatalog.Keys.NoticePeriodDays);
        var reviewed = await ExtractionAppService.ReviewFieldAsync(notice.Id, new Dtos.Extraction.FieldReviewDto(FieldReviewAction.Correct, "60", "Ek protokol"));

        reviewed.EffectiveValue.ShouldBe("60");
        reviewed.ReviewStatus.ShouldBe(FieldReviewStatus.Corrected);
        (await RiskFindingAppService.GetByDocumentAsync(uploaded.Document.Id, null))
            .ShouldNotContain(f => f.RuleType == RiskRuleType.AutoRenewalShortNotice);
    }

    [Fact]
    public async Task A_decided_finding_is_kept_when_the_rules_run_again()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var collection = await CreateCollectionAsync();
        var uploaded = await UploadAsync(collection.Id);
        await ProcessAllAsync();

        var finding = (await RiskFindingAppService.GetByDocumentAsync(uploaded.Document.Id, null)).Single(f => f.RuleType == RiskRuleType.LongPaymentTerm);
        await RiskFindingAppService.UpdateStatusAsync(finding.Id, new RiskFindingStatusUpdateDto(RiskFindingStatus.Accepted, "Ticari karar"));

        var field = (await ExtractionAppService.GetAsync(uploaded.Document.Id, null)).Fields.Single(f => f.FieldKey == ContractFieldCatalog.Keys.EndDate);
        await ExtractionAppService.ReviewFieldAsync(field.Id, new Dtos.Extraction.FieldReviewDto(FieldReviewAction.Confirm, null, null));

        var findings = await RiskFindingAppService.GetByDocumentAsync(uploaded.Document.Id, null);
        findings.Single(f => f.RuleType == RiskRuleType.LongPaymentTerm).Status.ShouldBe(RiskFindingStatus.Accepted);
    }
}
