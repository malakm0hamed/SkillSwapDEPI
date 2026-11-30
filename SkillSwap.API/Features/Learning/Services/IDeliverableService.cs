using SkillSwap.Features.Learning.DTOs;

namespace SkillSwap.Features.Learning.Services;

public interface IDeliverableService
{
    IReadOnlyList<string> ValidateDeliverable(CreateDeliverableDto dto);
}
