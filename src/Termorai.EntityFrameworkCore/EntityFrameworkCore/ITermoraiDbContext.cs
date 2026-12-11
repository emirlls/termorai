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
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.EntityFrameworkCore;

/// <summary>
/// Repositories depend on this interface rather than the concrete context, so a host application can
/// merge the module into its own DbContext with <c>[ReplaceDbContext(typeof(ITermoraiDbContext))]</c>.
/// </summary>
[ConnectionStringName(TermoraiDbProperties.ConnectionStringName)]
public interface ITermoraiDbContext : IEfCoreDbContext
{
    DbSet<WorkspaceMembership> WorkspaceMemberships { get; }
    DbSet<WorkspaceInvitation> WorkspaceInvitations { get; }
    DbSet<WorkspaceSettings> WorkspaceSettings { get; }
    DbSet<Collection> Collections { get; }
    DbSet<ContractDocument> ContractDocuments { get; }
    DbSet<DocumentVersion> DocumentVersions { get; }
    DbSet<DocumentProcessingRun> DocumentProcessingRuns { get; }
    DbSet<DocumentChunk> DocumentChunks { get; }
    DbSet<ExtractedField> ExtractedFields { get; }
    DbSet<ExtractedClause> ExtractedClauses { get; }
    DbSet<RiskRule> RiskRules { get; }
    DbSet<RiskFinding> RiskFindings { get; }
    DbSet<Conversation> Conversations { get; }
    DbSet<ConversationMessage> ConversationMessages { get; }
    DbSet<ReviewTask> ReviewTasks { get; }
    DbSet<VersionChangeReview> VersionChangeReviews { get; }
    DbSet<ContractAuditEntry> ContractAuditEntries { get; }
    DbSet<AiUsageRecord> AiUsageRecords { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<Obligation> Obligations { get; }
    DbSet<Department> Departments { get; }
    DbSet<ObligationEvidence> ObligationEvidence { get; }
    DbSet<ObligationProposal> ObligationProposals { get; }
    DbSet<Holiday> Holidays { get; }
}
