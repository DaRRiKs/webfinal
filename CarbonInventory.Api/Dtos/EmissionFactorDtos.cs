using System.ComponentModel.DataAnnotations;
using CarbonInventory.Api.Entities;

namespace CarbonInventory.Api.Dtos;

public class EmissionFactorRequest
{
    [Required(ErrorMessage = "Название обязательно")]
    [MaxLength(200, ErrorMessage = "Название не длиннее 200 символов")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Единица измерения обязательна")]
    [MaxLength(20, ErrorMessage = "Единица измерения не длиннее 20 символов")]
    public string Unit { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.0001", "1000000", ErrorMessage = "Коэффициент должен быть больше нуля", ParseLimitsInInvariantCulture = true)]
    public decimal KgCo2ePerUnit { get; set; }

    [Range(1, 3, ErrorMessage = "Scope должен быть 1, 2 или 3")]
    public int Scope { get; set; }

    [MaxLength(500, ErrorMessage = "Источник не длиннее 500 символов")]
    public string? Source { get; set; }
}

public record EmissionFactorResponse(int Id, string Name, string Unit, decimal KgCo2ePerUnit, int Scope, string? Source)
{
    public static EmissionFactorResponse From(EmissionFactor factor) =>
        new(factor.Id, factor.Name, factor.Unit, factor.KgCo2ePerUnit, factor.Scope, factor.Source);
}
