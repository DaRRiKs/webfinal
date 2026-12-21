namespace CarbonInventory.Api.Entities;

public class ActivityRecord
{
    public int Id { get; set; }

    public int FacilityId { get; set; }

    public Facility Facility { get; set; } = null!;

    public int EmissionFactorId { get; set; }

    public EmissionFactor EmissionFactor { get; set; } = null!;

    public int ReportingPeriodId { get; set; }

    public ReportingPeriod ReportingPeriod { get; set; } = null!;

    public decimal Quantity { get; set; }

    public decimal FactorValueUsed { get; set; }

    public decimal EmissionsTonnes { get; set; }

    public string? Comment { get; set; }
}
