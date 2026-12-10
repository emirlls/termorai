using FluentValidation;
using Termorai.Dtos.Reviews;
using Termorai.Validations.Common;

namespace Termorai.Validations.Reviews;

public class ReviewTaskListInputValidator : PagedListInputValidator<ReviewTaskListInput>
{
    public ReviewTaskListInputValidator()
    {
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
    }
}
