using CarbonInventory.Api.Dtos;
using CarbonInventory.Api.Entities;
using CarbonInventory.Api.Exceptions;
using CarbonInventory.Api.Repositories;

namespace CarbonInventory.Api.Services;

public interface IEmissionFactorService
{
    Task<List<EmissionFactorResponse>> GetAllAsync(CancellationToken ct);

    Task<EmissionFactorResponse> GetByIdAsync(int id, CancellationToken ct);

    Task<EmissionFactorResponse> CreateAsync(EmissionFactorRequest request, CancellationToken ct);

    Task<EmissionFactorResponse> UpdateAsync(int id, EmissionFactorRequest request, CancellationToken ct);

    Task DeleteAsync(int id, CancellationToken ct);
}

public class EmissionFactorService(IEmissionFactorRepository repository) : IEmissionFactorService
{
    public async Task<List<EmissionFactorResponse>> GetAllAsync(CancellationToken ct) =>
        (await repository.GetAllAsync(ct)).Select(EmissionFactorResponse.From).ToList();

    public async Task<EmissionFactorResponse> GetByIdAsync(int id, CancellationToken ct) =>
        EmissionFactorResponse.From(await FindAsync(id, ct));

    public async Task<EmissionFactorResponse> CreateAsync(EmissionFactorRequest request, CancellationToken ct)
    {
        await EnsureNameIsFreeAsync(request.Name, null, ct);

        var factor = new EmissionFactor();
        Apply(factor, request);
        await repository.AddAsync(factor, ct);
        return EmissionFactorResponse.From(factor);
    }

    public async Task<EmissionFactorResponse> UpdateAsync(int id, EmissionFactorRequest request, CancellationToken ct)
    {
        var factor = await FindAsync(id, ct);
        if ((factor.Scope != request.Scope || factor.Unit != request.Unit) && await repository.IsUsedAsync(id, ct))
        {
            throw new ConflictException($"Нельзя изменить Scope или единицу измерения используемого коэффициента «{factor.Name}»");
        }

        await EnsureNameIsFreeAsync(request.Name, id, ct);

        Apply(factor, request);
        await repository.UpdateAsync(factor, ct);
        return EmissionFactorResponse.From(factor);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var factor = await FindAsync(id, ct);

        if (await repository.IsUsedAsync(id, ct))
        {
            throw new ConflictException($"Коэффициент «{factor.Name}» используется в записях и не может быть удалён");
        }

        await repository.DeleteAsync(factor, ct);
    }

    private static void Apply(EmissionFactor factor, EmissionFactorRequest request)
    {
        factor.Name = request.Name;
        factor.Unit = request.Unit;
        factor.KgCo2ePerUnit = request.KgCo2ePerUnit;
        factor.Scope = request.Scope;

        if (request.Source is not null)
        {
            var source = request.Source.Trim();
            factor.Source = source.Length == 0 ? null : source;
        }
    }

    private async Task<EmissionFactor> FindAsync(int id, CancellationToken ct) =>
        await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Коэффициент выбросов {id} не найден");

    private async Task EnsureNameIsFreeAsync(string name, int? exceptId, CancellationToken ct)
    {
        if (await repository.NameExistsAsync(name, exceptId, ct))
        {
            throw new ConflictException($"Коэффициент с названием «{name}» уже существует");
        }
    }
}
