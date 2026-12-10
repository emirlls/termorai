namespace Termorai.Enums;

public enum AuditAction
{
    CollectionCreated = 1,
    CollectionUpdated = 2,
    CollectionArchived = 3,
    CollectionAccessChanged = 4,
    DocumentUploaded = 10,
    DocumentVersionUploaded = 11,
    DocumentDownloaded = 12,
    DocumentArchived = 13,
    DocumentDeleted = 14,
    ProcessingRetried = 20,
    FieldConfirmed = 30,
    FieldCorrected = 31,
    FieldRejected = 32,
    FindingStatusChanged = 40,
    FindingAssigned = 41,
    RiskRuleChanged = 42,
    ReviewCreated = 50,
    ReviewStatusChanged = 51,
    ReviewAssigned = 52,
    VersionChangeReviewed = 53,
    MemberInvited = 60,
    MemberRoleChanged = 61,
    MemberDeactivated = 62,
    SettingsChanged = 63
}
