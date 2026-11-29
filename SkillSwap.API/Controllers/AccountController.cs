using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkillSwap.Shared.Stubs;

namespace SkillSwap.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AccountController : ControllerBase
{
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IAntiforgery _antiforgery;

    public AccountController(
        SignInManager<ApplicationUser> signIn,
        UserManager<ApplicationUser> users,
        IAntiforgery antiforgery)
    {
        _signIn = signIn;
        _users = users;
        _antiforgery = antiforgery;
    }

    [AllowAnonymous]
    [HttpGet("csrf")]
    [Microsoft.AspNetCore.Http.EndpointSummary("Get an anti-forgery token")]
    [ProducesResponseType<CsrfTokenResponse>(StatusCodes.Status200OK)]
    public ActionResult<CsrfTokenResponse> GetCsrfToken(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Response.Headers.CacheControl = "no-store";
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new CsrfTokenResponse(tokens.RequestToken!));
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [Microsoft.AspNetCore.Http.EndpointSummary("Sign in with an email and password")]
    [ProducesResponseType<AuthUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthUserResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await _users.FindByEmailAsync(request.Email);
        if (user is null)
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Invalid credentials.",
                Detail = "The email or password is incorrect."
            });

        var result = await _signIn.PasswordSignInAsync(
            user, request.Password, isPersistent: true, lockoutOnFailure: false);
        if (!result.Succeeded)
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Invalid credentials.",
                Detail = "The email or password is incorrect."
            });

        return Ok(new AuthUserResponse(user.Email ?? string.Empty, user.FullName));
    }

    [AllowAnonymous]
    [HttpGet("me")]
    [Microsoft.AspNetCore.Http.EndpointSummary("Get the current account")]
    [ProducesResponseType<AuthUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<AuthUserResponse>> Me(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (User.Identity?.IsAuthenticated != true)
            return NoContent();

        var user = await _users.GetUserAsync(User);
        if (user is null)
            return Unauthorized();

        return Ok(new AuthUserResponse(user.Email ?? string.Empty, user.FullName));
    }

    [Authorize]
    [HttpPost("logout")]
    [Microsoft.AspNetCore.Http.EndpointSummary("Sign out the current account")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _signIn.SignOutAsync();
        return NoContent();
    }
}

/// <summary>Credentials used to create an authenticated session.</summary>
public sealed record LoginRequest
{
    [Required, EmailAddress]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }
}

/// <summary>Anti-forgery request token required for state-changing API calls.</summary>
public sealed record CsrfTokenResponse(string RequestToken);

/// <summary>Public identity information for the authenticated account.</summary>
public sealed record AuthUserResponse(string Email, string FullName);
