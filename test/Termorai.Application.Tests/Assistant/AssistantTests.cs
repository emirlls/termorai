using System.Linq;
using System.Threading.Tasks;
using Termorai.AiServices;
using Termorai.Dtos.Assistant;
using Termorai.Dtos.Collections;
using Termorai.Enums;
using Termorai.Security;
using Shouldly;
using Xunit;

namespace Termorai.Assistant;

public class AssistantTests : TermoraiApplicationTestBase
{
    [Fact]
    public async Task An_answer_cites_the_retrieved_passage_with_its_page()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var collection = await CreateCollectionAsync();
        var uploaded = await UploadAsync(collection.Id);
        await ProcessAllAsync();

        var conversation = await ConversationAppService.CreateAsync(
            new ConversationCreateDto(ConversationScope.Document, uploaded.Document.Id, null, "Hizmet bedeli kaç gün içinde ödenir?"));
        conversation.Messages.Last().Status.ShouldBe(AnswerStatus.Pending);

        await AnswerAllAsync();

        var answer = (await ConversationAppService.GetAsync(conversation.Conversation.Id)).Messages.Last();
        answer.Status.ShouldBe(AnswerStatus.Completed);
        answer.InsufficientEvidence.ShouldBeFalse();
        var citation = answer.Citations.Single();
        citation.DocumentId.ShouldBe(uploaded.Document.Id);
        citation.PageNumber.ShouldNotBeNull();
        AssistantProvider.Requests.Single().Sources.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task A_workspace_question_naming_one_contract_is_answered_from_that_contract_only()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        TextExtractor.Register("02.pdf", SyntheticContracts.ServiceAgreementV2);
        var collection = await CreateCollectionAsync();
        var first = await UploadAsync(collection.Id, "01.pdf", "01-hizmet-sozlesmesi-v1");
        await UploadAsync(collection.Id, "02.pdf", "02-hizmet-sozlesmesi-v2");
        await ProcessAllAsync();

        var conversation = await ConversationAppService.CreateAsync(new ConversationCreateDto(
            ConversationScope.Workspace, null, null, "01 hizmet sözleşmesinde ödeme vadesi kaç gün ve sözleşme kendiliğinden yenileniyor mu?"));
        await AnswerAllAsync();

        AssistantProvider.Requests.Single().Sources.Select(s => s.DocumentTitle).Distinct().ShouldBe(["01-hizmet-sozlesmesi-v1"]);
        var answer = (await ConversationAppService.GetAsync(conversation.Conversation.Id)).Messages.Last();
        answer.Citations.ShouldAllBe(c => c.DocumentId == first.Document.Id);
    }

    [Fact]
    public async Task A_workspace_question_naming_no_contract_searches_every_readable_contract()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        TextExtractor.Register("02.pdf", SyntheticContracts.ServiceAgreementV2);
        var collection = await CreateCollectionAsync();
        await UploadAsync(collection.Id, "01.pdf", "01-hizmet-sozlesmesi-v1");
        await UploadAsync(collection.Id, "02.pdf", "02-hizmet-sozlesmesi-v2");
        await ProcessAllAsync();

        await ConversationAppService.CreateAsync(new ConversationCreateDto(
            ConversationScope.Workspace, null, null, "Hizmet bedeli fatura tarihinden itibaren kaç gün içinde ödenir?"));
        await AnswerAllAsync();

        AssistantProvider.Requests.Single().Sources.Select(s => s.DocumentTitle).Distinct()
            .ShouldBe(["01-hizmet-sozlesmesi-v1", "02-hizmet-sozlesmesi-v2"], ignoreOrder: true);
    }

    [Fact]
    public async Task Without_any_readable_evidence_the_model_is_not_asked()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var collection = await CreateCollectionAsync();

        var conversation = await ConversationAppService.CreateAsync(
            new ConversationCreateDto(ConversationScope.Collection, null, collection.Id, "Fesih bildirim süresi nedir?"));
        await AnswerAllAsync();

        var answer = (await ConversationAppService.GetAsync(conversation.Conversation.Id)).Messages.Last();
        answer.Status.ShouldBe(AnswerStatus.Completed);
        answer.InsufficientEvidence.ShouldBeTrue();
        answer.Citations.ShouldBeEmpty();
        AssistantProvider.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Access_removed_before_answering_is_respected_by_retrieval()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.Reader);
        using var tenant = InWorkspace(WorkspaceA);

        CollectionDto collection;
        using (LoginAs(TestUsers.Ayse))
        {
            collection = await CreateCollectionAsync();
            await CollectionAppService.SetMembersAsync(collection.Id, new CollectionMembersUpdateDto([TestUsers.Mehmet.Id]));
            await UploadAsync(collection.Id);
        }

        await ProcessAllAsync();

        using (LoginAs(TestUsers.Mehmet))
        {
            await ConversationAppService.CreateAsync(new ConversationCreateDto(ConversationScope.Collection, null, collection.Id, "Ödeme vadesi nedir?"));
        }

        using (LoginAs(TestUsers.Ayse))
        {
            await CollectionAppService.SetMembersAsync(collection.Id, new CollectionMembersUpdateDto([]));
        }

        await AnswerAllAsync();

        AssistantProvider.Requests.ShouldBeEmpty();
    }
}
