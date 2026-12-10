using System;
using System.IO;
using System.Linq;
using Termorai.Constants;
using FluentValidation;
using Volo.Abp.Content;

namespace Termorai.Validations.Documents;

/// <summary>
/// Rejects unsupported files before they are read: the extension must be a supported contract type and the declared
/// content type must match it. The content itself is checked again (signature, archive safety, workspace size limit)
/// when the file is processed.
/// </summary>
public class UploadedContractFileValidator : AbstractValidator<IRemoteStreamContent>
{
    public UploadedContractFileValidator()
    {
        RuleFor(x => x.FileName)
            .NotEmpty()
            .MaximumLength(ContractDocumentConstants.FileNameMaxLength)
            .Must(HasSupportedExtension)
            .WithMessage($"Only {string.Join(", ", ContractDocumentConstants.SupportedExtensions)} files are supported.");

        RuleFor(x => x.ContentType)
            .Must((file, contentType) => IsAcceptableContentType(file.FileName, contentType))
            .WithMessage("The content type does not match a supported contract file.");

        RuleFor(x => x.ContentLength)
            .InclusiveBetween(1, ContractDocumentConstants.HardMaxSizeInBytes)
            .When(x => x.ContentLength.HasValue)
            .WithMessage($"The file must be between 1 byte and {WorkspaceSettingsConstants.MaxUploadSizeInMegabytes} MB.");
    }

    private static bool HasSupportedExtension(string? fileName)
    {
        return GetExtension(fileName) is not null;
    }

    private static bool IsAcceptableContentType(string? fileName, string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType)
            || string.Equals(contentType, ContractDocumentConstants.GenericBinaryContentType, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return GetExtension(fileName) switch
        {
            ContractDocumentConstants.PdfExtension =>
                string.Equals(contentType, ContractDocumentConstants.PdfContentType, StringComparison.OrdinalIgnoreCase),
            ContractDocumentConstants.DocxExtension =>
                string.Equals(contentType, ContractDocumentConstants.DocxContentType, StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    private static string? GetExtension(string? fileName)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty);
        return ContractDocumentConstants.SupportedExtensions
            .FirstOrDefault(supported => string.Equals(supported, extension, StringComparison.OrdinalIgnoreCase));
    }
}
