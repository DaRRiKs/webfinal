using CarbonInventory.Api.Dtos;
using CarbonInventory.Api.Entities;
using CarbonInventory.Api.Exceptions;
using CarbonInventory.Api.Repositories;

namespace CarbonInventory.Api.Services;

public interface IActivityService
{
    Task<(List<ActivityResponse> Items, int Total)> SearchAsync(ActivityListQuery query, CancellationToken ct);

    Task<ActivityResponse> GetByIdAsync(int id, CancellationToken ct);

    Task<ActivityResponse> CreateAsync(ActivityRequest request, CancellationToken ct);

    Task<ActivityResponse> UpdateAsync(int id, ActivityRequest request, CancellationToken ct);

    Task DeleteAsync(int id, CancellationToken ct);
}

public class ActivityService(
    IActivityRepository activities,
    IFacilityRepository facilities,
    IEmissionFactorRepository factors,
    IReportingPeriodRepository periods) : IActivityService
{
    public async Task<(List<ActivityResponse> Items, int Total)> SearchAsync(ActivityListQuery query, CancellationToken ct)
    {
        var (records, total) = await activities.SearchAsync(
            query.PeriodId, query.FacilityId, query.Scope, query.Page, query.PageSize, ct);
        return (records.Select(ActivityResponse.From).ToList(), total);
    }

    public async Task<ActivityResponse> GetByIdAsync(int id, CancellationToken ct) =>
        ActivityResponse.From(await FindAsync(id, ct));

    public async Task<ActivityResponse> CreateAsync(ActivityRequest request, CancellationToken ct)
    {
        var record = new ActivityRecord();
        await ApplyAsync(record, request, ct);
        await activities.AddAsync(record, ct);
        return ActivityResponse.From(record);
    }

    public async Task<ActivityResponse> UpdateAsync(int id, ActivityRequest request, CancellationToken ct)
    {
        var record = await FindAsync(id, ct);
        EnsureNotApproved(record.ReportingPeriod);

        await ApplyAsync(record, request, ct);
        await activities.UpdateAsync(record, ct);
        return ActivityResponse.From(record);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var record = await FindAsync(id, ct);
        EnsureNotApproved(record.ReportingPeriod);

        await activities.DeleteAsync(record, ct);
    }

    private async Task ApplyAsync(ActivityRecord record, ActivityRequest request, CancellationToken ct)
    {
        var facility = await facilities.GetByIdAsync(request.FacilityId, ct)
            ?? throw new NotFoundException($"Объект учёта {request.FacilityId} не найден");
        var factor = await factors.GetByIdAsync(request.EmissionFactorId, ct)
            ?? throw new NotFoundException($"Коэффициент выбросов {request.EmissionFactorId} не найден");
        var period = await periods.GetByIdAsync(request.ReportingPeriodId, ct)
            ?? throw new NotFoundException($"Отчётный период {request.ReportingPeriodId} не найден");

        EnsureNotApproved(period);

        record.Facility = facility;
        record.FacilityId = facility.Id;
        record.EmissionFactor = factor;
        record.EmissionFactorId = factor.Id;
        record.ReportingPeriod = period;
        record.ReportingPeriodId = period.Id;
        record.Quantity = request.Quantity;
        record.Comment = request.Comment;
        record.FactorValueUsed = factor.KgCo2ePerUnit;
        record.EmissionsTonnes = EmissionCalculator.ToTonnes(request.Quantity, factor.KgCo2ePerUnit);
    }

    private async Task<ActivityRecord> FindAsync(int id, CancellationToken ct) =>
        await activities.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Запись {id} не найдена");

    private static void EnsureNotApproved(ReportingPeriod period)
    {
        if (period.Status == PeriodStatus.Approved)
        {
            throw new ConflictException($"Период {period.Code} утверждён, изменения запрещены");
        }
    }
}
