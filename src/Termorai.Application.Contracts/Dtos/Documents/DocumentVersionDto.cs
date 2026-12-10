using System;

namespace Termorai.Dtos.Documents;

public record DocumentVersionDto(
    Guid Id,
    int VersionNumber,
    string FileName,
    string ContentType,
    long SizeInBytes,
    string Sha256,
    int? PageCount,
    string? Language,
    Guid UploadedByUserId,
    DateTime UploadedAt
);
