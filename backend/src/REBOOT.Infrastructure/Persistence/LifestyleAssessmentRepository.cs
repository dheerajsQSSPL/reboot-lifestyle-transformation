using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using REBOOT.Application.Assessments;
using REBOOT.Domain.Assessments;

namespace REBOOT.Infrastructure.Persistence;

public sealed class LifestyleAssessmentRepository(RebootDbContext dbContext) : ILifestyleAssessmentRepository
{
    public Task<LifestyleAssessment?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.LifestyleAssessments.SingleOrDefaultAsync(
            assessment => assessment.UserId == userId,
            cancellationToken);

    public async Task<bool> TryAddAsync(LifestyleAssessment assessment, CancellationToken cancellationToken)
    {
        if (await dbContext.LifestyleAssessments.AnyAsync(
                existing => existing.UserId == assessment.UserId,
                cancellationToken))
            return false;

        dbContext.LifestyleAssessments.Add(assessment);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            dbContext.Entry(assessment).State = EntityState.Detached;
            return false;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
