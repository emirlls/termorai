using System.Collections.Generic;
using System.Linq;
using Termorai.Dtos.Documents;
using Termorai.Dtos.Processing;
using Termorai.Entities.Documents;
using Termorai.Entities.Processing;
using Volo.Abp.DependencyInjection;

namespace Termorai.Profiles.Documents;

public class DocumentMapper : ITransientDependency
{
    public ContractDocumentDto ToDto(ContractDocument document)
    {
        return new ContractDocumentDto(
            document.Id,
            document.CollectionId,
            document.Title,
            document.Status,
            document.CurrentVersionId,
            document.VersionCount,
            document.Language,
            document.OwnerUserId,
            document.CreationTime,
            document.LastModificationTime,
            document.ArchivedAt,
            document.DepartmentId
        );
    }

    public DocumentVersionDto ToDto(DocumentVersion version)
    {
        return new DocumentVersionDto(
            version.Id,
            version.VersionNumber,
            version.FileName,
            version.ContentType,
            version.SizeInBytes,
            version.Sha256,
            version.PageCount,
            version.Language,
            version.UploadedByUserId,
            version.UploadedAt
        );
    }

    public ContractDocumentDetailDto ToDetailDto(ContractDocument document, IEnumerable<DocumentVersion> versions, DocumentProcessingRun? currentRun)
    {
        return new ContractDocumentDetailDto(
            ToDto(document),
            versions.OrderByDescending(v => v.VersionNumber).Select(ToDto).ToList(),
            currentRun is null ? null : ToDto(currentRun));
    }

    public ProcessingRunDto ToDto(DocumentProcessingRun run)
    {
        return new ProcessingRunDto(
            run.Id,
            run.DocumentVersionId,
            run.CorrelationId,
            run.PipelineVersion,
            run.Stage,
            run.IndexOnly,
            run.Status,
            run.AttemptCount,
            run.NextAttemptAt,
            run.StartedAt,
            run.CompletedAt,
            run.FailureCode,
            run.Warnings,
            run.ParserVersion,
            run.EmbeddingModel,
            run.ExtractionModel,
            run.ExtractionPromptVersion,
            run.ExtractionSchemaVersion,
            run.Attempts
                .OrderBy(a => a.StartedAt)
                .Select(a => new ProcessingStageAttemptDto(a.Stage, a.Attempt, a.StartedAt, a.FinishedAt, a.Succeeded, a.FailureCode))
                .ToList()
        );
    }
}
