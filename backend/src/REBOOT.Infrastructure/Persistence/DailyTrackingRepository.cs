using Microsoft.EntityFrameworkCore;
using REBOOT.Application.Tracking;
using REBOOT.Domain.Tracking;

namespace REBOOT.Infrastructure.Persistence;

public sealed class DailyTrackingRepository(RebootDbContext dbContext) : IDailyTrackingRepository
{
    private IQueryable<DailyTracking> CompleteRecords => dbContext.DailyTrackings
        .AsSplitQuery()
        .Include(record => record.Activities)
        .Include(record => record.Habits);

    public Task<DailyTracking?> FindByDateAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        CompleteRecords.SingleOrDefaultAsync(record => record.UserId == userId && record.TrackingDate == date, cancellationToken);

    public async Task<DailyTracking> GetOrCreateAsync(Guid userId, DateOnly date, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var existing = await FindByDateAsync(userId, date, cancellationToken);
        if (existing is not null) return existing;

        var created = DailyTracking.Create(Guid.NewGuid(), userId, date, now);
        dbContext.DailyTrackings.Add(created);
        // Keep creation and the caller's first measurement/child mutation in one unit of work.
        // The unique (UserId, TrackingDate) index remains the race guard for concurrent requests.
        return created;
    }

    public async Task<IReadOnlyList<DailyTracking>> FindHistoryAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken) =>
        await CompleteRecords.Where(record => record.UserId == userId)
            .OrderByDescending(record => record.TrackingDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

    public void AddActivity(ActivityEntry activity) => dbContext.ActivityEntries.Add(activity);

    public void AddHabit(DailyHabitEntry habit) => dbContext.DailyHabitEntries.Add(habit);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);
}
