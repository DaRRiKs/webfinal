using CarbonInventory.Api.Dtos;
using CarbonInventory.Api.Entities;
using CarbonInventory.Api.Exceptions;
using CarbonInventory.Api.Repositories;
using CarbonInventory.Api.Services;
using NSubstitute;

namespace CarbonInventory.Tests;

public class ActivityServiceTests
{
    private readonly IActivityRepository _activities = Substitute.For<IActivityRepository>();
    private readonly IFacilityRepository _facilities = Substitute.For<IFacilityRepository>();
    private readonly IEmissionFactorRepository _factors = Substitute.For<IEmissionFactorRepository>();
    private readonly IReportingPeriodRepository _periods = Substitute.For<IReportingPeriodRepository>();
    private readonly Facility _facility = new() { Id = 1, Name = "Завод", City = "Павлодар" };
    private readonly EmissionFactor _diesel = new() { Id = 1, Name = "Дизель", Unit = "л", KgCo2ePerUnit = 2.687m, Scope = 1 };
    private readonly ReportingPeriod _period = new() { Id = 1, Year = 2026, Quarter = 4 };
    private readonly ActivityService _service;

    public ActivityServiceTests()
    {
        _facilities.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(_facility);
        _factors.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(_diesel);
        _periods.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(_period);
        _service = new ActivityService(_activities, _facilities, _factors, _periods);
    }

    [Fact]
    public async Task Create_CalculatesEmissionsAndSavesFactorValue()
    {
        var result = await _service.CreateAsync(Request(2000m), CancellationToken.None);

        Assert.Equal(5.374m, result.EmissionsTonnes);
        Assert.Equal(2.687m, result.FactorValueUsed);
        await _activities.Received(1).AddAsync(Arg.Any<ActivityRecord>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(99, 1, 1)]
    [InlineData(1, 99, 1)]
    [InlineData(1, 1, 99)]
    public async Task Create_MissingReference_ThrowsNotFound(int facilityId, int factorId, int periodId)
    {
        var request = new ActivityRequest
        {
            FacilityId = facilityId,
            EmissionFactorId = factorId,
            ReportingPeriodId = periodId,
            Quantity = 10m
        };

        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task Create_InApprovedPeriod_ThrowsConflict()
    {
        _period.Status = PeriodStatus.Approved;

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(Request(10m), CancellationToken.None));
        await _activities.DidNotReceive().AddAsync(Arg.Any<ActivityRecord>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_RecalculatesWithCurrentFactor()
    {
        var record = ExistingRecord();
        _diesel.KgCo2ePerUnit = 3m;

        var result = await _service.UpdateAsync(record.Id, Request(500m), CancellationToken.None);

        Assert.Equal(1.5m, result.EmissionsTonnes);
        Assert.Equal(3m, result.FactorValueUsed);
    }

    [Fact]
    public async Task Update_InApprovedPeriod_ThrowsConflict()
    {
        var record = ExistingRecord();
        _period.Status = PeriodStatus.Approved;

        await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateAsync(record.Id, Request(1m), CancellationToken.None));
    }

    [Fact]
    public async Task Delete_InApprovedPeriod_ThrowsConflict()
    {
        var record = ExistingRecord();
        _period.Status = PeriodStatus.Approved;

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteAsync(record.Id, CancellationToken.None));
        await _activities.DidNotReceive().DeleteAsync(Arg.Any<ActivityRecord>(), Arg.Any<CancellationToken>());
    }

    private static ActivityRequest Request(decimal quantity) =>
        new() { FacilityId = 1, EmissionFactorId = 1, ReportingPeriodId = 1, Quantity = quantity };

    private ActivityRecord ExistingRecord()
    {
        var record = new ActivityRecord
        {
            Id = 7,
            Facility = _facility,
            EmissionFactor = _diesel,
            ReportingPeriod = _period,
            Quantity = 100m,
            FactorValueUsed = 2.687m,
            EmissionsTonnes = 0.2687m
        };
        _activities.GetByIdAsync(7, Arg.Any<CancellationToken>()).Returns(record);
        return record;
    }
}
