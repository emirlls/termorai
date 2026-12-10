using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Assistant;

namespace Termorai.Validations.Assistant;

public class QuestionDtoValidator : AbstractValidator<QuestionDto>
{
    public QuestionDtoValidator()
    {
        RuleFor(x => x.Question).NotEmpty().MaximumLength(ConversationConstants.QuestionMaxLength);
    }
}
