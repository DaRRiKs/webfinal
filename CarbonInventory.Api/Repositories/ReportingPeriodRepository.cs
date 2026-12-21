using CarbonInventory.Api.Data;
using CarbonInventory.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarbonInventory.Api.Repositories;

public interface IReportingPeriodRepository
{
    Task<List<ReportingPeriod>> GetAllAsync(CancellationToken ct);

    Task<ReportingPeriod?> GetByIdAsync(int id, CancellationToken ct);

    Task<bool> ExistsAsync(int year, int quarter, CancellationToken ct);

    Task<bool> HasRecordsAsync(int id, CancellationToken ct);

    Task AddAsync(ReportingPeriod period, CancellationToken ct);

    Task UpdateAsync(ReportingPeriod period, CancellationToken ct);

    Task DeleteAsync(ReportingPeriod period, CancellationToken ct);
}

public class ReportingPeriodRepository(AppDbContext db) : IReportingPeriodRepository
{
    public Task<List<ReportingPeriod>> GetAllAsync(CancellationToken ct) =>
        db.ReportingPeriods.AsNoTracking().OrderBy(p => p.Year).ThenBy(p => p.Quarter).ToListAsync(ct);

    public Task<ReportingPeriod?> GetByIdAsync(int id, CancellationToken ct) =>
        db.ReportingPeriods.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> ExistsAsync(int year, int quarter, CancellationToken ct) =>
        db.ReportingPeriods.AnyAsync(p => p.Year == year && p.Quarter == quarter, ct);

    public Task<bool> HasRecordsAsync(int id, CancellationToken ct) =>
        db.ActivityRecords.AnyAsync(r => r.ReportingPeriodId == id, ct);

    public async Task AddAsync(ReportingPeriod period, CancellationToken ct)
    {
        db.ReportingPeriods.Add(period);
        await db.SaveChangesAsync(ct);
    }

    public Task UpdateAsync(ReportingPeriod period, CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task DeleteAsync(ReportingPeriod period, CancellationToken ct)
    {
        db.ReportingPeriods.Remove(period);
        await db.SaveChangesAsync(ct);
    }
}
