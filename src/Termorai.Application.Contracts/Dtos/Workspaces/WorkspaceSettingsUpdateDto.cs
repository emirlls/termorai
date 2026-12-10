namespace Termorai.Dtos.Workspaces;

public record WorkspaceSettingsUpdateDto(
    int MaxUploadSizeInMegabytes,
    int ArchivedRetentionDays
);
