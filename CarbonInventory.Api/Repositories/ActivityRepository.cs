using CarbonInventory.Api.Data;
using CarbonInventory.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarbonInventory.Api.Repositories;

public interface IActivityRepository
{
    Task<List<ActivityRecord>> GetAllAsync(int? periodId, CancellationToken ct);

    Task<(List<ActivityRecord> Records, int Total)> SearchAsync(
        int? periodId, int? facilityId, int? scope, int? page, int? pageSize, CancellationToken ct);

    Task<ActivityRecord?> GetByIdAsync(int id, CancellationToken ct);

    Task AddAsync(ActivityRecord record, CancellationToken ct);

    Task UpdateAsync(ActivityRecord record, CancellationToken ct);

    Task DeleteAsync(ActivityRecord record, CancellationToken ct);
}

public class ActivityRepository(AppDbContext db) : IActivityRepository
{
    public Task<List<ActivityRecord>> GetAllAsync(int? periodId, CancellationToken ct) =>
        Filtered(periodId, null, null).OrderBy(r => r.Id).ToListAsync(ct);

    public async Task<(List<ActivityRecord> Records, int Total)> SearchAsync(
        int? periodId, int? facilityId, int? scope, int? page, int? pageSize, CancellationToken ct)
    {
        var query = Filtered(periodId, facilityId, scope);
        var ordered = query.OrderBy(r => r.Id);

        if (page is null && pageSize is null)
        {
            var all = await ordered.ToListAsync(ct);
            return (all, all.Count);
        }

        var size = pageSize ?? 20;
        var offset = ((long)(page ?? 1) - 1) * size;
        var total = await query.CountAsync(ct);

        if (offset >= total)
        {
            return ([], total);
        }

        var records = await ordered.Skip((int)offset).Take(size).ToListAsync(ct);
        return (records, total);
    }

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

    private IQueryable<ActivityRecord> Filtered(int? periodId, int? facilityId, int? scope) =>
        WithDetails()
            .AsNoTracking()
            .Where(r => periodId == null || r.ReportingPeriodId == periodId)
            .Where(r => facilityId == null || r.FacilityId == facilityId)
            .Where(r => scope == null || r.EmissionFactor.Scope == scope);

    private IQueryable<ActivityRecord> WithDetails() =>
        db.ActivityRecords
            .Include(r => r.Facility)
            .Include(r => r.EmissionFactor)
            .Include(r => r.ReportingPeriod);
}
