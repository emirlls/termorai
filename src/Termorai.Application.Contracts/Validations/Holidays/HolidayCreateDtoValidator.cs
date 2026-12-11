using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Holidays;

namespace Termorai.Validations.Holidays;

public class HolidayCreateDtoValidator : AbstractValidator<HolidayCreateDto>
{
    public HolidayCreateDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(HolidayConstants.NameMaxLength);
        RuleFor(x => x.Date.Year).InclusiveBetween(HolidayConstants.MinYear, HolidayConstants.MaxYear);
    }
}
