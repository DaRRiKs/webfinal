using CarbonInventory.Api.Dtos;
using CarbonInventory.Api.Entities;
using CarbonInventory.Api.Exceptions;
using CarbonInventory.Api.Repositories;
using CarbonInventory.Api.Services;
using NSubstitute;

namespace CarbonInventory.Tests;

public class EmissionFactorServiceTests
{
    private readonly IEmissionFactorRepository _repository = Substitute.For<IEmissionFactorRepository>();
    private readonly EmissionFactorService _service;

    public EmissionFactorServiceTests()
    {
        _repository.GetByIdAsync(1, Arg.Any<CancellationToken>())
            .Returns(new EmissionFactor { Id = 1, Name = "Дизель", Unit = "л", KgCo2ePerUnit = 2.687m, Scope = 1 });
        _service = new EmissionFactorService(_repository);
    }

    [Fact]
    public async Task Create_DuplicateName_ThrowsConflict()
    {
        _repository.NameExistsAsync("Дизель", null, Arg.Any<CancellationToken>()).Returns(true);
        var request = new EmissionFactorRequest { Name = "Дизель", Unit = "л", KgCo2ePerUnit = 2.687m, Scope = 1 };

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(request, CancellationToken.None));
    }

    [Theory]
    [InlineData("л", 2)]
    [InlineData("кг", 1)]
    public async Task Update_UsedFactorRejectsScopeOrUnitChange(string unit, int scope)
    {
        _repository.IsUsedAsync(1, Arg.Any<CancellationToken>()).Returns(true);
        var request = new EmissionFactorRequest { Name = "Дизель", Unit = unit, KgCo2ePerUnit = 2.687m, Scope = scope };

        await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateAsync(1, request, CancellationToken.None));
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<EmissionFactor>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_UsedFactor_ThrowsConflict()
    {
        _repository.IsUsedAsync(1, Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteAsync(1, CancellationToken.None));
    }
}
