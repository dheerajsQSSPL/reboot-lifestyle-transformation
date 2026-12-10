using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using REBOOT.Api.Security;
using REBOOT.Application.Tracking;

namespace REBOOT.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("AuthCookies")]
[Route("api/tracking")]
public sealed class TrackingController(DailyTrackingService tracking, IConfiguration configuration) : ControllerBase
{
    [HttpGet("today")]
    public async Task<ActionResult<TrackingTodayResponse>> GetToday(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await tracking.GetTodayAsync(userId, cancellationToken));
    }

    [HttpPatch("today")]
    public async Task<ActionResult<DailyTrackingResponse>> UpdateToday(DailyTrackingPatchRequest request, CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration)) return StatusCode(StatusCodes.Status403Forbidden);
        var errors = TrackingValidator.ValidatePatch(request);
        if (errors.Count > 0) return ValidationProblem(new ValidationProblemDetails(errors.ToDictionary(pair => pair.Key, pair => pair.Value)));
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await tracking.UpdateTodayAsync(userId, request, cancellationToken));
    }

    [HttpGet("habits")]
    public ActionResult<IReadOnlyList<TrackingHabitOption>> GetHabits() => Ok(tracking.GetHabitCatalog());

    [HttpGet("history")]
    public async Task<ActionResult<TrackingHistoryResponse>> GetHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (page is < 1 or > 1000 || pageSize is < 1 or > 100)
            return BadRequest(new { error = "Page must be 1–1000 and pageSize must be 1–100." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await tracking.GetHistoryAsync(userId, page, pageSize, cancellationToken));
    }

    [HttpGet("{date}")]
    public async Task<ActionResult<DailyTrackingResponse>> GetDate(string date, CancellationToken cancellationToken)
    {
        if (!TryParseDate(date, out var trackingDate)) return BadRequest(new { error = "Date must use the yyyy-MM-dd UTC calendar format." });
        if (trackingDate > tracking.UtcToday()) return BadRequest(new { error = "Future tracking dates are not allowed." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var response = await tracking.GetDateAsync(userId, trackingDate, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPost("{date}/activities")]
    public async Task<ActionResult<DailyTrackingResponse>> AddActivity(string date, ActivityRequest request, CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration)) return StatusCode(StatusCodes.Status403Forbidden);
        if (!TryParseDate(date, out var trackingDate)) return BadRequest(new { error = "Date must use the yyyy-MM-dd UTC calendar format." });
        if (trackingDate > tracking.UtcToday()) return BadRequest(new { error = "Future tracking dates are not allowed." });
        var errors = TrackingValidator.ValidateActivity(request);
        if (errors.Count > 0) return ValidationProblem(new ValidationProblemDetails(errors.ToDictionary(pair => pair.Key, pair => pair.Value)));
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var response = await tracking.AddActivityAsync(userId, trackingDate, request, cancellationToken);
        return CreatedAtAction(nameof(GetDate), new { date = trackingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) }, response);
    }

    [HttpDelete("{date}/activities/{activityId:guid}")]
    public async Task<ActionResult<DailyTrackingResponse>> RemoveActivity(string date, Guid activityId, CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration)) return StatusCode(StatusCodes.Status403Forbidden);
        if (!TryParseDate(date, out var trackingDate)) return BadRequest(new { error = "Date must use the yyyy-MM-dd UTC calendar format." });
        if (trackingDate > tracking.UtcToday()) return BadRequest(new { error = "Future tracking dates are not allowed." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var response = await tracking.RemoveActivityAsync(userId, trackingDate, activityId, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPut("{date}/habits/{habitCode}")]
    public async Task<ActionResult<DailyTrackingResponse>> SetHabit(string date, string habitCode, HabitCompletionRequest request, CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration)) return StatusCode(StatusCodes.Status403Forbidden);
        if (!TryParseDate(date, out var trackingDate)) return BadRequest(new { error = "Date must use the yyyy-MM-dd UTC calendar format." });
        if (trackingDate > tracking.UtcToday()) return BadRequest(new { error = "Future tracking dates are not allowed." });
        var errors = TrackingValidator.ValidateHabit(habitCode, request);
        if (errors.Count > 0) return ValidationProblem(new ValidationProblemDetails(errors.ToDictionary(pair => pair.Key, pair => pair.Value)));
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await tracking.SetHabitAsync(userId, trackingDate, habitCode, request.IsCompleted!.Value, cancellationToken));
    }

    private static bool TryParseDate(string value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private bool TryGetUserId(out Guid userId)
    {
        var subject = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(subject, out userId);
    }
}
