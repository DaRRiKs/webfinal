using CarbonInventory.Api.Data;
using CarbonInventory.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarbonInventory.Api.Repositories;

public interface IActivityRepository
{
    Task<List<ActivityRecord>> GetAllAsync(int? periodId, CancellationToken ct);

    Task<ActivityRecord?> GetByIdAsync(int id, CancellationToken ct);

    Task AddAsync(ActivityRecord record, CancellationToken ct);

    Task UpdateAsync(ActivityRecord record, CancellationToken ct);

    Task DeleteAsync(ActivityRecord record, CancellationToken ct);
}

public class ActivityRepository(AppDbContext db) : IActivityRepository
{
    public Task<List<ActivityRecord>> GetAllAsync(int? periodId, CancellationToken ct) =>
        WithDetails()
            .AsNoTracking()
            .Where(r => periodId == null || r.ReportingPeriodId == periodId)
            .OrderBy(r => r.Id)
            .ToListAsync(ct);

    public Task<ActivityRecord?> GetByIdAsync(int id, CancellationToken ct) =>
        WithDetails().FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task AddAsync(ActivityRecord record, CancellationToken ct)
    {
        db.ActivityRecords.Add(record);
        await db.SaveChangesAsync(ct);
    }

    public Task UpdateAsync(ActivityRecord record, CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task DeleteAsync(ActivityRecord record, CancellationToken ct)
    {
        db.ActivityRecords.Remove(record);
        await db.SaveChangesAsync(ct);
    }

    private IQueryable<ActivityRecord> WithDetails() =>
        db.ActivityRecords
            .Include(r => r.Facility)
            .Include(r => r.EmissionFactor)
            .Include(r => r.ReportingPeriod);
}
