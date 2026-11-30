using SkillSwap.Features.Reviews.DTOs;

namespace SkillSwap.Features.Reviews.Services;

public interface IReviewService
{
    IReadOnlyList<string> ValidateReview(CreateReviewDto dto);
    decimal CalculateRating(CreateReviewDto dto);
}
