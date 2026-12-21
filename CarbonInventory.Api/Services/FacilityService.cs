using CarbonInventory.Api.Dtos;
using CarbonInventory.Api.Entities;
using CarbonInventory.Api.Exceptions;
using CarbonInventory.Api.Repositories;

namespace CarbonInventory.Api.Services;

public interface IFacilityService
{
    Task<List<FacilityResponse>> GetAllAsync(CancellationToken ct);

    Task<FacilityResponse> GetByIdAsync(int id, CancellationToken ct);

    Task<FacilityResponse> CreateAsync(FacilityRequest request, CancellationToken ct);

    Task<FacilityResponse> UpdateAsync(int id, FacilityRequest request, CancellationToken ct);

    Task DeleteAsync(int id, CancellationToken ct);
}

public class FacilityService(IFacilityRepository repository) : IFacilityService
{
    public async Task<List<FacilityResponse>> GetAllAsync(CancellationToken ct) =>
        (await repository.GetAllAsync(ct)).Select(FacilityResponse.From).ToList();

    public async Task<FacilityResponse> GetByIdAsync(int id, CancellationToken ct) =>
        FacilityResponse.From(await FindAsync(id, ct));

    public async Task<FacilityResponse> CreateAsync(FacilityRequest request, CancellationToken ct)
    {
        await EnsureNameIsFreeAsync(request.Name, null, ct);

        var facility = new Facility { Name = request.Name, City = request.City };
        await repository.AddAsync(facility, ct);
        return FacilityResponse.From(facility);
    }

    public async Task<FacilityResponse> UpdateAsync(int id, FacilityRequest request, CancellationToken ct)
    {
        var facility = await FindAsync(id, ct);
        await EnsureNameIsFreeAsync(request.Name, id, ct);

        facility.Name = request.Name;
        facility.City = request.City;
        await repository.UpdateAsync(facility, ct);
        return FacilityResponse.From(facility);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var facility = await FindAsync(id, ct);

        if (await repository.IsUsedAsync(id, ct))
        {
            throw new ConflictException($"Объект «{facility.Name}» используется в записях и не может быть удалён");
        }

        await repository.DeleteAsync(facility, ct);
    }

    private async Task<Facility> FindAsync(int id, CancellationToken ct) =>
        await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Объект учёта {id} не найден");

    private async Task EnsureNameIsFreeAsync(string name, int? exceptId, CancellationToken ct)
    {
        if (await repository.NameExistsAsync(name, exceptId, ct))
        {
            throw new ConflictException($"Объект с названием «{name}» уже существует");
        }
    }
}
