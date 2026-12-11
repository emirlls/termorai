using Termorai.Entities.Audit;
using Termorai.Entities.Collections;
using Termorai.Entities.Conversations;
using Termorai.Entities.Documents;
using Termorai.Entities.Extraction;
using Termorai.Entities.Notifications;
using Termorai.Entities.Obligations;
using Termorai.Entities.Departments;
using Termorai.Entities.Holidays;
using Termorai.Entities.Processing;
using Termorai.Entities.Reviews;
using Termorai.Entities.Risks;
using Termorai.Entities.Workspaces;
using Termorai.Extensions;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.OpenIddict.Applications;
using Volo.Abp.OpenIddict.Authorizations;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.OpenIddict.Scopes;
using Volo.Abp.OpenIddict.Tokens;
using Volo.Abp.PermissionManagement;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;

namespace Termorai.EntityFrameworkCore;

/// <summary>
/// The host's single DbContext: it replaces the module contexts at runtime (one connection and one
/// transaction per unit of work) and is the context migrations are generated from.
/// Every table is snake_case and ABP module tables carry no "Abp" prefix (see <see cref="AbpModuleTableNames"/>).
/// </summary>
[ReplaceDbContext(typeof(ITermoraiDbContext))]
[ReplaceDbContext(typeof(IIdentityDbContext))]
[ReplaceDbContext(typeof(IOpenIddictDbContext))]
[ReplaceDbContext(typeof(IPermissionManagementDbContext))]
[ReplaceDbContext(typeof(ISettingManagementDbContext))]
[ReplaceDbContext(typeof(ITenantManagementDbContext))]
[ConnectionStringName(TermoraiDbProperties.ConnectionStringName)]
public class TermoraiHttpApiHostDbContext :
    AbpDbContext<TermoraiHttpApiHostDbContext>,
    ITermoraiDbContext,
    IIdentityDbContext,
    IOpenIddictDbContext,
    IPermissionManagementDbContext,
    ISettingManagementDbContext,
    ITenantManagementDbContext
{
    // Termorai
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
    public DbSet<VersionChangeReview> VersionChangeReviews { get; set; } = default!;
    public DbSet<ReviewTask> ReviewTasks { get; set; } = default!;
    public DbSet<ContractAuditEntry> ContractAuditEntries { get; set; } = default!;
    public DbSet<AiUsageRecord> AiUsageRecords { get; set; } = default!;
    public DbSet<Notification> Notifications { get; set; } = default!;
    public DbSet<Obligation> Obligations { get; set; } = default!;
    public DbSet<Department> Departments { get; set; } = default!;
    public DbSet<ObligationEvidence> ObligationEvidence { get; set; } = default!;
    public DbSet<ObligationProposal> ObligationProposals { get; set; } = default!;
    public DbSet<Holiday> Holidays { get; set; } = default!;


    // Identity
    public DbSet<IdentityUser> Users { get; set; } = default!;
    public DbSet<IdentityRole> Roles { get; set; } = default!;
    public DbSet<IdentityClaimType> ClaimTypes { get; set; } = default!;
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; } = default!;
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; } = default!;
    public DbSet<IdentityLinkUser> LinkUsers { get; set; } = default!;
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; } = default!;
    public DbSet<IdentitySession> Sessions { get; set; } = default!;

    // OpenIddict
    public DbSet<OpenIddictApplication> Applications { get; set; } = default!;
    public DbSet<OpenIddictAuthorization> Authorizations { get; set; } = default!;
    public DbSet<OpenIddictScope> Scopes { get; set; } = default!;
    public DbSet<OpenIddictToken> Tokens { get; set; } = default!;

    // Permission management
    public DbSet<PermissionGroupDefinitionRecord> PermissionGroups { get; set; } = default!;
    public DbSet<PermissionDefinitionRecord> Permissions { get; set; } = default!;
    public DbSet<PermissionGrant> PermissionGrants { get; set; } = default!;
    public DbSet<ResourcePermissionGrant> ResourcePermissionGrants { get; set; } = default!;

    // Setting management
    public DbSet<Setting> Settings { get; set; } = default!;
    public DbSet<SettingDefinitionRecord> SettingDefinitionRecords { get; set; } = default!;

    // Tenant management
    public DbSet<Tenant> Tenants { get; set; } = default!;
    public DbSet<TenantConnectionString> TenantConnectionStrings { get; set; } = default!;

    static TermoraiHttpApiHostDbContext()
    {
        AbpModuleTableNames.Configure();
    }

    public TermoraiHttpApiHostDbContext(DbContextOptions<TermoraiHttpApiHostDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureTenantManagement();
        builder.ConfigureTermorai();
        builder.ConfigureTermoraiSearchStore();

        // ABP module tables follow the same PostgreSQL convention as the module: users, permission_grants ...
        builder.ApplySnakeCaseNamingToAllTables();
    }
}
