using CarbonInventory.Api.Dtos;
using CarbonInventory.Api.Entities;
using CarbonInventory.Api.Exceptions;
using CarbonInventory.Api.Repositories;
using CarbonInventory.Api.Services;
using NSubstitute;

namespace CarbonInventory.Tests;

public class ReportingPeriodServiceTests
{
    private readonly IReportingPeriodRepository _periods = Substitute.For<IReportingPeriodRepository>();
    private readonly IActivityRepository _activities = Substitute.For<IActivityRepository>();
    private readonly ReportingPeriod _period = new() { Id = 1, Year = 2026, Quarter = 4 };
    private readonly ReportingPeriodService _service;

    public ReportingPeriodServiceTests()
    {
        _periods.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(_period);
        _service = new ReportingPeriodService(_periods, _activities);
    }

    [Fact]
    public async Task Approve_DraftPeriodWithRecords_SetsApprovedStatusAndDate()
    {
        _periods.HasRecordsAsync(1, Arg.Any<CancellationToken>()).Returns(true);

        var result = await _service.ApproveAsync(1, CancellationToken.None);

        Assert.Equal(PeriodStatus.Approved, result.Status);
        Assert.NotNull(result.ApprovedAt);
    }

    [Fact]
    public async Task Approve_EmptyPeriod_ThrowsConflict()
    {
        await Assert.ThrowsAsync<ConflictException>(() => _service.ApproveAsync(1, CancellationToken.None));

        Assert.Equal(PeriodStatus.Draft, _period.Status);
    }

    [Fact]
    public async Task Delete_EmptyApprovedPeriod_ThrowsConflict()
    {
        _period.Status = PeriodStatus.Approved;

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteAsync(1, CancellationToken.None));
    }

    [Fact]
    public async Task Approve_AlreadyApproved_ThrowsConflict()
    {
        _period.Status = PeriodStatus.Approved;

        await Assert.ThrowsAsync<ConflictException>(() => _service.ApproveAsync(1, CancellationToken.None));
    }

    [Fact]
    public async Task Approve_MissingPeriod_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.ApproveAsync(99, CancellationToken.None));
    }

    [Fact]
    public async Task Create_DuplicatePeriod_ThrowsConflict()
    {
        _periods.ExistsAsync(2026, 4, Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.CreateAsync(new ReportingPeriodRequest { Year = 2026, Quarter = 4 }, CancellationToken.None));
    }

    [Fact]
    public async Task Delete_PeriodWithRecords_ThrowsConflict()
    {
        _periods.HasRecordsAsync(1, Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteAsync(1, CancellationToken.None));
    }

    [Fact]
    public async Task GetReport_SumsTotalsByScopeAndFacility()
    {
        var plant = new Facility { Name = "Завод" };
        var office = new Facility { Name = "Офис" };
        _activities.GetAllAsync(1, Arg.Any<CancellationToken>()).Returns(
        [
            Record(plant, scope: 1, tonnes: 6m),
            Record(plant, scope: 2, tonnes: 1m),
            Record(office, scope: 2, tonnes: 2m),
            Record(office, scope: 3, tonnes: 1m)
        ]);

        var report = await _service.GetReportAsync(1, CancellationToken.None);

        Assert.Equal(10m, report.TotalTonnes);
        Assert.Equal(4, report.RecordCount);
        Assert.Equal(new ScopeTotal(1, 6m, 60m), report.ByScope[0]);
        Assert.Equal(new ScopeTotal(2, 3m, 30m), report.ByScope[1]);
        Assert.Equal(new ScopeTotal(3, 1m, 10m), report.ByScope[2]);
        Assert.Equal(new FacilityTotal("Завод", 7m, 70m), report.ByFacility[0]);
    }

    [Fact]
    public async Task GetReport_EmptyPeriod_ReturnsZeros()
    {
        _activities.GetAllAsync(1, Arg.Any<CancellationToken>()).Returns([]);

        var report = await _service.GetReportAsync(1, CancellationToken.None);

        Assert.Equal(0m, report.TotalTonnes);
        Assert.All(report.ByScope, s => Assert.Equal(0m, s.SharePercent));
    }

    private static ActivityRecord Record(Facility facility, int scope, decimal tonnes) =>
        new() { Facility = facility, EmissionFactor = new EmissionFactor { Scope = scope }, EmissionsTonnes = tonnes };
}
