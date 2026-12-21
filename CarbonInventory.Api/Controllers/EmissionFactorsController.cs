using CarbonInventory.Api.Dtos;
using CarbonInventory.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarbonInventory.Api.Controllers;

[ApiController]
[Route("api/emission-factors")]
public class EmissionFactorsController(IEmissionFactorService service) : ControllerBase
{
    [HttpGet]
    [SwaggerOperation(Summary = "Список коэффициентов выбросов")]
    public async Task<ActionResult<List<EmissionFactorResponse>>> GetAll(CancellationToken ct) =>
        await service.GetAllAsync(ct);

    [HttpGet("{id:int}")]
    [SwaggerOperation(Summary = "Коэффициент по id")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmissionFactorResponse>> GetById(int id, CancellationToken ct) =>
        await service.GetByIdAsync(id, ct);

    [HttpPost]
    [SwaggerOperation(Summary = "Создать коэффициент (кг CO2e на единицу, Scope 1–3)")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmissionFactorResponse>> Create(EmissionFactorRequest request, CancellationToken ct)
    {
        var factor = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = factor.Id }, factor);
    }

    [HttpPut("{id:int}")]
    [SwaggerOperation(Summary = "Изменить коэффициент (старые записи не пересчитываются)")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmissionFactorResponse>> Update(int id, EmissionFactorRequest request, CancellationToken ct) =>
        await service.UpdateAsync(id, request, ct);

    [HttpDelete("{id:int}")]
    [SwaggerOperation(Summary = "Удалить коэффициент (если он не используется)")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
