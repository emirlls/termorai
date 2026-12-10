using FluentValidation;
using Termorai.Dtos.Documents;

namespace Termorai.Validations.Documents;

public class DocumentVersionUploadDtoValidator : AbstractValidator<DocumentVersionUploadDto>
{
    public DocumentVersionUploadDtoValidator()
    {
        RuleFor(x => x.File).NotNull();
        When(x => x.File is not null, () => RuleFor(x => x.File).SetValidator(new UploadedContractFileValidator()));
    }
}
