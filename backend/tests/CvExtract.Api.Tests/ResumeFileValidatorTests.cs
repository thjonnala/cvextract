using CvExtract.Api.Validation;
using Xunit;

namespace CvExtract.Api.Tests;

public class ResumeFileValidatorTests
{
    private const string PdfType = "application/pdf";
    private const string DocxType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    [Theory]
    [InlineData("resume.pdf", PdfType)]
    [InlineData("Resume.PDF", PdfType)]
    [InlineData("cv.docx", DocxType)]
    [InlineData("cv.DOCX", DocxType)]
    public void Validate_AcceptsPdfAndDocx(string fileName, string contentType)
    {
        var result = ResumeFileValidator.Validate(fileName, contentType, sizeInBytes: 1024);

        Assert.True(result.IsValid);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void Validate_AcceptsOctetStreamWhenExtensionMatches()
    {
        // Some browsers send a generic content type; the extension still guards it.
        var result = ResumeFileValidator.Validate("resume.pdf", "application/octet-stream", 1024);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("resume.txt", "text/plain")]
    [InlineData("malware.exe", "application/octet-stream")]
    [InlineData("image.png", "image/png")]
    [InlineData("noextension", "application/pdf")]
    public void Validate_RejectsDisallowedExtensions(string fileName, string contentType)
    {
        var result = ResumeFileValidator.Validate(fileName, contentType, 1024);

        Assert.False(result.IsValid);
        Assert.Contains(".pdf", result.ErrorMessage);
    }

    [Fact]
    public void Validate_RejectsMimeThatDoesNotMatchExtension()
    {
        // .pdf extension but an obviously wrong, non-generic content type.
        var result = ResumeFileValidator.Validate("resume.pdf", "image/png", 1024);

        Assert.False(result.IsValid);
        Assert.Contains("content type", result.ErrorMessage);
    }

    [Fact]
    public void Validate_RejectsEmptyFile()
    {
        var result = ResumeFileValidator.Validate("resume.pdf", PdfType, sizeInBytes: 0);

        Assert.False(result.IsValid);
        Assert.Contains("empty", result.ErrorMessage);
    }

    [Fact]
    public void Validate_RejectsOversizeFile()
    {
        var result = ResumeFileValidator.Validate(
            "resume.pdf", PdfType, sizeInBytes: 11 * 1024 * 1024, maxBytes: 10 * 1024 * 1024);

        Assert.False(result.IsValid);
        Assert.Contains("maximum size", result.ErrorMessage);
    }

    [Fact]
    public void Validate_RejectsMissingFileName()
    {
        var result = ResumeFileValidator.Validate(null, PdfType, 1024);

        Assert.False(result.IsValid);
    }
}
