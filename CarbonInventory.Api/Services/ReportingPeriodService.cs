using CarbonInventory.Api.Dtos;
using CarbonInventory.Api.Entities;
using CarbonInventory.Api.Exceptions;
using CarbonInventory.Api.Repositories;

namespace CarbonInventory.Api.Services;

public interface IReportingPeriodService
{
    Task<List<ReportingPeriodResponse>> GetAllAsync(CancellationToken ct);

    Task<ReportingPeriodResponse> GetByIdAsync(int id, CancellationToken ct);

    Task<ReportingPeriodResponse> CreateAsync(ReportingPeriodRequest request, CancellationToken ct);

    Task DeleteAsync(int id, CancellationToken ct);

    Task<ReportingPeriodResponse> ApproveAsync(int id, CancellationToken ct);

    Task<PeriodReport> GetReportAsync(int id, CancellationToken ct);
}

public class ReportingPeriodService(IReportingPeriodRepository periods, IActivityRepository activities)
    : IReportingPeriodService
{
    public async Task<List<ReportingPeriodResponse>> GetAllAsync(CancellationToken ct) =>
        (await periods.GetAllAsync(ct)).Select(ReportingPeriodResponse.From).ToList();

    public async Task<ReportingPeriodResponse> GetByIdAsync(int id, CancellationToken ct) =>
        ReportingPeriodResponse.From(await FindAsync(id, ct));

    public async Task<ReportingPeriodResponse> CreateAsync(ReportingPeriodRequest request, CancellationToken ct)
    {
        var period = new ReportingPeriod { Year = request.Year, Quarter = request.Quarter };

        if (await periods.ExistsAsync(request.Year, request.Quarter, ct))
        {
            throw new ConflictException($"Период {period.Code} уже существует");
        }

        await periods.AddAsync(period, ct);
        return ReportingPeriodResponse.From(period);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var period = await FindAsync(id, ct);

        if (period.Status == PeriodStatus.Approved)
        {
            throw new ConflictException($"Утверждённый период {period.Code} не может быть удалён");
        }

        if (await periods.HasRecordsAsync(id, ct))
        {
            throw new ConflictException($"Период {period.Code} содержит записи и не может быть удалён");
        }

        await periods.DeleteAsync(period, ct);
    }

    public async Task<ReportingPeriodResponse> ApproveAsync(int id, CancellationToken ct)
    {
        var period = await FindAsync(id, ct);

        if (period.Status == PeriodStatus.Approved)
        {
            throw new ConflictException($"Период {period.Code} уже утверждён");
        }

        if (!await periods.HasRecordsAsync(id, ct))
        {
            throw new ConflictException($"Период {period.Code} не содержит записей и не может быть утверждён");
        }

        period.Status = PeriodStatus.Approved;
        period.ApprovedAt = DateTime.UtcNow;
        await periods.UpdateAsync(period, ct);
        return ReportingPeriodResponse.From(period);
    }

    public async Task<PeriodReport> GetReportAsync(int id, CancellationToken ct)
    {
        var period = await FindAsync(id, ct);
        var records = await activities.GetAllAsync(id, ct);
        var total = records.Sum(r => r.EmissionsTonnes);

        var byScope = new List<ScopeTotal>();
        foreach (var scope in new[] { 1, 2, 3 })
        {
            var tonnes = records.Where(r => r.EmissionFactor.Scope == scope).Sum(r => r.EmissionsTonnes);
            byScope.Add(new ScopeTotal(scope, Round(tonnes), Share(tonnes, total)));
        }

        var byFacility = records
            .GroupBy(r => r.Facility.Name)
            .Select(g => new { Facility = g.Key, Tonnes = g.Sum(r => r.EmissionsTonnes) })
            .OrderByDescending(x => x.Tonnes)
            .Select(x => new FacilityTotal(x.Facility, Round(x.Tonnes), Share(x.Tonnes, total)))
            .ToList();

        return new PeriodReport(period.Code, period.Status, Round(total), records.Count, byScope, byFacility);
    }

    private async Task<ReportingPeriod> FindAsync(int id, CancellationToken ct) =>
        await periods.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Отчётный период {id} не найден");

    private static decimal Share(decimal part, decimal total) => total == 0 ? 0 : Round(part / total * 100);

    private static decimal Round(decimal value) => Math.Round(value, 3, MidpointRounding.AwayFromZero);
}
