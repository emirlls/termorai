using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Administration;

namespace Termorai.Validations.Administration;

public class AiUsageMetricsInputValidator : AbstractValidator<AiUsageMetricsInput>
{
    public AiUsageMetricsInputValidator()
    {
        RuleFor(x => x.Days).InclusiveBetween(1, AiUsageConstants.MetricsMaxDays).When(x => x.Days.HasValue);
    }
}
