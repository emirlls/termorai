using System.Linq;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Dtos.Collections;
using Termorai.Dtos.Documents;
using Termorai.Dtos.Search;
using Termorai.Enums;
using Termorai.Security;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Termorai.Access;

/// <summary>Tenant isolation, collection-level access and the authorization of retrieval.</summary>
public class AccessControlTests : TermoraiApplicationTestBase
{
    [Fact]
    public async Task A_document_of_another_workspace_is_not_found()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        await JoinAsync(WorkspaceB, TestUsers.Mehmet, WorkspaceRole.TenantAdmin);

        ContractDocumentDetailDto uploaded;
        using (InWorkspace(WorkspaceA))
        using (LoginAs(TestUsers.Ayse))
        {
            var collection = await CreateCollectionAsync();
            uploaded = await UploadAsync(collection.Id);
        }

        await ProcessAllAsync();

        using (InWorkspace(WorkspaceB))
        using (LoginAs(TestUsers.Mehmet))
        {
            var exception = await Should.ThrowAsync<BusinessException>(DocumentAppService.GetAsync(uploaded.Document.Id));
            exception.Code.ShouldBe(ExceptionCodes.Document.NotFound);
            (await DocumentAppService.GetListAsync(new ContractDocumentListInput())).TotalCount.ShouldBe(0);
            (await SearchAppService.SearchAsync(new SearchRequestDto("sınırsız sorumlu", SearchMode.Hybrid, null, null, null))).Results.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task A_user_who_is_not_a_member_of_the_workspace_is_refused()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);

        using (InWorkspace(WorkspaceA))
        using (LoginAs(TestUsers.Mehmet))
        {
            var exception = await Should.ThrowAsync<BusinessException>(DocumentAppService.GetListAsync(new ContractDocumentListInput()));
            exception.Code.ShouldBe(ExceptionCodes.Workspace.MembershipRequired);
        }
    }

    [Fact]
    public async Task A_reader_sees_only_the_collections_they_were_added_to_also_in_search_results()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.Reader);
        using var tenant = InWorkspace(WorkspaceA);

        ContractDocumentDetailDto open, restricted;
        CollectionDto openCollection, restrictedCollection;
        using (LoginAs(TestUsers.Ayse))
        {
            openCollection = await CreateCollectionAsync("Ortak");
            restrictedCollection = await CreateCollectionAsync("Gizli");
            await CollectionAppService.SetMembersAsync(openCollection.Id, new CollectionMembersUpdateDto([TestUsers.Mehmet.Id]));
            open = await UploadAsync(openCollection.Id, "ortak.pdf");
            restricted = await UploadAsync(restrictedCollection.Id, "gizli.pdf");
        }

        await ProcessAllAsync();

        using (LoginAs(TestUsers.Mehmet))
        {
            (await CollectionAppService.GetListAsync(new CollectionListInput())).Items.Select(c => c.Id).ShouldBe([openCollection.Id]);
            (await Should.ThrowAsync<BusinessException>(DocumentAppService.GetAsync(restricted.Document.Id))).Code.ShouldBe(ExceptionCodes.Document.NotFound);

            var results = await SearchAppService.SearchAsync(new SearchRequestDto("sınırsız sorumlu", SearchMode.Hybrid, null, null, null));
            results.Results.ShouldNotBeEmpty();
            results.Results.ShouldAllBe(r => r.DocumentId == open.Document.Id);

            // A filter on a foreign collection narrows to nothing; it never widens the scope.
            (await SearchAppService.SearchAsync(new SearchRequestDto("sınırsız", SearchMode.Keyword, restrictedCollection.Id, null, null)))
                .Results.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task Removing_a_user_from_a_collection_ends_their_access_at_once()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.Reader);
        using var tenant = InWorkspace(WorkspaceA);

        CollectionDto collection;
        ContractDocumentDetailDto uploaded;
        using (LoginAs(TestUsers.Ayse))
        {
            collection = await CreateCollectionAsync();
            await CollectionAppService.SetMembersAsync(collection.Id, new CollectionMembersUpdateDto([TestUsers.Mehmet.Id]));
            uploaded = await UploadAsync(collection.Id);
        }

        using (LoginAs(TestUsers.Mehmet))
        {
            (await DocumentAppService.GetAsync(uploaded.Document.Id)).Document.Id.ShouldBe(uploaded.Document.Id);
        }

        using (LoginAs(TestUsers.Ayse))
        {
            await CollectionAppService.SetMembersAsync(collection.Id, new CollectionMembersUpdateDto([]));
        }

        using (LoginAs(TestUsers.Mehmet))
        {
            await Should.ThrowAsync<BusinessException>(DocumentAppService.GetAsync(uploaded.Document.Id));
        }
    }
}
