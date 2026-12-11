namespace Termorai.Constants;

public static class DatabaseConstants
{
    public const string ConnectionStringName = "Default";
    public const string SchemaName = "termorai";
    public const string MigrationHistoryTable = "__ef_migrations_history";
    public const string MigrationHistorySchema = "public";

    /// <summary>Unbounded PostgreSQL text column, used for JSON documents and long free text.</summary>
    public const string TextColumnType = "text";

    public static class Tables
    {
        public const string WorkspaceMemberships = "workspace_memberships";
        public const string WorkspaceInvitations = "workspace_invitations";
        public const string WorkspaceSettings = "workspace_settings";
        public const string Collections = "collections";
        public const string CollectionMembers = "collection_members";
        public const string ContractDocuments = "contract_documents";
        public const string DocumentVersions = "document_versions";
        public const string ProcessingRuns = "document_processing_runs";
        public const string ProcessingStageAttempts = "document_processing_stage_attempts";
        public const string DocumentChunks = "document_chunks";
        public const string ExtractedFields = "extracted_fields";
        public const string ExtractedClauses = "extracted_clauses";
        public const string RiskRules = "risk_rules";
        public const string RiskFindings = "risk_findings";
        public const string Conversations = "conversations";
        public const string ConversationMessages = "conversation_messages";
        public const string MessageCitations = "message_citations";
        public const string VersionChangeReviews = "version_change_reviews";
        public const string ReviewTasks = "review_tasks";
        public const string ReviewComments = "review_comments";
        public const string ReviewStateChanges = "review_state_changes";
        public const string AuditEntries = "contract_audit_entries";
        public const string AiUsageRecords = "ai_usage_records";
        public const string Notifications = "notifications";
        public const string Obligations = "obligations";
        public const string Departments = "departments";
        public const string ObligationAssignees = "obligation_assignees";
        public const string ObligationEvidence = "obligation_evidence";
        public const string Holidays = "holidays";
        public const string ObligationProposals = "obligation_proposals";
    }

    /// <summary>pgvector: the extension, the column type and the approximate nearest-neighbour index of embeddings.</summary>
    public static class Vectors
    {
        public const string Extension = "vector";
        public const string IndexMethod = "hnsw";
        public const string CosineOperators = "vector_cosine_ops";
    }

    /// <summary>PostgreSQL full-text search of chunk text (keyword half of the hybrid retrieval).</summary>
    public static class FullText
    {
        /// <summary>Language-neutral configuration: documents are Turkish or English and the language is not known up front.</summary>
        public const string Configuration = "simple";
        public const string SearchVectorColumn = "search_vector";
        public const string SearchVectorProperty = "SearchVector";
        public const string IndexMethod = "GIN";
    }

    public static class Indexes
    {
        public const string ChunkEmbedding = "ix_document_chunks_embedding";
        public const string ChunkSearchVector = "ix_document_chunks_search_vector";
    }
}
