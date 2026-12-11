using System;

namespace Termorai.Dtos.Obligations;

public record ObligationEvidenceDto(Guid Id, string FileName, string ContentType, long Size, Guid UploadedByUserId, DateTime CreationTime);
