using CarbonInventory.Api.Dtos;
using CarbonInventory.Api.Entities;
using CarbonInventory.Api.Exceptions;
using CarbonInventory.Api.Repositories;
using CarbonInventory.Api.Services;
using NSubstitute;

namespace CarbonInventory.Tests;

public class FacilityServiceTests
{
    private readonly IFacilityRepository _repository = Substitute.For<IFacilityRepository>();
    private readonly Facility _facility = new() { Id = 1, Name = "Завод", City = "Павлодар" };
    private readonly FacilityService _service;

    public FacilityServiceTests()
    {
        _repository.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(_facility);
        _service = new FacilityService(_repository);
    }

    [Fact]
    public async Task Create_DuplicateName_ThrowsConflict()
    {
        _repository.NameExistsAsync("Завод", null, Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.CreateAsync(new FacilityRequest { Name = "Завод", City = "Павлодар" }, CancellationToken.None));
    }

    [Fact]
    public async Task Delete_UsedFacility_ThrowsConflict()
    {
        _repository.IsUsedAsync(1, Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteAsync(1, CancellationToken.None));
        await _repository.DidNotReceive().DeleteAsync(Arg.Any<Facility>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_UnusedFacility_Deletes()
    {
        await _service.DeleteAsync(1, CancellationToken.None);

        await _repository.Received(1).DeleteAsync(_facility, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetById_Missing_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(99, CancellationToken.None));
    }
}
