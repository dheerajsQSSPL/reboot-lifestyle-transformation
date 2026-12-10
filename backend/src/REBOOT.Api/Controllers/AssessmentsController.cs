using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using REBOOT.Api.Security;
using REBOOT.Application.Assessments;

namespace REBOOT.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("AuthCookies")]
[Route("api/assessments")]
public sealed class AssessmentsController(
    LifestyleAssessmentService assessments,
    IConfiguration configuration) : ControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType<LifestyleAssessmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LifestyleAssessmentResponse>> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var assessment = await assessments.GetLatestAsync(userId, cancellationToken);
        return assessment is null ? NotFound() : Ok(assessment);
    }

    [HttpPost]
    [ProducesResponseType<LifestyleAssessmentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LifestyleAssessmentResponse>> Create(
        LifestyleAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration))
            return StatusCode(StatusCodes.Status403Forbidden);

        var errors = LifestyleAssessmentValidator.Validate(request);
        if (errors.Count > 0)
            return ValidationProblem(new ValidationProblemDetails(
                errors.ToDictionary(pair => pair.Key, pair => pair.Value)));

        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var assessment = await assessments.CreateAsync(userId, request, cancellationToken);
        return assessment is null
            ? Conflict(new { error = "An initial assessment already exists. Use PUT to update it." })
            : CreatedAtAction(nameof(GetMine), assessment);
    }

    [HttpPut("me")]
    [ProducesResponseType<LifestyleAssessmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LifestyleAssessmentResponse>> UpdateMine(
        LifestyleAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!AllowedBrowserOrigin.IsValid(Request, configuration))
            return StatusCode(StatusCodes.Status403Forbidden);

        var errors = LifestyleAssessmentValidator.Validate(request);
        if (errors.Count > 0)
            return ValidationProblem(new ValidationProblemDetails(
                errors.ToDictionary(pair => pair.Key, pair => pair.Value)));

        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var assessment = await assessments.UpdateAsync(userId, request, cancellationToken);
        return assessment is null ? NotFound() : Ok(assessment);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var subject = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(subject, out userId);
    }
}
