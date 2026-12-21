using System.ComponentModel.DataAnnotations;
using CarbonInventory.Api.Entities;

namespace CarbonInventory.Api.Dtos;

public class FacilityRequest
{
    [Required(ErrorMessage = "Название обязательно")]
    [MaxLength(200, ErrorMessage = "Название не длиннее 200 символов")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Город обязателен")]
    [MaxLength(100, ErrorMessage = "Город не длиннее 100 символов")]
    public string City { get; set; } = string.Empty;
}

public record FacilityResponse(int Id, string Name, string City)
{
    public static FacilityResponse From(Facility facility) => new(facility.Id, facility.Name, facility.City);
}
