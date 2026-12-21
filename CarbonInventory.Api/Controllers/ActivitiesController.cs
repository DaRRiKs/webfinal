using CarbonInventory.Api.Dtos;
using CarbonInventory.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarbonInventory.Api.Controllers;

[ApiController]
[Route("api/activities")]
public class ActivitiesController(IActivityService service) : ControllerBase
{
    [HttpGet]
    [SwaggerOperation(Summary = "Список записей с фильтрами и постраничной выдачей")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<ActivityResponse>>> GetAll([FromQuery] ActivityListQuery query, CancellationToken ct)
    {
        var (items, total) = await service.SearchAsync(query, ct);
        Response.Headers["X-Total-Count"] = total.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return items;
    }

    [HttpGet("{id:int}")]
    [SwaggerOperation(Summary = "Запись по id")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ActivityResponse>> GetById(int id, CancellationToken ct) =>
        await service.GetByIdAsync(id, ct);

    [HttpPost]
    [SwaggerOperation(Summary = "Создать запись, выбросы рассчитываются автоматически")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ActivityResponse>> Create(ActivityRequest request, CancellationToken ct)
    {
        var activity = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = activity.Id }, activity);
    }

    [HttpPut("{id:int}")]
    [SwaggerOperation(Summary = "Изменить запись (только в неутверждённом периоде)")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ActivityResponse>> Update(int id, ActivityRequest request, CancellationToken ct) =>
        await service.UpdateAsync(id, request, ct);

    [HttpDelete("{id:int}")]
    [SwaggerOperation(Summary = "Удалить запись (только в неутверждённом периоде)")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
