using CarbonInventory.Api.Services;

namespace CarbonInventory.Tests;

public class EmissionCalculatorTests
{
    [Theory]
    [InlineData(2000, 2.687, 5.374)]
    [InlineData(50000, 0.636, 31.8)]
    [InlineData(1000, 1, 1)]
    public void ToTonnes_MultipliesAndConvertsKilogramsToTonnes(decimal quantity, decimal factor, decimal expected)
    {
        Assert.Equal(expected, EmissionCalculator.ToTonnes(quantity, factor));
    }

    [Fact]
    public void ToTonnes_RoundsToSixDigits()
    {
        Assert.Equal(0.000001m, EmissionCalculator.ToTonnes(1m, 0.0005m));
    }
}
