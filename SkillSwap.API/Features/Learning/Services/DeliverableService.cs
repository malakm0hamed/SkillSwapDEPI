using Microsoft.AspNetCore.Http;
using SkillSwap.Features.Learning.DTOs;

namespace SkillSwap.Features.Learning.Services;

public class DeliverableService : IDeliverableService
{
    private const long MaxFileSize = 10 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".docx", ".png", ".jpg", ".jpeg", ".txt", ".zip"
        };

    public IReadOnlyList<string> ValidateDeliverable(CreateDeliverableDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(dto.Url) && dto.File is null)
            errors.Add("Submit a file or a valid link.");

        if (!string.IsNullOrWhiteSpace(dto.Url))
            ValidateUrl(dto.Url.Trim(), errors);

        if (dto.Note?.Length > 500)
            errors.Add("Note must not exceed 500 characters.");

        if (dto.File is not null)
            ValidateFile(dto.File, errors);

        return errors;
    }

    private static void ValidateUrl(string url, List<string> errors)
    {
        if (url.Length > 500 ||
            !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
            string.IsNullOrWhiteSpace(uri.Host) ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            errors.Add("Enter a valid HTTP or HTTPS link of up to 500 characters.");
        }
    }

    private static void ValidateFile(IFormFile file, List<string> errors)
    {
        if (file.Length <= 0)
            errors.Add("The uploaded file is empty.");

        if (file.Length > MaxFileSize)
            errors.Add("File size must not exceed 10 MB.");

        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension))
            errors.Add("Unsupported file type.");
    }

    // Session-dependent operations will be implemented after integration:
    // SubmitDeliverableAsync: verify membership and session state before saving.
    // GetDeliverablesAsync: verify membership before reading.
    // File extension validation is preliminary, not a content/security scan.
}
