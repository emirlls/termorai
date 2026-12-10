using System;
using System.IO;
using System.Threading.Tasks;
using Termorai.AiServices;
using Termorai.Constants;
using Termorai.Dtos.Collections;
using Termorai.Dtos.Documents;
using Termorai.Entities.Workspaces;
using Termorai.Enums;
using Termorai.Access;
using Termorai.Managers.Risks;
using Termorai.Processors;
using Termorai.Repositories.Workspaces;
using Termorai.Security;
using Termorai.Services.Assistant;
using Termorai.Services.Collections;
using Termorai.Services.Comparisons;
using Termorai.Services.Dashboard;
using Termorai.Services.Documents;
using Termorai.Services.Extraction;
using Termorai.Services.Notifications;
using Termorai.Services.Reviews;
using Termorai.Services.Risks;
using Termorai.Services.Search;
using Volo.Abp.Content;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace Termorai;

public abstract class TermoraiApplicationTestBase : TermoraiTestBase<TermoraiApplicationTestModule>
{
    protected static readonly Guid WorkspaceA = Guid.Parse("10000000-0000-0000-0000-00000000000a");
    protected static readonly Guid WorkspaceB = Guid.Parse("10000000-0000-0000-0000-00000000000b");

    protected ICollectionAppService CollectionAppService => GetRequiredService<ICollectionAppService>();
    protected IContractDocumentAppService DocumentAppService => GetRequiredService<IContractDocumentAppService>();
    protected IExtractionAppService ExtractionAppService => GetRequiredService<IExtractionAppService>();
    protected IRiskFindingAppService RiskFindingAppService => GetRequiredService<IRiskFindingAppService>();
    protected IRiskRuleAppService RiskRuleAppService => GetRequiredService<IRiskRuleAppService>();
    protected ISearchAppService SearchAppService => GetRequiredService<ISearchAppService>();
    protected IConversationAppService ConversationAppService => GetRequiredService<IConversationAppService>();
    protected IVersionComparisonAppService ComparisonAppService => GetRequiredService<IVersionComparisonAppService>();
    protected IReviewTaskAppService ReviewTaskAppService => GetRequiredService<IReviewTaskAppService>();
    protected IDashboardAppService DashboardAppService => GetRequiredService<IDashboardAppService>();
    protected INotificationAppService NotificationAppService => GetRequiredService<INotificationAppService>();

    protected DocumentProcessingProcessor DocumentProcessor => GetRequiredService<DocumentProcessingProcessor>();
    protected AssistantAnswerProcessor AnswerProcessor => GetRequiredService<AssistantAnswerProcessor>();

    protected FakeDocumentTextExtractor TextExtractor => GetRequiredService<FakeDocumentTextExtractor>();
    protected FakeEmbeddingProvider EmbeddingProvider => GetRequiredService<FakeEmbeddingProvider>();
    protected FakeContractExtractionProvider ExtractionProvider => GetRequiredService<FakeContractExtractionProvider>();
    protected FakeAssistantProvider AssistantProvider => GetRequiredService<FakeAssistantProvider>();
    protected FakeWorkspacePermissionStore Permissions => GetRequiredService<FakeWorkspacePermissionStore>();
    protected TestClock Clock => (TestClock)GetRequiredService<IClock>();

    /// <summary>Runs the rest of the test (until disposed) inside the workspace.</summary>
    protected IDisposable InWorkspace(Guid tenantId) => GetRequiredService<ICurrentTenant>().Change(tenantId);

    /// <summary>Makes the user an active member with the role's permission preset; seeds the default rules once.</summary>
    protected async Task JoinAsync(Guid tenantId, TestUser user, WorkspaceRole role)
    {
        using (InWorkspace(tenantId))
        {
            await WithUnitOfWorkAsync(async () =>
            {
                var memberships = GetRequiredService<IWorkspaceMembershipRepository>();
                await memberships.InsertAsync(new WorkspaceMembership(GetRequiredService<IGuidGenerator>().Create(), tenantId, user.Id, role, Clock.Now));
                await GetRequiredService<RiskManager>().SeedDefaultsAsync(tenantId);
                return true;
            });
        }

        await Permissions.GrantRoleAsync(tenantId, user.Id, role);
    }

    protected Task<CollectionDto> CreateCollectionAsync(string name = "Tedarikçi sözleşmeleri", bool requiresReview = false)
    {
        return CollectionAppService.CreateAsync(new CollectionSaveDto(name, null, ContractCategory.Service, requiresReview));
    }

    protected Task<ContractDocumentDetailDto> UploadAsync(Guid collectionId, string fileName = "hizmet-sozlesmesi.pdf", string? title = null)
    {
        return DocumentAppService.UploadAsync(new ContractDocumentUploadDto
        {
            CollectionId = collectionId,
            Title = title,
            File = File(fileName, ContractDocumentConstants.PdfContentType, TestDocuments.Pdf)
        });
    }

    /// <summary>Runs every due processing stage; waits out retry backoffs when asked to.</summary>
    protected async Task ProcessAllAsync(bool waitOutBackoff = false)
    {
        for (var round = 0; round < 50; round++)
        {
            if (await DocumentProcessor.ProcessNextAsync())
            {
                continue;
            }

            if (!waitOutBackoff)
            {
                return;
            }

            Clock.Advance(TimeSpan.FromMinutes(10));
            if (!await DocumentProcessor.ProcessNextAsync())
            {
                return;
            }
        }
    }

    protected async Task AnswerAllAsync()
    {
        while (await AnswerProcessor.ProcessNextAsync())
        {
        }
    }

    protected static IRemoteStreamContent File(string fileName, string contentType, byte[] content)
    {
        return new RemoteStreamContent(new MemoryStream(content), fileName, contentType);
    }
}
