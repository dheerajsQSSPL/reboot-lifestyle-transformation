using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using REBOOT.Api.Security;
using REBOOT.Application.Coach;

namespace REBOOT.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("AuthCookies")]
[Route("api/coach")]
public sealed class CoachController(LifestyleCoachService coach, IConfiguration configuration) : ControllerBase
{
    [HttpGet("status")]
    public async Task<ActionResult<CoachStatusResponse>> GetStatus(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await coach.GetStatusAsync(userId, cancellationToken));
    }

    [HttpGet("consent")]
    public async Task<ActionResult<CoachConsentResponse>> GetConsent(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var consent = await coach.GetConsentAsync(userId, cancellationToken);
        return consent is null ? NotFound() : Ok(consent);
    }

    [HttpPut("consent")]
    public async Task<ActionResult<CoachConsentResponse>> SetConsent(CoachConsentRequest request, CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration)) return StatusCode(StatusCodes.Status403Forbidden);
        if (request.IsGranted is null) return BadRequest(new { error = "Specify whether personalized data sharing is enabled." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var consent = await coach.SetConsentAsync(userId, request.IsGranted.Value, cancellationToken);
        return consent is null ? NotFound() : Ok(consent);
    }

    [HttpPost("chat")]
    [RequestSizeLimit(8192)]
    [EnableRateLimiting("Coach")]
    public async Task<ActionResult<CoachReplyResponse>> Chat(CoachChatRequest request, CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration)) return StatusCode(StatusCodes.Status403Forbidden);
        var messageError = CoachMessageValidator.Validate(request.Message);
        if (messageError is not null) return BadRequest(new { error = messageError });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await coach.ChatAsync(userId, request.Message!.Trim(), cancellationToken));
    }

    [HttpGet("daily-suggestions")]
    [EnableRateLimiting("Coach")]
    public async Task<ActionResult<CoachReplyResponse>> GetDailySuggestions(CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration)) return StatusCode(StatusCodes.Status403Forbidden);
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await coach.GetDailySuggestionsAsync(userId, cancellationToken));
    }

    [HttpPost("progress-summary")]
    [RequestSizeLimit(2048)]
    [EnableRateLimiting("Coach")]
    public async Task<ActionResult<CoachReplyResponse>> GetProgressSummary(CoachProgressRequest request, CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration)) return StatusCode(StatusCodes.Status403Forbidden);
        if (request.Period is not ("7d" or "30d"))
            return BadRequest(new { error = "Period must be 7d or 30d." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var response = await coach.GetProgressSummaryAsync(userId, request.Period, cancellationToken);
        return response is null ? BadRequest(new { error = "Period must be 7d or 30d." }) : Ok(response);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var subject = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(subject, out userId);
    }
}
