using System.ComponentModel.DataAnnotations;
using CarbonInventory.Api.Entities;

namespace CarbonInventory.Api.Dtos;

public class ReportingPeriodRequest
{
    [Range(2000, 2100, ErrorMessage = "Год должен быть от 2000 до 2100")]
    public int Year { get; set; }

    [Range(1, 4, ErrorMessage = "Квартал должен быть от 1 до 4")]
    public int Quarter { get; set; }
}

public record ReportingPeriodResponse(int Id, string Code, int Year, int Quarter, PeriodStatus Status, DateTime? ApprovedAt)
{
    public static ReportingPeriodResponse From(ReportingPeriod period) =>
        new(period.Id, period.Code, period.Year, period.Quarter, period.Status, period.ApprovedAt);
}

public record PeriodReport(
    string PeriodCode,
    PeriodStatus Status,
    decimal TotalTonnes,
    int RecordCount,
    List<ScopeTotal> ByScope,
    List<FacilityTotal> ByFacility);

public record ScopeTotal(int Scope, decimal Tonnes, decimal SharePercent);

public record FacilityTotal(string Facility, decimal Tonnes, decimal SharePercent);
