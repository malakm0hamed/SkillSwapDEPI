
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace SkillSwap.Features.Learning.DTOs;

public class CreateDeliverableDto
{
    [Url, MaxLength(500)]
    public string? Url { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    public IFormFile? File { get; set; }
}
