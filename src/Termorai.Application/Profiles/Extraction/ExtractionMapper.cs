using Termorai.Dtos.Extraction;
using Termorai.Entities.Extraction;
using Volo.Abp.DependencyInjection;

namespace Termorai.Profiles.Extraction;

public class ExtractionMapper : ITransientDependency
{
    public ExtractedFieldDto ToDto(ExtractedField field)
    {
        return new ExtractedFieldDto(
            field.Id,
            field.FieldKey,
            field.ValueType,
            field.AiValue,
            field.AiEvidence,
            field.PageNumber,
            field.ChunkId,
            field.Quality,
            field.Model,
            field.PromptVersion,
            field.SchemaVersion,
            field.ReviewStatus,
            field.HumanValue,
            field.EffectiveValue,
            field.ReviewNote,
            field.ReviewedByUserId,
            field.ReviewedAt,
            field.AiChangedSinceReview
        );
    }

    public ExtractedClauseDto ToDto(ExtractedClause clause)
    {
        return new ExtractedClauseDto(clause.Id, clause.ClauseType, clause.Heading, clause.Excerpt, clause.PageNumber, clause.ChunkId, clause.Quality);
    }
}
