using CarbonInventory.Api.Dtos;
using CarbonInventory.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarbonInventory.Api.Controllers;

[ApiController]
[Route("api/facilities")]
public class FacilitiesController(IFacilityService service) : ControllerBase
{
    [HttpGet]
    [SwaggerOperation(Summary = "Список объектов учёта")]
    public async Task<ActionResult<List<FacilityResponse>>> GetAll(CancellationToken ct) =>
        await service.GetAllAsync(ct);

    [HttpGet("{id:int}")]
    [SwaggerOperation(Summary = "Объект учёта по id")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FacilityResponse>> GetById(int id, CancellationToken ct) =>
        await service.GetByIdAsync(id, ct);

    [HttpPost]
    [SwaggerOperation(Summary = "Создать объект учёта")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FacilityResponse>> Create(FacilityRequest request, CancellationToken ct)
    {
        var facility = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = facility.Id }, facility);
    }

    [HttpPut("{id:int}")]
    [SwaggerOperation(Summary = "Изменить объект учёта")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FacilityResponse>> Update(int id, FacilityRequest request, CancellationToken ct) =>
        await service.UpdateAsync(id, request, ct);

    [HttpDelete("{id:int}")]
    [SwaggerOperation(Summary = "Удалить объект учёта (если на него нет записей)")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
