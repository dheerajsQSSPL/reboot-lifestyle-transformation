using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using REBOOT.Application.Authentication;
using REBOOT.Api.Security;

namespace REBOOT.Api.Controllers;

[ApiController]
[EnableCors("AuthCookies")]
[Route("api/auth")]
public sealed class AuthController(AuthenticationService authentication, IConfiguration configuration) : ControllerBase
{
    private const string CookieName = "reboot_auth";

    [HttpPost("register")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var result = await authentication.RegisterAsync(
            request.FullName, request.Email, request.Password, cancellationToken);
        if (result is null)
        {
            return Conflict(new { error = "An account with this email could not be created." });
        }

        SetAuthenticationCookie(result.Token);
        Response.Headers.CacheControl = "no-store";
        return Created("/api/auth/me", UserResponse.From(result.User));
    }

    [HttpPost("login")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var result = await authentication.LoginAsync(request.Email, request.Password, cancellationToken);
        if (result is null)
        {
            return Unauthorized(new { error = "Email or password is incorrect." });
        }

        SetAuthenticationCookie(result.Token);
        Response.Headers.CacheControl = "no-store";
        return Ok(UserResponse.From(result.User));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public IActionResult Logout()
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        Response.Cookies.Delete(CookieName, CookieOptions(DateTimeOffset.UtcNow.AddDays(-1)));
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> Me(CancellationToken cancellationToken)
    {
        var subject = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(subject, out var userId))
        {
            return Unauthorized();
        }

        var user = await authentication.GetCurrentUserAsync(userId, cancellationToken);
        return user is null ? Unauthorized() : Ok(UserResponse.From(user));
    }

    private void SetAuthenticationCookie(TokenResult token)
    {
        Response.Cookies.Append(CookieName, token.Value, CookieOptions(token.ExpiresAtUtc));
        Response.Headers.CacheControl = "no-store";
    }

    private static CookieOptions CookieOptions(DateTimeOffset expiresAt) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/api",
        Expires = expiresAt
    };

    public sealed class RegisterRequest
    {
        [Required, StringLength(100, MinimumLength = 2)]
        public string FullName { get; init; } = string.Empty;

        [Required, EmailAddress, StringLength(254)]
        public string Email { get; init; } = string.Empty;

        [Required, MinLength(12), MaxLength(128)]
        public string Password { get; init; } = string.Empty;
    }

    public sealed class LoginRequest
    {
        [Required, EmailAddress, StringLength(254)]
        public string Email { get; init; } = string.Empty;

        [Required, MinLength(1), MaxLength(128)]
        public string Password { get; init; } = string.Empty;
    }

    public sealed record UserResponse(Guid Id, string FullName, string Email)
    {
        public static UserResponse From(AuthenticatedUser user) => new(user.Id, user.FullName, user.Email);
    }
}
