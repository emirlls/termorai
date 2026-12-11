using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Departments;

namespace Termorai.Validations.Departments;

public class DepartmentSaveDtoValidator : AbstractValidator<DepartmentSaveDto>
{
    public DepartmentSaveDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(DepartmentConstants.NameMaxLength);
        RuleFor(x => x.Description).MaximumLength(DepartmentConstants.DescriptionMaxLength);
    }
}
