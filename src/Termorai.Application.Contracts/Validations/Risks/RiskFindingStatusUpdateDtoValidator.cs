using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Risks;

namespace Termorai.Validations.Risks;

public class RiskFindingStatusUpdateDtoValidator : AbstractValidator<RiskFindingStatusUpdateDto>
{
    public RiskFindingStatusUpdateDtoValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Comment).MaximumLength(RiskConstants.CommentMaxLength);
    }
}
