using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Entities.Documents;
using Termorai.Entities.Extraction;
using Termorai.Entities.Processing;
using Termorai.Extraction;
using Termorai.Models.Extraction;
using Termorai.Repositories.Extraction;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Termorai.Managers.Extraction;

/// <summary>
/// Stores a field extraction of a version. Every catalog field gets a row (missing ones as "not found"); values that
/// do not validate for their type are dropped rather than guessed; human decisions are never overwritten. Evidence is
/// linked to a chunk of the same version only.
/// </summary>
public class ExtractionManager : DomainService
{
    private readonly IExtractedFieldRepository _extractedFieldRepository;
    private readonly IExtractedClauseRepository _extractedClauseRepository;

    public ExtractionManager(IExtractedFieldRepository extractedFieldRepository, IExtractedClauseRepository extractedClauseRepository)
    {
        _extractedFieldRepository = extractedFieldRepository;
        _extractedClauseRepository = extractedClauseRepository;
    }

    public async Task<List<ExtractedField>> ApplyAsync(
        DocumentVersion version,
        IReadOnlyList<DocumentChunk> chunks,
        ContractExtractionResult result,
        CancellationToken cancellationToken = default
    )
    {
        var tenantId = version.TenantId ?? throw new BusinessException(ExceptionCodes.Workspace.TenantRequired);
        var now = Clock.Now;
        var chunkIds = chunks.ToDictionary(chunk => chunk.ChunkIndex, chunk => chunk.Id);
        var values = result.Fields
            .GroupBy(field => field.Key, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        var existing = (await _extractedFieldRepository.GetListByVersionAsync(version.Id, cancellationToken))
            .ToDictionary(field => field.FieldKey, StringComparer.Ordinal);
        var fields = new List<ExtractedField>();

        foreach (var definition in ContractFieldCatalog.Fields)
        {
            var isNew = !existing.TryGetValue(definition.Key, out var field);
            field ??= new ExtractedField(GuidGenerator.Create(), tenantId, version.DocumentId, version.Id, definition.Key, definition.ValueType);

            values.TryGetValue(definition.Key, out var value);
            var normalized = value is not null && FieldValueNormalizer.TryNormalize(definition.ValueType, value.Value, out var normal)
                ? normal
                : null;
            var chunkId = value?.ChunkIndex is { } index && chunkIds.TryGetValue(index, out var id) ? id : (Guid?)null;

            field.ApplyAiResult(
                normalized,
                normalized is null ? null : value!.Evidence,
                normalized is null ? null : value!.PageNumber,
                normalized is null ? null : chunkId,
                value?.Quality,
                result.Model,
                result.PromptVersion,
                result.SchemaVersion,
                now);

            if (isNew)
            {
                await _extractedFieldRepository.InsertAsync(field, cancellationToken: cancellationToken);
            }
            else
            {
                await _extractedFieldRepository.UpdateAsync(field, cancellationToken: cancellationToken);
            }

            fields.Add(field);
        }

        await _extractedClauseRepository.DeleteByVersionAsync(version.Id, cancellationToken);
        var clauses = result.Clauses
            .Where(clause => !string.IsNullOrWhiteSpace(clause.Excerpt))
            .Take(ExtractionConstants.MaxClausesPerVersion)
            .Select(clause => new ExtractedClause(
                GuidGenerator.Create(),
                tenantId,
                version.DocumentId,
                version.Id,
                clause.ClauseType,
                clause.Heading,
                clause.Excerpt,
                clause.PageNumber,
                clause.ChunkIndex is { } index && chunkIds.TryGetValue(index, out var id) ? id : null,
                clause.Quality))
            .ToList();
        await _extractedClauseRepository.InsertManyAsync(clauses, autoSave: true, cancellationToken);

        return fields;
    }
}
