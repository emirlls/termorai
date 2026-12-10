using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Reviews;

namespace Termorai.Validations.Reviews;

public class ReviewTaskCreateDtoValidator : AbstractValidator<ReviewTaskCreateDto>
{
    public ReviewTaskCreateDtoValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(ReviewConstants.TitleMaxLength);
    }
}
