namespace CarbonInventory.Api.Entities;

public class EmissionFactor
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Unit { get; set; } = string.Empty;

    public decimal KgCo2ePerUnit { get; set; }

    public int Scope { get; set; }

    public string? Source { get; set; }
}
