using SkillSwap.Features.Reviews.DTOs;

namespace SkillSwap.Features.Reviews.Services;

public class ReviewService : IReviewService
{
    public IReadOnlyList<string> ValidateReview(CreateReviewDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var errors = new List<string>();

        ValidateScore(dto.Usefulness, "Usefulness", errors);
        ValidateScore(dto.Communication, "Communication", errors);
        ValidateScore(dto.Preparation, "Preparation", errors);
        ValidateScore(dto.ContentCoverage, "Content coverage", errors);

        if (string.IsNullOrWhiteSpace(dto.Comment))
            errors.Add("A review comment is required.");
        else if (dto.Comment.Length > 1000)
            errors.Add("The comment must not exceed 1000 characters.");

        return errors;
    }

    public decimal CalculateRating(CreateReviewDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (dto.Usefulness is < 1 or > 5 ||
            dto.Communication is < 1 or > 5 ||
            dto.Preparation is < 1 or > 5 ||
            dto.ContentCoverage is < 1 or > 5)
            throw new ArgumentException("All ratings must be between 1 and 5.", nameof(dto));

        return (dto.Usefulness + dto.Communication +
                dto.Preparation + dto.ContentCoverage) / 4m;
    }

    private static void ValidateScore(int score, string name, List<string> errors)
    {
        if (score < 1 || score > 5)
            errors.Add($"{name} must be between 1 and 5.");
    }
}
