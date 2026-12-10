using Termorai.Constants;
using Termorai.Dtos.Common;
using FluentValidation;

namespace Termorai.Validations.Common;

public abstract class PagedListInputValidator<TInput> : AbstractValidator<TInput>
    where TInput : PagedListInput
{
    protected PagedListInputValidator()
    {
        RuleFor(x => x.SkipCount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxResultCount).InclusiveBetween(1, PagingConstants.MaxPageSize);
    }
}
