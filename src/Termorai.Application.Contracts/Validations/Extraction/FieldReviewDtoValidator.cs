using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Extraction;
using Termorai.Enums;

namespace Termorai.Validations.Extraction;

public class FieldReviewDtoValidator : AbstractValidator<FieldReviewDto>
{
    public FieldReviewDtoValidator()
    {
        RuleFor(x => x.Action).IsInEnum();
        RuleFor(x => x.Value).NotEmpty().MaximumLength(ExtractionConstants.ValueMaxLength).When(x => x.Action == FieldReviewAction.Correct);
        RuleFor(x => x.Note).MaximumLength(ExtractionConstants.NoteMaxLength);
    }
}
