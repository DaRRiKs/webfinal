using System.ComponentModel.DataAnnotations;
using CarbonInventory.Api.Entities;

namespace CarbonInventory.Api.Dtos;

public class ActivityListQuery
{
    [Range(1, int.MaxValue)]
    public int? PeriodId { get; set; }

    [Range(1, int.MaxValue)]
    public int? FacilityId { get; set; }

    [Range(1, 3)]
    public int? Scope { get; set; }

    [Range(1, int.MaxValue)]
    public int? Page { get; set; }

    [Range(1, 100)]
    public int? PageSize { get; set; }
}

public class ActivityRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Укажите объект учёта")]
    public int FacilityId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Укажите коэффициент выбросов")]
    public int EmissionFactorId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Укажите отчётный период")]
    public int ReportingPeriodId { get; set; }

    [Range(typeof(decimal), "0.0001", "1000000000", ErrorMessage = "Количество должно быть больше нуля", ParseLimitsInInvariantCulture = true)]
    public decimal Quantity { get; set; }

    [MaxLength(500, ErrorMessage = "Комментарий не длиннее 500 символов")]
    public string? Comment { get; set; }
}

public record ActivityResponse(
    int Id,
    int FacilityId,
    string FacilityName,
    int EmissionFactorId,
    string EmissionFactorName,
    string Unit,
    int Scope,
    int ReportingPeriodId,
    string PeriodCode,
    decimal Quantity,
    decimal FactorValueUsed,
    decimal EmissionsTonnes,
    string? Comment)
{
    public static ActivityResponse From(ActivityRecord record) =>
        new(
            record.Id,
            record.FacilityId,
            record.Facility.Name,
            record.EmissionFactorId,
            record.EmissionFactor.Name,
            record.EmissionFactor.Unit,
            record.EmissionFactor.Scope,
            record.ReportingPeriodId,
            record.ReportingPeriod.Code,
            record.Quantity,
            record.FactorValueUsed,
            record.EmissionsTonnes,
            record.Comment);
}
