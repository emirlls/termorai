using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Comparisons;

namespace Termorai.Validations.Comparisons;

public class ChangeReviewCreateDtoValidator : AbstractValidator<ChangeReviewCreateDto>
{
    public ChangeReviewCreateDtoValidator()
    {
        RuleFor(x => x.BaseVersionId).NotEmpty();
        RuleFor(x => x.TargetVersionId).NotEmpty().NotEqual(x => x.BaseVersionId);
        RuleFor(x => x.ChangeKey).NotEmpty().MaximumLength(ReviewConstants.ChangeKeyMaxLength);
        RuleFor(x => x.ChangeType).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(ReviewConstants.NoteMaxLength);
    }
}
