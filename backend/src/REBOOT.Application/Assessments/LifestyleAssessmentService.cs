using REBOOT.Domain.Assessments;

namespace REBOOT.Application.Assessments;

public sealed class LifestyleAssessmentService(
    ILifestyleAssessmentRepository repository,
    TimeProvider timeProvider)
{
    public async Task<LifestyleAssessmentResponse?> GetLatestAsync(Guid userId, CancellationToken cancellationToken)
    {
        var assessment = await repository.FindByUserIdAsync(userId, cancellationToken);
        return assessment is null ? null : LifestyleAssessmentResponse.From(assessment);
    }

    public async Task<LifestyleAssessmentResponse?> CreateAsync(
        Guid userId,
        LifestyleAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        var assessment = LifestyleAssessment.Create(userId, request.ToAnswers(), timeProvider.GetUtcNow());
        return await repository.TryAddAsync(assessment, cancellationToken)
            ? LifestyleAssessmentResponse.From(assessment)
            : null;
    }

    public async Task<LifestyleAssessmentResponse?> UpdateAsync(
        Guid userId,
        LifestyleAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        var assessment = await repository.FindByUserIdAsync(userId, cancellationToken);
        if (assessment is null)
            return null;

        assessment.Update(request.ToAnswers(), timeProvider.GetUtcNow());
        await repository.SaveChangesAsync(cancellationToken);
        return LifestyleAssessmentResponse.From(assessment);
    }
}
