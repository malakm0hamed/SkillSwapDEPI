using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkillSwap.Shared.Stubs;

namespace SkillSwap.Controllers;

[ApiController]
[Route("api/dev")]
public sealed class DevController : ControllerBase
{
    private static readonly DemoUserEntry[] DemoUsers =
    [
        new("sara.ali@demo.com", "Sara Ali", "Full-Stack Developer"),
        new("omar.khaled@demo.com", "Omar Khaled", "UI/UX Designer"),
        new("nour.hassan@demo.com", "Nour Hassan", "Data Scientist"),
        new("ahmed.mohamed@demo.com", "Ahmed Mohamed", "Frontend Developer"),
        new("layla.ibrahim@demo.com", "Layla Ibrahim", "DevOps Engineer"),
        new("karim.farouk@demo.com", "Karim Farouk", "Business Analyst"),
        new("mona.samy@demo.com", "Mona Samy", "Marketing Specialist"),
        new("youssef.tarek@demo.com", "Youssef Tarek", "Creative Director"),
        new("dina.ramadan@demo.com", "Dina Ramadan", "Language Teacher"),
        new("hany.fouad@demo.com", "Hany Fouad", "Music Educator")
    ];

    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IWebHostEnvironment _environment;

    public DevController(
        SignInManager<ApplicationUser> signIn,
        UserManager<ApplicationUser> users,
        IWebHostEnvironment environment)
    {
        _signIn = signIn;
        _users = users;
        _environment = environment;
    }

    [HttpGet("users")]
    [Microsoft.AspNetCore.Http.EndpointSummary("List development demo accounts")]
    [ProducesResponseType<IReadOnlyList<DemoUserEntry>>(StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<DemoUserEntry>> GetUsers(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_environment.IsDevelopment())
            return NotFound();

        return Ok(DemoUsers);
    }

    [HttpPost("login")]
    [Microsoft.AspNetCore.Http.EndpointSummary("Sign in as a development demo account")]
    [ProducesResponseType<AuthUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuthUserResponse>> LoginAs(
        DevLoginRequest request,
        CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
            return NotFound();

        cancellationToken.ThrowIfCancellationRequested();
        var user = await _users.FindByEmailAsync(request.Email);
        if (user is null)
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Demo user not found.",
                Detail = "Run the API in Development to seed demo users."
            });

        await _signIn.SignOutAsync();
        await _signIn.SignInAsync(user, isPersistent: true);
        return Ok(new AuthUserResponse(user.Email ?? string.Empty, user.FullName));
    }
}

/// <summary>One development-only account available for quick login.</summary>
public sealed record DemoUserEntry(string Email, string DisplayName, string Specialty);

/// <summary>Identifies a development account to sign in as.</summary>
public sealed record DevLoginRequest
{
    [Required, EmailAddress]
    public required string Email { get; init; }
}
