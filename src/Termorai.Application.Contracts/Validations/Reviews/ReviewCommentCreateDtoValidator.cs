using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Reviews;

namespace Termorai.Validations.Reviews;

public class ReviewCommentCreateDtoValidator : AbstractValidator<ReviewCommentCreateDto>
{
    public ReviewCommentCreateDtoValidator()
    {
        RuleFor(x => x.Text).NotEmpty().MaximumLength(ReviewConstants.CommentMaxLength);
    }
}
