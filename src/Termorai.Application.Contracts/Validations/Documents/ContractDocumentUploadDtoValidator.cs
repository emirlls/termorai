using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Documents;

namespace Termorai.Validations.Documents;

public class ContractDocumentUploadDtoValidator : AbstractValidator<ContractDocumentUploadDto>
{
    public ContractDocumentUploadDtoValidator()
    {
        RuleFor(x => x.CollectionId).NotEmpty();
        RuleFor(x => x.Title).MaximumLength(ContractDocumentConstants.TitleMaxLength);
        RuleFor(x => x.File).NotNull();
        When(x => x.File is not null, () => RuleFor(x => x.File).SetValidator(new UploadedContractFileValidator()));
    }
}
