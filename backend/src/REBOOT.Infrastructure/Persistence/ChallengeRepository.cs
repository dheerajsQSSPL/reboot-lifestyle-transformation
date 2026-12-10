using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using REBOOT.Application.Challenges;
using REBOOT.Domain.Challenges;

namespace REBOOT.Infrastructure.Persistence;

public sealed class ChallengeRepository(RebootDbContext dbContext) : IChallengeRepository
{
    private IQueryable<Challenge> CompleteChallenges => dbContext.Challenges
        .Include(challenge => challenge.Days).ThenInclude(day => day.Tasks);

    public Task<bool> HasActiveChallengeAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Challenges.AnyAsync(challenge => challenge.UserId == userId && challenge.Status == ChallengeStatus.Active, cancellationToken);

    public async Task<bool> TryAddAsync(Challenge challenge, CancellationToken cancellationToken)
    {
        if (await HasActiveChallengeAsync(challenge.UserId, cancellationToken)) return false;
        dbContext.Challenges.Add(challenge);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            dbContext.Entry(challenge).State = EntityState.Detached;
            return false;
        }
    }

    public Task<Challenge?> FindCurrentAsync(Guid userId, CancellationToken cancellationToken) =>
        CompleteChallenges.Where(challenge => challenge.UserId == userId)
            .OrderByDescending(challenge => challenge.CreatedAt).ThenByDescending(challenge => challenge.Id).FirstOrDefaultAsync(cancellationToken);

    public Task<Challenge?> FindByTaskAsync(Guid userId, Guid taskId, CancellationToken cancellationToken) =>
        CompleteChallenges.Where(challenge => challenge.UserId == userId && challenge.Days.Any(day => day.Tasks.Any(task => task.Id == taskId)))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Challenge>> FindHistoryAsync(Guid userId, CancellationToken cancellationToken) =>
        await CompleteChallenges.Where(challenge => challenge.UserId == userId)
            .OrderByDescending(challenge => challenge.CreatedAt).ThenByDescending(challenge => challenge.Id).ToListAsync(cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);
}
