using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Reviews;

namespace Termorai.Validations.Reviews;

public class ReviewTaskTransitionDtoValidator : AbstractValidator<ReviewTaskTransitionDto>
{
    public ReviewTaskTransitionDtoValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(ReviewConstants.NoteMaxLength);
    }
}
