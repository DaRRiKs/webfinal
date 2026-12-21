namespace CarbonInventory.Api.Entities;

public class ReportingPeriod
{
    public int Id { get; set; }

    public int Year { get; set; }

    public int Quarter { get; set; }

    public PeriodStatus Status { get; set; } = PeriodStatus.Draft;

    public DateTime? ApprovedAt { get; set; }

    public string Code => $"{Year}-Q{Quarter}";
}

public enum PeriodStatus
{
    Draft,
    Approved
}
