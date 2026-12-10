using System.Linq;
using System.Threading.Tasks;
using Termorai.Dtos.Assistant;
using Termorai.Dtos.Collections;
using Termorai.Dtos.Documents;
using Termorai.Enums;
using Termorai.Security;
using Shouldly;
using Xunit;

namespace Termorai.Access;

/// <summary>
/// Company documents open to every member (policies, procedures) next to confidential ones (loans, tenders, employment
/// contracts) that only roles with view-all may read: in listings, in retrieval and in assistant answers.
/// </summary>
public class ConfidentialityTests : TermoraiApplicationTestBase
{
    private const string PolicyTitle = "İzin prosedürü";
    private const string LoanTitle = "Kredi sözleşmesi";

    [Fact]
    public async Task A_collection_visible_to_all_members_is_readable_by_staff_never_added_also_after_joining_later()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.TenantAdmin);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.Reader);
        using var tenant = InWorkspace(WorkspaceA);

        var (policies, confidential) = await SeedAsync();

        // Zeynep joins after the collections were created and is added to none of them.
        await JoinAsync(WorkspaceA, TestUsers.Zeynep, WorkspaceRole.Reader);
        foreach (var staff in new[] { TestUsers.Mehmet, TestUsers.Zeynep })
        {
            using (LoginAs(staff))
            {
                (await CollectionAppService.GetListAsync(new CollectionListInput())).Items.Select(c => c.Id).ShouldBe([policies.Id]);
                (await DocumentAppService.GetListAsync(new ContractDocumentListInput())).Items.ShouldAllBe(d => d.CollectionId == policies.Id);
            }
        }

        using (LoginAs(TestUsers.Ayse))
        {
            (await CollectionAppService.GetListAsync(new CollectionListInput())).Items.Select(c => c.Id)
                .ShouldBe([policies.Id, confidential.Id], ignoreOrder: true);
        }
    }

    [Fact]
    public async Task Staff_asking_the_whole_workspace_get_answers_from_shared_documents_only()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.TenantAdmin);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.Reader);
        using var tenant = InWorkspace(WorkspaceA);
        await SeedAsync();

        ConversationDetailDto staffThread;
        using (LoginAs(TestUsers.Mehmet))
        {
            staffThread = await ConversationAppService.CreateAsync(
                new ConversationCreateDto(ConversationScope.Workspace, null, null, "Ödeme ve sorumluluk koşulları nelerdir?"));
        }

        await AnswerAllAsync();

        // The model was given passages of the shared document only: the confidential text never reached it.
        AssistantProvider.Requests.Single().Sources.ShouldAllBe(s => s.DocumentTitle == PolicyTitle);
        using (LoginAs(TestUsers.Mehmet))
        {
            var answer = (await ConversationAppService.GetAsync(staffThread.Conversation.Id)).Messages.Last();
            answer.Citations.ShouldNotBeEmpty();
            answer.Citations.ShouldAllBe(c => c.DocumentTitle == PolicyTitle);
        }

        using (LoginAs(TestUsers.Ayse))
        {
            await ConversationAppService.CreateAsync(
                new ConversationCreateDto(ConversationScope.Workspace, null, null, "Ödeme ve sorumluluk koşulları nelerdir?"));
        }

        await AnswerAllAsync();

        AssistantProvider.Requests.Last().Sources.Select(s => s.DocumentTitle).Distinct().ShouldBe([PolicyTitle, LoanTitle], ignoreOrder: true);
    }

    [Fact]
    public async Task Staff_never_see_an_administrators_conversation()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.TenantAdmin);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.Reader);
        using var tenant = InWorkspace(WorkspaceA);
        await SeedAsync();

        ConversationDetailDto adminThread;
        using (LoginAs(TestUsers.Ayse))
        {
            adminThread = await ConversationAppService.CreateAsync(
                new ConversationCreateDto(ConversationScope.Workspace, null, null, "Kredinin faiz koşulları nedir?"));
        }

        await AnswerAllAsync();

        using (LoginAs(TestUsers.Mehmet))
        {
            (await ConversationAppService.GetListAsync(new ConversationListInput())).ShouldBeEmpty();
            await Should.ThrowAsync<Volo.Abp.BusinessException>(ConversationAppService.GetAsync(adminThread.Conversation.Id));
        }
    }

    [Fact]
    public async Task Closing_a_collection_withholds_answers_already_given_from_it()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.TenantAdmin);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.Reader);
        using var tenant = InWorkspace(WorkspaceA);
        var (policies, _) = await SeedAsync();

        ConversationDetailDto thread;
        using (LoginAs(TestUsers.Mehmet))
        {
            thread = await ConversationAppService.CreateAsync(
                new ConversationCreateDto(ConversationScope.Workspace, null, null, "Ödeme koşulları nelerdir?"));
        }

        await AnswerAllAsync();

        using (LoginAs(TestUsers.Ayse))
        {
            await CollectionAppService.UpdateAsync(policies.Id, Save(policies.Name, CollectionKind.General, CollectionVisibility.Restricted));
        }

        using (LoginAs(TestUsers.Mehmet))
        {
            var answer = (await ConversationAppService.GetAsync(thread.Conversation.Id)).Messages.Last();
            answer.ContentWithheld.ShouldBeTrue();
            answer.Content.ShouldBeEmpty();
            answer.Citations.ShouldBeEmpty();

            await ConversationAppService.AskAsync(thread.Conversation.Id, new QuestionDto("Peki sorumluluk?"));
        }

        await AnswerAllAsync();

        // Nothing is readable any more: the model is not asked, and the withheld answer is not replayed as history.
        AssistantProvider.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task A_general_document_is_indexed_for_search_without_contract_analysis()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.TenantAdmin);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var policies = await CollectionAppService.CreateAsync(Save("İK prosedürleri", CollectionKind.General, CollectionVisibility.AllMembers));
        var uploaded = await UploadAsync(policies.Id, "izin.pdf", PolicyTitle);

        await ProcessAllAsync();

        var detail = await DocumentAppService.GetAsync(uploaded.Document.Id);
        detail.Document.Status.ShouldBe(DocumentStatus.Ready);
        detail.CurrentProcessing!.IndexOnly.ShouldBeTrue();
        ExtractionProvider.Requests.ShouldBeEmpty();
        (await ExtractionAppService.GetAsync(uploaded.Document.Id, null)).Fields.ShouldBeEmpty();
        (await RiskFindingAppService.GetByDocumentAsync(uploaded.Document.Id, null)).ShouldBeEmpty();
    }

    [Fact]
    public async Task The_kind_of_a_collection_is_kept_on_update()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.TenantAdmin);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var policies = await CollectionAppService.CreateAsync(Save("İK prosedürleri", CollectionKind.General, CollectionVisibility.AllMembers));

        var updated = await CollectionAppService.UpdateAsync(policies.Id, Save("İK", CollectionKind.Contracts, CollectionVisibility.AllMembers));

        updated.Kind.ShouldBe(CollectionKind.General);
    }

    /// <summary>A shared policy collection and a confidential contract collection, each with one processed document.</summary>
    private async Task<(CollectionDto Policies, CollectionDto Confidential)> SeedAsync()
    {
        CollectionDto policies, confidential;
        using (LoginAs(TestUsers.Ayse))
        {
            policies = await CollectionAppService.CreateAsync(Save("İK prosedürleri", CollectionKind.General, CollectionVisibility.AllMembers));
            confidential = await CollectionAppService.CreateAsync(Save("Krediler", CollectionKind.Contracts, CollectionVisibility.Restricted));
            await UploadAsync(policies.Id, "izin.pdf", PolicyTitle);
            await UploadAsync(confidential.Id, "kredi.pdf", LoanTitle);
        }

        await ProcessAllAsync();
        return (policies, confidential);
    }

    private static CollectionSaveDto Save(string name, CollectionKind kind, CollectionVisibility visibility) =>
        new(name, null, ContractCategory.Other, false, kind, visibility);
}
