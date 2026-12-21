using CarbonInventory.Api.Data;
using CarbonInventory.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarbonInventory.Api.Repositories;

public interface IFacilityRepository
{
    Task<List<Facility>> GetAllAsync(CancellationToken ct);

    Task<Facility?> GetByIdAsync(int id, CancellationToken ct);

    Task<bool> NameExistsAsync(string name, int? exceptId, CancellationToken ct);

    Task<bool> IsUsedAsync(int id, CancellationToken ct);

    Task AddAsync(Facility facility, CancellationToken ct);

    Task UpdateAsync(Facility facility, CancellationToken ct);

    Task DeleteAsync(Facility facility, CancellationToken ct);
}

public class FacilityRepository(AppDbContext db) : IFacilityRepository
{
    public Task<List<Facility>> GetAllAsync(CancellationToken ct) =>
        db.Facilities.AsNoTracking().OrderBy(f => f.Name).ToListAsync(ct);

    public Task<Facility?> GetByIdAsync(int id, CancellationToken ct) =>
        db.Facilities.FirstOrDefaultAsync(f => f.Id == id, ct);

    public Task<bool> NameExistsAsync(string name, int? exceptId, CancellationToken ct) =>
        db.Facilities.AnyAsync(f => f.Name == name && f.Id != exceptId, ct);

    public Task<bool> IsUsedAsync(int id, CancellationToken ct) =>
        db.ActivityRecords.AnyAsync(r => r.FacilityId == id, ct);

    public async Task AddAsync(Facility facility, CancellationToken ct)
    {
        db.Facilities.Add(facility);
        await db.SaveChangesAsync(ct);
    }

    public Task UpdateAsync(Facility facility, CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task DeleteAsync(Facility facility, CancellationToken ct)
    {
        db.Facilities.Remove(facility);
        await db.SaveChangesAsync(ct);
    }
}
