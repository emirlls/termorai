using System.Collections.Generic;

namespace Termorai.Dtos.Workspaces;

/// <param name="SupportedExtensions">Fixed by the platform (PDF, DOCX); shown for information.</param>
public record WorkspaceSettingsDto(
    int MaxUploadSizeInMegabytes,
    int ArchivedRetentionDays,
    int HardMaxUploadSizeInMegabytes,
    IReadOnlyList<string> SupportedExtensions
);
