using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using REBOOT.Api.Security;
using REBOOT.Application.Challenges;

namespace REBOOT.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("AuthCookies")]
[Route("api/challenges")]
public sealed class ChallengesController(ChallengeService challenges, IConfiguration configuration) : ControllerBase
{
    [HttpPost("start")]
    public async Task<ActionResult<ChallengeResponse>> Start(CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration)) return StatusCode(StatusCodes.Status403Forbidden);
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await challenges.StartAsync(userId, cancellationToken);
        if (result == ChallengeStartResult.AssessmentRequired) return UnprocessableEntity(new { error = "Complete your lifestyle assessment before starting a challenge." });
        if (result == ChallengeStartResult.ActiveChallengeExists) return Conflict(new { error = "An active challenge already exists." });
        var response = await challenges.GetCurrentAsync(userId, cancellationToken);
        return response is null ? Problem(statusCode: 500) : CreatedAtAction(nameof(GetCurrent), response);
    }

    [HttpGet("current")]
    public async Task<ActionResult<ChallengeResponse>> GetCurrent(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var response = await challenges.GetCurrentAsync(userId, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpGet("current/today")]
    public async Task<ActionResult<ChallengeDayResponse>> GetToday(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var response = await challenges.GetTodayAsync(userId, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<ChallengeResponse>>> GetHistory(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await challenges.GetHistoryAsync(userId, cancellationToken));
    }

    [HttpPatch("tasks/{taskId:guid}/completion")]
    public async Task<ActionResult<ChallengeResponse>> SetCompletion(Guid taskId, TaskCompletionRequest request, CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration)) return StatusCode(StatusCodes.Status403Forbidden);
        if (request.IsCompleted is null) return BadRequest(new { error = "Specify whether the task is completed." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var (result, challenge) = await challenges.SetTaskCompletionAsync(userId, taskId, request.IsCompleted.Value, cancellationToken);
        return result switch
        {
            ChallengeTaskResult.Updated or ChallengeTaskResult.Unchanged => Ok(challenge),
            ChallengeTaskResult.NotFound => NotFound(),
            ChallengeTaskResult.FutureTask => UnprocessableEntity(new { error = "Future challenge tasks cannot be updated yet." }),
            ChallengeTaskResult.ChallengeCompleted => Conflict(new { error = "A completed challenge cannot be changed." }),
            _ => Problem(statusCode: 500)
        };
    }

    private bool TryGetUserId(out Guid userId)
    {
        var subject = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(subject, out userId);
    }
}
