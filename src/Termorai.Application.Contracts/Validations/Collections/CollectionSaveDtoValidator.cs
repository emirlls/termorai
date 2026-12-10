using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Collections;

namespace Termorai.Validations.Collections;

public class CollectionSaveDtoValidator : AbstractValidator<CollectionSaveDto>
{
    public CollectionSaveDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(CollectionConstants.NameMaxLength);
        RuleFor(x => x.Description).MaximumLength(CollectionConstants.DescriptionMaxLength);
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Visibility).IsInEnum();
    }
}
