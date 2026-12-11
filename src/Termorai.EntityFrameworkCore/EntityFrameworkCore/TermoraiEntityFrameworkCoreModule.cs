using Termorai.Entities.Audit;
using Termorai.Entities.Collections;
using Termorai.Entities.Conversations;
using Termorai.Entities.Departments;
using Termorai.Entities.Holidays;
using Termorai.Entities.Documents;
using Termorai.Entities.Extraction;
using Termorai.Entities.Notifications;
using Termorai.Entities.Obligations;
using Termorai.Entities.Processing;
using Termorai.Entities.Reviews;
using Termorai.Entities.Risks;
using Termorai.Entities.Workspaces;
using Termorai.Repositories.Audit;
using Termorai.Repositories.Collections;
using Termorai.Repositories.Conversations;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Extraction;
using Termorai.Repositories.Notifications;
using Termorai.Repositories.Obligations;
using Termorai.Repositories.Departments;
using Termorai.Repositories.Holidays;
using Termorai.Repositories.Processing;
using Termorai.Repositories.Reviews;
using Termorai.Repositories.Risks;
using Termorai.Repositories.Workspaces;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace Termorai.EntityFrameworkCore;

[DependsOn(
    typeof(TermoraiDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class TermoraiEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<TermoraiDbContext>(options =>
        {
            options.AddDefaultRepositories<ITermoraiDbContext>();

            options.AddRepository<WorkspaceMembership, EfCoreWorkspaceMembershipRepository>();
            options.AddRepository<WorkspaceInvitation, EfCoreWorkspaceInvitationRepository>();
            options.AddRepository<WorkspaceSettings, EfCoreWorkspaceSettingsRepository>();
            options.AddRepository<Collection, EfCoreCollectionRepository>();
            options.AddRepository<ContractDocument, EfCoreContractDocumentRepository>();
            options.AddRepository<DocumentVersion, EfCoreDocumentVersionRepository>();
            options.AddRepository<DocumentProcessingRun, EfCoreDocumentProcessingRunRepository>();
            options.AddRepository<DocumentChunk, EfCoreDocumentChunkRepository>();
            options.AddRepository<ExtractedField, EfCoreExtractedFieldRepository>();
            options.AddRepository<ExtractedClause, EfCoreExtractedClauseRepository>();
            options.AddRepository<RiskRule, EfCoreRiskRuleRepository>();
            options.AddRepository<RiskFinding, EfCoreRiskFindingRepository>();
            options.AddRepository<Conversation, EfCoreConversationRepository>();
            options.AddRepository<ConversationMessage, EfCoreConversationMessageRepository>();
            options.AddRepository<ReviewTask, EfCoreReviewTaskRepository>();
            options.AddRepository<VersionChangeReview, EfCoreVersionChangeReviewRepository>();
            options.AddRepository<ContractAuditEntry, EfCoreContractAuditEntryRepository>();
            options.AddRepository<AiUsageRecord, EfCoreAiUsageRecordRepository>();
            options.AddRepository<Notification, EfCoreNotificationRepository>();
            options.AddRepository<Obligation, EfCoreObligationRepository>();
            options.AddRepository<Department, EfCoreDepartmentRepository>();
            options.AddRepository<ObligationEvidence, EfCoreObligationEvidenceRepository>();
            options.AddRepository<ObligationProposal, EfCoreObligationProposalRepository>();
            options.AddRepository<Holiday, EfCoreHolidayRepository>();
        });
    }
}
