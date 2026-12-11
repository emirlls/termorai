using System;
using System.Linq;
using System.Threading.Tasks;
using Termorai.AiServices;
using Termorai.Constants;
using Termorai.Dtos.Documents;
using Termorai.Dtos.Obligations;
using Termorai.Enums;
using Termorai.Extraction;
using Termorai.Models.Extraction;
using Termorai.Permissions;
using Termorai.Permissions.Obligations;
using Termorai.Repositories.Processing;
using Termorai.Security;
using Termorai.Services.Obligations;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Termorai.Obligations;

/// <summary>AI-suggested obligations: nothing is tracked until a person approves it.</summary>
public class ObligationProposalTests : TermoraiApplicationTestBase
{
    private IObligationProposalAppService ProposalAppService => GetRequiredService<IObligationProposalAppService>();
    private IObligationAppService ObligationAppService => GetRequiredService<IObligationAppService>();

    private static readonly DateOnly EndDate = new(2099, 6, 30);

    private const string ReportSentence =
        "Sağlayıcı, her takvim ayını takip eden ayın ilk beş iş günü içerisinde performans raporunu Müşteriye gönderecektir.";

    private const string NoticeSentence = "Sözleşme bitiş tarihinden en az 60 gün önce fesih bildirimi yapılmazsa sözleşme bir yıl uzar.";

    private const string DeliverySentence = "Yüklenici, teslimattan itibaren 10 iş günü içinde kabul tutanağını imzalatır.";

    private static ObligationSuggestionValue Report() => new(
        ObligationCategory.Reporting, "Aylık performans raporunu gönder", "Sağlayıcı", ReportSentence, "7. Raporlama", "7.2", 3, 1,
        ExtractionQuality.High, ObligationRecurrence.Monthly, null, null, null, null, null, "ayın ilk beş iş günü", ProposalAmbiguity.None);

    private static ObligationSuggestionValue Notice() => new(
        ObligationCategory.Termination, "Fesih bildirimini yap", null, NoticeSentence, "2. Süre", "2.3", 1, 1, ExtractionQuality.High,
        ObligationRecurrence.None, ObligationAnchor.EndDate, -60, ObligationOffsetUnit.Days, null, null, "bitiş tarihinden en az 60 gün önce",
        ProposalAmbiguity.PartyUnclear);

    private static ObligationSuggestionValue Delivery(string sentence = DeliverySentence) => new(
        ObligationCategory.Delivery, "Kabul tutanağını imzalat", "Yüklenici", sentence, "9. Teslimat", "9.1", 4, 1, ExtractionQuality.Medium,
        ObligationRecurrence.None, null, 10, ObligationOffsetUnit.BusinessDays, null, "teslimattan", "teslimattan itibaren 10 iş günü",
        ProposalAmbiguity.UnresolvedReference);

    private async Task<Guid> ContractAsync(params ObligationSuggestionValue[] suggestions)
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.Reviewer);
        ExtractionProvider.Values[ContractFieldCatalog.Keys.EndDate] = (EndDate.ToString("yyyy-MM-dd"), 1);
        ExtractionProvider.Obligations.Clear();
        ExtractionProvider.Obligations.AddRange(suggestions);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var collection = await CreateCollectionAsync();
        await CollectionAppService.SetMembersAsync(collection.Id, new Dtos.Collections.CollectionMembersUpdateDto([TestUsers.Mehmet.Id]));
        var uploaded = await UploadAsync(collection.Id);
        await ProcessAllAsync();
        return uploaded.Document.Id;
    }

    private static ObligationProposalApproveDto Approval(
        ObligationProposalDto proposal,
        ObligationAnchor anchor = ObligationAnchor.FixedDate,
        DateOnly? dueDate = null,
        DateOnly? eventDate = null
    ) => new(proposal.Title, null, proposal.Category, proposal.Priority, ResponsibleParty.Counterparty, anchor, dueDate, eventDate,
        proposal.OffsetValue ?? 0, proposal.OffsetUnit ?? ObligationOffsetUnit.Days, BusinessDayRule.None,
        eventDate is null && anchor == ObligationAnchor.FixedDate ? proposal.Recurrence : ObligationRecurrence.None, 7, [TestUsers.Mehmet.Id]);

    [Fact]
    public async Task Suggestions_wait_for_a_person_and_are_not_obligations()
    {
        var documentId = await ContractAsync(Report(), Notice(), Delivery());
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Mehmet);

        var waiting = await ProposalAppService.GetListAsync(new ObligationProposalListInput());
        waiting.TotalCount.ShouldBe(3);
        waiting.Items.ShouldAllBe(p => p.Status == ObligationProposalStatus.Pending && p.DocumentId == documentId && p.IsCurrentVersion);
        var report = waiting.Items.Single(p => p.Category == ObligationCategory.Reporting);
        (report.Evidence, report.ClauseNumber, report.PageNumber, report.Recurrence, report.RuleText).ShouldBe(
            (ReportSentence, "7.2", 3, ObligationRecurrence.Monthly, "ayın ilk beş iş günü"));
        report.Priority.ShouldBe(ObligationPriority.Medium);
        waiting.Items.Single(p => p.Category == ObligationCategory.Termination).Priority.ShouldBe(ObligationPriority.High);
        waiting.Items.Single(p => p.Category == ObligationCategory.Delivery).Ambiguities.ShouldBe([ProposalAmbiguity.UnresolvedReference]);

        (await ObligationAppService.GetByDocumentAsync(documentId)).ShouldAllBe(o => o.Source == ObligationSource.Derived);
        (await DashboardAppService.GetAsync()).PendingObligationSuggestions.ShouldBe(3);

        using var owner = LoginAs(TestUsers.Ayse);
        (await NotificationAppService.GetListAsync()).Items
            .ShouldContain(n => n.Kind == LiveEventKind.ObligationSuggestions && n.SubjectId == documentId);
    }

    [Fact]
    public async Task Approving_creates_the_obligation_with_its_clause()
    {
        var documentId = await ContractAsync(Notice());
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var notice = (await ProposalAppService.GetByDocumentAsync(documentId)).Single();

        var obligation = await ProposalAppService.ApproveAsync(notice.Id, Approval(notice, ObligationAnchor.EndDate));

        obligation.DueDate.ShouldBe(EndDate.AddDays(-60));
        (obligation.Source, obligation.Category, obligation.Priority, obligation.ResponsibleParty).ShouldBe(
            (ObligationSource.Proposal, ObligationCategory.Termination, ObligationPriority.High, ResponsibleParty.Counterparty));
        (obligation.ProposalId, obligation.SourceExcerpt, obligation.SourceClauseNumber, obligation.SourcePageNumber).ShouldBe(
            (notice.Id, NoticeSentence, "2.3", 1));
        obligation.AssigneeUserIds.ShouldBe([TestUsers.Mehmet.Id]);

        var decided = (await ProposalAppService.GetByDocumentAsync(documentId)).Single();
        (decided.Status, decided.ObligationId, decided.ReviewedByUserId).ShouldBe((ObligationProposalStatus.Approved, obligation.Id, TestUsers.Ayse.Id));
        (await ProposalAppService.GetListAsync(new ObligationProposalListInput())).TotalCount.ShouldBe(0);
        (await Should.ThrowAsync<BusinessException>(ProposalAppService.ApproveAsync(notice.Id, Approval(notice, ObligationAnchor.EndDate))))
            .Code.ShouldBe(ExceptionCodes.ObligationProposal.AlreadyDecided);
    }

    [Fact]
    public async Task A_deadline_counted_from_an_event_needs_the_events_date()
    {
        var documentId = await ContractAsync(Delivery());
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var delivery = (await ProposalAppService.GetByDocumentAsync(documentId)).Single();

        (await Should.ThrowAsync<BusinessException>(ProposalAppService.ApproveAsync(delivery.Id, Approval(delivery))))
            .Code.ShouldBe(ExceptionCodes.ObligationProposal.DateRequired);

        // Delivered on Monday 2 March 2099: ten business days later is Monday 16 March.
        var obligation = await ProposalAppService.ApproveAsync(delivery.Id, Approval(delivery, eventDate: new DateOnly(2099, 3, 2)));
        obligation.DueDate.ShouldBe(new DateOnly(2099, 3, 16));
        obligation.Anchor.ShouldBe(ObligationAnchor.FixedDate);
    }

    [Fact]
    public async Task Reviewers_correct_flag_and_reject_suggestions()
    {
        var documentId = await ContractAsync(Report(), Delivery());
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Mehmet);
        var proposals = await ProposalAppService.GetByDocumentAsync(documentId);
        var report = proposals.Single(p => p.Category == ObligationCategory.Reporting);
        var delivery = proposals.Single(p => p.Category == ObligationCategory.Delivery);

        var edited = await ProposalAppService.UpdateAsync(report.Id, new ObligationProposalUpdateDto(
            "Aylık SLA raporunu iste", "Sağlayıcıdan talep edilir", ObligationCategory.Sla, ObligationPriority.High, ResponsibleParty.Counterparty,
            ObligationRecurrence.Monthly));
        (edited.Title, edited.Category, edited.Priority, edited.ResponsibleParty).ShouldBe(
            ("Aylık SLA raporunu iste", ObligationCategory.Sla, ObligationPriority.High, ResponsibleParty.Counterparty));

        var flagged = await ProposalAppService.FlagAsync(report.Id, new ObligationProposalDecisionDto("Hukuk görüşü alınsın"));
        (flagged.Status, flagged.ReviewNote).ShouldBe((ObligationProposalStatus.NeedsReview, "Hukuk görüşü alınsın"));
        var rejected = await ProposalAppService.RejectAsync(delivery.Id, new ObligationProposalDecisionDto("Bizim yükümlülüğümüz değil"));
        rejected.Status.ShouldBe(ObligationProposalStatus.Rejected);

        var waiting = await ProposalAppService.GetListAsync(new ObligationProposalListInput());
        waiting.Items.Select(p => p.Id).ShouldBe([report.Id]);
        (await Should.ThrowAsync<BusinessException>(ProposalAppService.UpdateAsync(delivery.Id, new ObligationProposalUpdateDto(
                "x", null, ObligationCategory.Other, ObligationPriority.Low, ResponsibleParty.Unknown, ObligationRecurrence.None))))
            .Code.ShouldBe(ExceptionCodes.ObligationProposal.AlreadyDecided);
    }

    [Fact]
    public void Reviewers_review_suggestions_and_contract_managers_approve_them()
    {
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.Reviewer).ShouldContain(ObligationPermissions.Review);
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.Reviewer).ShouldNotContain(ObligationPermissions.Manage);
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.ContractManager).ShouldContain(ObligationPermissions.Review);
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.ContractManager).ShouldContain(ObligationPermissions.Manage);
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.Reader).ShouldNotContain(ObligationPermissions.Review);
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.Employee).ShouldNotContain(ObligationPermissions.Review);
    }

    [Fact]
    public async Task A_new_version_keeps_decisions_and_never_changes_approved_obligations()
    {
        var documentId = await ContractAsync(Report(), Notice(), Delivery());
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var first = await ProposalAppService.GetByDocumentAsync(documentId);
        var notice = first.Single(p => p.Category == ObligationCategory.Termination);
        var approved = await ProposalAppService.ApproveAsync(notice.Id, Approval(notice, ObligationAnchor.EndDate));
        await ProposalAppService.RejectAsync(first.Single(p => p.Category == ObligationCategory.Reporting).Id, new ObligationProposalDecisionDto(null));

        // The re-signed contract: the notice and report clauses are word for word the same, the delivery clause changed.
        ExtractionProvider.Obligations.Clear();
        ExtractionProvider.Obligations.AddRange([Report(), Notice(), Delivery("Yüklenici, teslimattan itibaren 5 iş günü içinde kabul tutanağını imzalatır.")]);
        TextExtractor.Register("hizmet-v2.pdf", SyntheticContracts.ServiceAgreementV2);
        await DocumentAppService.UploadVersionAsync(documentId, new DocumentVersionUploadDto
        {
            File = File("hizmet-v2.pdf", ContractDocumentConstants.PdfContentType, [.. TestDocuments.Pdf, (byte)'\n'])
        });
        await ProcessAllAsync();

        var second = await ProposalAppService.GetByDocumentAsync(documentId);
        second.ShouldAllBe(p => p.DocumentVersionId != notice.DocumentVersionId);
        var carried = second.Single(p => p.Category == ObligationCategory.Termination);
        (carried.Status, carried.ObligationId, carried.IsCarriedOver).ShouldBe((ObligationProposalStatus.Approved, approved.Id, true));
        second.Single(p => p.Category == ObligationCategory.Reporting).Status.ShouldBe(ObligationProposalStatus.Rejected);
        second.Single(p => p.Category == ObligationCategory.Delivery).Status.ShouldBe(ObligationProposalStatus.Pending);
        (await ProposalAppService.GetListAsync(new ObligationProposalListInput { Status = ObligationProposalStatus.Superseded }))
            .Items.Single().Evidence.ShouldBe(DeliverySentence);

        var obligation = (await ObligationAppService.GetByDocumentAsync(documentId)).Single(o => o.Id == approved.Id);
        (obligation.DueDate, obligation.Title, obligation.SourceExcerpt).ShouldBe((approved.DueDate, approved.Title, NoticeSentence));
    }

    [Fact]
    public async Task Deleting_the_obligation_lets_the_suggestion_be_decided_again()
    {
        var documentId = await ContractAsync(Notice());
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var notice = (await ProposalAppService.GetByDocumentAsync(documentId)).Single();
        var obligation = await ProposalAppService.ApproveAsync(notice.Id, Approval(notice, ObligationAnchor.EndDate));

        await ObligationAppService.DeleteAsync(obligation.Id);

        var reopened = (await ProposalAppService.GetByDocumentAsync(documentId)).Single();
        (reopened.Status, reopened.ObligationId).ShouldBe((ObligationProposalStatus.Pending, (Guid?)null));
    }

    [Fact]
    public async Task Failed_suggestions_keep_the_fields_and_warn()
    {
        ExtractionProvider.ObligationsFailed = true;
        var documentId = await ContractAsync(Notice());
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);

        (await ProposalAppService.GetByDocumentAsync(documentId)).ShouldBeEmpty();
        (await ExtractionAppService.GetAsync(documentId, null)).Fields
            .Single(f => f.FieldKey == ContractFieldCatalog.Keys.EndDate).EffectiveValue.ShouldBe(EndDate.ToString("yyyy-MM-dd"));
        var run = (await GetRequiredService<IDocumentProcessingRunRepository>().GetListAsync()).Single(r => r.DocumentId == documentId);
        run.Warnings.ShouldContain(ProcessingConstants.Warnings.ObligationSuggestionsFailed);
    }
}
