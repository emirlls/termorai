using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Assistant;
using Termorai.Enums;

namespace Termorai.Validations.Assistant;

public class ConversationCreateDtoValidator : AbstractValidator<ConversationCreateDto>
{
    public ConversationCreateDtoValidator()
    {
        RuleFor(x => x.Scope).IsInEnum();
        RuleFor(x => x.DocumentId).NotEmpty().When(x => x.Scope == ConversationScope.Document);
        RuleFor(x => x.CollectionId).NotEmpty().When(x => x.Scope == ConversationScope.Collection);
        RuleFor(x => x.DocumentId).Null().When(x => x.Scope == ConversationScope.Workspace);
        RuleFor(x => x.CollectionId).Null().When(x => x.Scope == ConversationScope.Workspace);
        RuleFor(x => x.Question).NotEmpty().MaximumLength(ConversationConstants.QuestionMaxLength);
    }
}
