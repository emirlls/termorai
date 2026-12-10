using System.IO;
using System.Threading.Tasks;
using Termorai.Blobs;
using Termorai.Constants;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Termorai.Blobs;

public class DocumentUploadProcessorTests
{
    private const long MaxSize = 20L * 1024 * 1024;

    private readonly DocumentUploadProcessor _documentUploadProcessor = new(new DocumentFileInspector());

    private Task<Models.Documents.ProcessedDocument> ProcessAsync(string? fileName, byte[] content)
    {
        return _documentUploadProcessor.ProcessAsync(fileName, new MemoryStream(content), MaxSize);
    }

    [Fact]
    public async Task A_valid_contract_is_accepted_with_its_hash_and_real_type()
    {
        var processed = await ProcessAsync("../../contract.docx", TestDocuments.Docx);

        processed.FileName.ShouldBe("contract.docx");
        processed.Info.ShouldBe(DocumentFileInfo.Docx);
        processed.Sha256.Length.ShouldBe(ContractDocumentConstants.Sha256Length);
    }

    [Theory]
    [InlineData("contract.txt")]
    [InlineData("contract.doc")]
    [InlineData("contract.pdf.exe")]
    public async Task Unsupported_extensions_are_rejected(string fileName)
    {
        var exception = await Should.ThrowAsync<BusinessException>(ProcessAsync(fileName, TestDocuments.Pdf));

        exception.Code.ShouldBe(ExceptionCodes.Document.UnsupportedFormat);
    }

    [Fact]
    public async Task Content_that_does_not_match_the_extension_is_rejected()
    {
        var renamedZip = await Should.ThrowAsync<BusinessException>(ProcessAsync("contract.docx", TestDocuments.Zip));
        var renamedExecutable = await Should.ThrowAsync<BusinessException>(ProcessAsync("contract.pdf", TestDocuments.Executable));
        var docxAsPdf = await Should.ThrowAsync<BusinessException>(ProcessAsync("contract.pdf", TestDocuments.Docx));

        renamedZip.Code.ShouldBe(ExceptionCodes.Document.UnsupportedFormat);
        renamedExecutable.Code.ShouldBe(ExceptionCodes.Document.UnsupportedFormat);
        docxAsPdf.Code.ShouldBe(ExceptionCodes.Document.UnsupportedFormat);
    }

    [Fact]
    public async Task Empty_and_oversized_files_are_rejected()
    {
        var empty = await Should.ThrowAsync<BusinessException>(ProcessAsync("contract.pdf", []));
        var oversized = new byte[MaxSize + 1];
        TestDocuments.Pdf.CopyTo(oversized, 0);
        var tooLarge = await Should.ThrowAsync<BusinessException>(ProcessAsync("contract.pdf", oversized));

        empty.Code.ShouldBe(ExceptionCodes.Document.Empty);
        tooLarge.Code.ShouldBe(ExceptionCodes.Document.TooLarge);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("folder/")]
    public async Task Missing_file_names_are_rejected(string? fileName)
    {
        var exception = await Should.ThrowAsync<BusinessException>(ProcessAsync(fileName, TestDocuments.Pdf));

        exception.Code.ShouldBe(ExceptionCodes.Document.InvalidFileName);
    }
}
