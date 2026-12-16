namespace Termorai.Constants;

/// <summary>
/// Business exception codes. Each code is also the localization key in <c>Localization/Termorai/*.json</c>.
/// </summary>
public static class ExceptionCodes
{
    private const string Prefix = "Termorai:";

    public static class Workspace
    {
        private const string CodePrefix = $"{Prefix}Workspace:";
        public const string TenantRequired = $"{CodePrefix}001";
        public const string MembershipRequired = $"{CodePrefix}002";
        public const string InvalidRole = $"{CodePrefix}003";
        public const string AlreadyActive = $"{CodePrefix}004";
        public const string AdminRequired = $"{CodePrefix}005";
        public const string LastAdmin = $"{CodePrefix}006";
        public const string MemberNotFound = $"{CodePrefix}007";
        public const string InvalidSettings = $"{CodePrefix}008";
    }

    public static class WorkspaceInvitation
    {
        private const string CodePrefix = $"{Prefix}WorkspaceInvitation:";
        public const string InvalidExpiry = $"{CodePrefix}001";
        public const string EmailMismatch = $"{CodePrefix}002";
        public const string Revoked = $"{CodePrefix}003";
        public const string AlreadyAccepted = $"{CodePrefix}004";
        public const string Expired = $"{CodePrefix}005";
        public const string NotFound = $"{CodePrefix}006";
        public const string VerifiedUserEmailRequired = $"{CodePrefix}007";
        public const string TenantNotFound = $"{CodePrefix}008";
    }

    public static class Collection
    {
        private const string CodePrefix = $"{Prefix}Collection:";
        public const string NotFound = $"{CodePrefix}001";
        public const string Archived = $"{CodePrefix}002";
        public const string NameTaken = $"{CodePrefix}003";
        public const string TooManyMembers = $"{CodePrefix}004";
        public const string MemberNotInWorkspace = $"{CodePrefix}005";
    }

    public static class Document
    {
        private const string CodePrefix = $"{Prefix}Document:";
        public const string NotFound = $"{CodePrefix}001";
        public const string Empty = $"{CodePrefix}002";
        public const string TooLarge = $"{CodePrefix}003";
        public const string UnsupportedFormat = $"{CodePrefix}004";
        public const string InvalidFileName = $"{CodePrefix}005";
        public const string Archived = $"{CodePrefix}006";
        public const string DuplicateVersion = $"{CodePrefix}007";
        public const string VersionNotFound = $"{CodePrefix}008";
        public const string UnsafeArchive = $"{CodePrefix}009";
        public const string NotReady = $"{CodePrefix}010";
    }

    public static class Processing
    {
        private const string CodePrefix = $"{Prefix}Processing:";
        public const string NotFound = $"{CodePrefix}001";
        public const string InvalidState = $"{CodePrefix}002";
        public const string NoExtractableText = $"{CodePrefix}003";
        public const string InvalidResult = $"{CodePrefix}004";
        public const string EmbeddingModelMismatch = $"{CodePrefix}005";
    }

    public static class ExtractedField
    {
        private const string CodePrefix = $"{Prefix}ExtractedField:";
        public const string NotFound = $"{CodePrefix}001";
        public const string InvalidValue = $"{CodePrefix}002";
        public const string UnknownField = $"{CodePrefix}003";
    }

    public static class RiskRule
    {
        private const string CodePrefix = $"{Prefix}RiskRule:";
        public const string NotFound = $"{CodePrefix}001";
        public const string InvalidParameters = $"{CodePrefix}002";
        public const string TypeTaken = $"{CodePrefix}003";
    }

    public static class RiskFinding
    {
        private const string CodePrefix = $"{Prefix}RiskFinding:";
        public const string NotFound = $"{CodePrefix}001";
        public const string InvalidState = $"{CodePrefix}002";
    }

    public static class Conversation
    {
        private const string CodePrefix = $"{Prefix}Conversation:";
        public const string NotFound = $"{CodePrefix}001";
        public const string InvalidScope = $"{CodePrefix}002";
        public const string MessageLimitReached = $"{CodePrefix}003";
        public const string AnswerPending = $"{CodePrefix}004";
        public const string InvalidState = $"{CodePrefix}005";
    }

    public static class Comparison
    {
        private const string CodePrefix = $"{Prefix}Comparison:";
        public const string SameVersion = $"{CodePrefix}001";
        public const string VersionNotIndexed = $"{CodePrefix}002";
    }

    public static class ReviewTask
    {
        private const string CodePrefix = $"{Prefix}ReviewTask:";
        public const string NotFound = $"{CodePrefix}001";
        public const string InvalidTransition = $"{CodePrefix}002";
        public const string AssigneeRequired = $"{CodePrefix}003";
        public const string AssigneeOnly = $"{CodePrefix}004";
        public const string AssigneeNotInWorkspace = $"{CodePrefix}005";
        public const string CommentLimitReached = $"{CodePrefix}006";
    }

    public static class Obligation
    {
        private const string CodePrefix = $"{Prefix}Obligation:";
        public const string NotFound = $"{CodePrefix}001";
        public const string InvalidState = $"{CodePrefix}002";
        public const string DerivedNotEditable = $"{CodePrefix}003";
        public const string AnchorMissing = $"{CodePrefix}004";
        public const string TooManyAssignees = $"{CodePrefix}005";
        public const string EvidenceNotFound = $"{CodePrefix}006";
        public const string EvidenceLimit = $"{CodePrefix}007";
        public const string EvidenceUnsupported = $"{CodePrefix}008";
        public const string NoPendingChange = $"{CodePrefix}009";
    }

    public static class ObligationProposal
    {
        private const string CodePrefix = $"{Prefix}ObligationProposal:";
        public const string NotFound = $"{CodePrefix}001";
        public const string AlreadyDecided = $"{CodePrefix}002";
        public const string DateRequired = $"{CodePrefix}003";
    }

    public static class Holiday
    {
        private const string CodePrefix = $"{Prefix}Holiday:";
        public const string NotFound = $"{CodePrefix}001";
        public const string DateTaken = $"{CodePrefix}002";
        public const string Limit = $"{CodePrefix}003";
    }

    public static class Department
    {
        private const string CodePrefix = $"{Prefix}Department:";
        public const string NotFound = $"{CodePrefix}001";
        public const string NameTaken = $"{CodePrefix}002";
        public const string OutsideDepartment = $"{CodePrefix}003";
    }

    public static class Notification
    {
        private const string CodePrefix = $"{Prefix}Notification:";
        public const string NotFound = $"{CodePrefix}001";
    }

    public static class LocalAiService
    {
        private const string CodePrefix = $"{Prefix}LocalAiService:";
        public const string Unavailable = $"{CodePrefix}001";
        public const string InvalidResponse = $"{CodePrefix}002";
        public const string Timeout = $"{CodePrefix}003";
        public const string UnprocessableDocument = $"{CodePrefix}004";
    }

    public static class Platform
    {
        private const string CodePrefix = $"{Prefix}Platform:";
        public const string WorkspaceNotFound = $"{CodePrefix}001";
        public const string WorkspaceNameTaken = $"{CodePrefix}002";
        public const string SelfServiceDisabled = $"{CodePrefix}003";
        public const string AlreadyInWorkspace = $"{CodePrefix}004";
    }

    public static class MyAccount
    {
        private const string CodePrefix = $"{Prefix}MyAccount:";
        public const string UserNotFound = $"{CodePrefix}001";
    }

    public static class Account
    {
        private const string CodePrefix = $"{Prefix}Account:";
        public const string InvalidEmailConfirmationLink = $"{CodePrefix}001";
    }
}
