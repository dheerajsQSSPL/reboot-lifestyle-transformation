using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using REBOOT.Application.Analytics;

namespace REBOOT.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("AuthCookies")]
public sealed class AnalyticsController(AnalyticsService analytics) : ControllerBase
{
    [HttpGet("/api/dashboard/summary")]
    public async Task<ActionResult<DashboardSummaryResponse>> GetDashboard(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await analytics.GetDashboardAsync(userId, cancellationToken));
    }

    [HttpGet("/api/analytics/overview")]
    public async Task<ActionResult<AnalyticsOverviewResponse>> GetOverview(
        [FromQuery] string? period = "7d", CancellationToken cancellationToken = default)
    {
        if (!AnalyticsService.TryParsePeriod(period, out _))
            return BadRequest(new { error = "Period must be 7d, 30d, or challenge." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var response = await analytics.GetOverviewAsync(userId, period, cancellationToken);
        return response is null ? BadRequest(new { error = "Period must be 7d, 30d, or challenge." }) : Ok(response);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var subject = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(subject, out userId);
    }
}
