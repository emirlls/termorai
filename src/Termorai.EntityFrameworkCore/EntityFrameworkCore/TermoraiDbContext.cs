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

[ConnectionStringName(TermoraiDbProperties.ConnectionStringName)]
public class TermoraiDbContext : AbpDbContext<TermoraiDbContext>, ITermoraiDbContext
{
    public DbSet<WorkspaceMembership> WorkspaceMemberships { get; set; } = default!;
    public DbSet<WorkspaceInvitation> WorkspaceInvitations { get; set; } = default!;
    public DbSet<WorkspaceSettings> WorkspaceSettings { get; set; } = default!;
    public DbSet<Collection> Collections { get; set; } = default!;
    public DbSet<ContractDocument> ContractDocuments { get; set; } = default!;
    public DbSet<DocumentVersion> DocumentVersions { get; set; } = default!;
    public DbSet<DocumentProcessingRun> DocumentProcessingRuns { get; set; } = default!;
    public DbSet<DocumentChunk> DocumentChunks { get; set; } = default!;
    public DbSet<ExtractedField> ExtractedFields { get; set; } = default!;
    public DbSet<ExtractedClause> ExtractedClauses { get; set; } = default!;
    public DbSet<RiskRule> RiskRules { get; set; } = default!;
    public DbSet<RiskFinding> RiskFindings { get; set; } = default!;
    public DbSet<Conversation> Conversations { get; set; } = default!;
    public DbSet<ConversationMessage> ConversationMessages { get; set; } = default!;
    public DbSet<ReviewTask> ReviewTasks { get; set; } = default!;
    public DbSet<VersionChangeReview> VersionChangeReviews { get; set; } = default!;
    public DbSet<ContractAuditEntry> ContractAuditEntries { get; set; } = default!;
    public DbSet<AiUsageRecord> AiUsageRecords { get; set; } = default!;
    public DbSet<Notification> Notifications { get; set; } = default!;
    public DbSet<Obligation> Obligations { get; set; } = default!;
    public DbSet<Department> Departments { get; set; } = default!;
    public DbSet<ObligationEvidence> ObligationEvidence { get; set; } = default!;
    public DbSet<ObligationProposal> ObligationProposals { get; set; } = default!;
    public DbSet<Holiday> Holidays { get; set; } = default!;

    public TermoraiDbContext(DbContextOptions<TermoraiDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureTermorai();
    }
}
