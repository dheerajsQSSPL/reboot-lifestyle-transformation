using Microsoft.EntityFrameworkCore;
using REBOOT.Application.Coach;

namespace REBOOT.Infrastructure.Persistence;

public sealed class CoachConsentRepository(RebootDbContext dbContext) : ICoachConsentRepository
{
    public async Task<CoachConsentRecord?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.AsNoTracking().Where(candidate => candidate.Id == userId)
            .Select(candidate => new CoachConsentRecord(candidate.LifestyleCoachConsentGranted,
                candidate.LifestyleCoachConsentUpdatedAt, candidate.LifestyleCoachConsentPolicyVersion))
            .SingleOrDefaultAsync(cancellationToken);
        return user;
    }

    public async Task<CoachConsentRecord?> SetAsync(
        Guid userId, bool isGranted, DateTimeOffset updatedAt, string policyVersion, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null) return null;
        user.SetLifestyleCoachConsent(isGranted, updatedAt, policyVersion);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new CoachConsentRecord(user.LifestyleCoachConsentGranted, user.LifestyleCoachConsentUpdatedAt,
            user.LifestyleCoachConsentPolicyVersion);
    }
}
