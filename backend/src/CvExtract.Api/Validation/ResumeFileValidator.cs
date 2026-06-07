namespace CvExtract.Api.Validation;

/// <summary>Outcome of validating an uploaded CV file.</summary>
public readonly record struct FileValidationResult(bool IsValid, string? ErrorMessage)
{
    public static FileValidationResult Ok() => new(true, null);
    public static FileValidationResult Fail(string message) => new(false, message);
}

/// <summary>
/// Server-side validation of an uploaded CV. Pure and dependency-free so it can be unit tested
/// and reused. Accepts only <c>.pdf</c> and <c>.docx</c>, validated by extension and MIME type,
/// under a configurable size limit.
/// </summary>
public static class ResumeFileValidator
{
    public const long DefaultMaxBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly string[] AllowedExtensions = [".pdf", ".docx"];

    // Map each accepted extension to the content types we will accept for it. Some browsers send
    // a generic type, so octet-stream / empty is tolerated as long as the extension is valid.
    private static readonly Dictionary<string, HashSet<string>> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = new(StringComparer.OrdinalIgnoreCase)
        {
            "application/pdf",
            "application/octet-stream",
            "",
        },
        [".docx"] = new(StringComparer.OrdinalIgnoreCase)
        {
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "application/octet-stream",
            "",
        },
    };

    public static FileValidationResult Validate(
        string? fileName,
        string? contentType,
        long sizeInBytes,
        long maxBytes = DefaultMaxBytes)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return FileValidationResult.Fail("No file was provided.");
        }

        if (sizeInBytes <= 0)
        {
            return FileValidationResult.Fail("The uploaded file is empty.");
        }

        if (sizeInBytes > maxBytes)
        {
            var maxMb = maxBytes / (1024.0 * 1024.0);
            return FileValidationResult.Fail($"File exceeds the maximum size of {maxMb:0.#} MB.");
        }

        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrEmpty(extension) ||
            !AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return FileValidationResult.Fail("Only .pdf and .docx files are accepted.");
        }

        var normalizedExtension = extension.ToLowerInvariant();
        var normalizedContentType = (contentType ?? string.Empty).Split(';')[0].Trim();
        if (!AllowedContentTypes[normalizedExtension].Contains(normalizedContentType))
        {
            return FileValidationResult.Fail(
                $"The file's content type '{contentType}' does not match a {normalizedExtension} file.");
        }

        return FileValidationResult.Ok();
    }
}
