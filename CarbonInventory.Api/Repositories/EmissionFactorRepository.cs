using CarbonInventory.Api.Data;
using CarbonInventory.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarbonInventory.Api.Repositories;

public interface IEmissionFactorRepository
{
    Task<List<EmissionFactor>> GetAllAsync(CancellationToken ct);

    Task<EmissionFactor?> GetByIdAsync(int id, CancellationToken ct);

    Task<bool> NameExistsAsync(string name, int? exceptId, CancellationToken ct);

    Task<bool> IsUsedAsync(int id, CancellationToken ct);

    Task AddAsync(EmissionFactor factor, CancellationToken ct);

    Task UpdateAsync(EmissionFactor factor, CancellationToken ct);

    Task DeleteAsync(EmissionFactor factor, CancellationToken ct);
}

public class EmissionFactorRepository(AppDbContext db) : IEmissionFactorRepository
{
    public Task<List<EmissionFactor>> GetAllAsync(CancellationToken ct) =>
        db.EmissionFactors.AsNoTracking().OrderBy(f => f.Scope).ThenBy(f => f.Name).ToListAsync(ct);

    public Task<EmissionFactor?> GetByIdAsync(int id, CancellationToken ct) =>
        db.EmissionFactors.FirstOrDefaultAsync(f => f.Id == id, ct);

    public Task<bool> NameExistsAsync(string name, int? exceptId, CancellationToken ct) =>
        db.EmissionFactors.AnyAsync(f => f.Name == name && f.Id != exceptId, ct);

    public Task<bool> IsUsedAsync(int id, CancellationToken ct) =>
        db.ActivityRecords.AnyAsync(r => r.EmissionFactorId == id, ct);

    public async Task AddAsync(EmissionFactor factor, CancellationToken ct)
    {
        db.EmissionFactors.Add(factor);
        await db.SaveChangesAsync(ct);
    }

    public Task UpdateAsync(EmissionFactor factor, CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task DeleteAsync(EmissionFactor factor, CancellationToken ct)
    {
        db.EmissionFactors.Remove(factor);
        await db.SaveChangesAsync(ct);
    }
}
