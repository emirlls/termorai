using Termorai.Blobs;
using Shouldly;
using Xunit;

namespace Termorai.Blobs;

public class DocumentFileInspectorTests
{
    private readonly DocumentFileInspector _documentFileInspector = new();

    [Fact]
    public void Recognises_pdf_and_docx_by_content()
    {
        _documentFileInspector.Inspect(TestDocuments.Pdf).ShouldBe(DocumentFileInfo.Pdf);
        _documentFileInspector.Inspect(TestDocuments.Docx).ShouldBe(DocumentFileInfo.Docx);
    }

    [Fact]
    public void Rejects_other_archives_and_binaries()
    {
        _documentFileInspector.Inspect(TestDocuments.Zip).ShouldBeNull();
        _documentFileInspector.Inspect(TestDocuments.Executable).ShouldBeNull();
        _documentFileInspector.Inspect([]).ShouldBeNull();
    }

    [Theory]
    [InlineData("contract.pdf", ".pdf")]
    [InlineData("CV.PDF", ".pdf")]
    [InlineData("contract.docx", ".docx")]
    public void Supported_extensions_are_matched_case_insensitively(string fileName, string extension)
    {
        DocumentFileInfo.FromFileName(fileName).ShouldNotBeNull().Extension.ShouldBe(extension);
    }

    [Theory]
    [InlineData("contract.doc")]
    [InlineData("contract.pdf.exe")]
    [InlineData("contract")]
    [InlineData("")]
    public void Other_extensions_are_not_supported(string fileName)
    {
        DocumentFileInfo.FromFileName(fileName).ShouldBeNull();
    }
}
