using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Collections;
using Termorai.Validations.Common;

namespace Termorai.Validations.Collections;

public class CollectionListInputValidator : PagedListInputValidator<CollectionListInput>
{
    public CollectionListInputValidator()
    {
        RuleFor(x => x.Filter).MaximumLength(CollectionConstants.NameMaxLength);
    }
}
