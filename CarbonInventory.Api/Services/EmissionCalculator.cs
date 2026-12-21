namespace CarbonInventory.Api.Services;

public static class EmissionCalculator
{
    public static decimal ToTonnes(decimal quantity, decimal kgCo2ePerUnit) =>
        Math.Round(quantity * kgCo2ePerUnit / 1000m, 6, MidpointRounding.AwayFromZero);
}
