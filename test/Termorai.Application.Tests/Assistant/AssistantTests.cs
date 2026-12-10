using System.Linq;
using System.Threading.Tasks;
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
