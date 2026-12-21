using CarbonInventory.Api.Dtos;
using CarbonInventory.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CarbonInventory.Api.Controllers;

[ApiController]
[Route("api/reporting-periods")]
public class ReportingPeriodsController(IReportingPeriodService service) : ControllerBase
{
    [HttpGet]
    [SwaggerOperation(Summary = "Список отчётных периодов")]
    public async Task<ActionResult<List<ReportingPeriodResponse>>> GetAll(CancellationToken ct) =>
        await service.GetAllAsync(ct);

    [HttpGet("{id:int}")]
    [SwaggerOperation(Summary = "Период по id")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReportingPeriodResponse>> GetById(int id, CancellationToken ct) =>
        await service.GetByIdAsync(id, ct);

    [HttpPost]
    [SwaggerOperation(Summary = "Создать период (год + квартал), статус Draft")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReportingPeriodResponse>> Create(ReportingPeriodRequest request, CancellationToken ct)
    {
        var period = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = period.Id }, period);
    }

    [HttpDelete("{id:int}")]
    [SwaggerOperation(Summary = "Удалить период без записей")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/approve")]
    [SwaggerOperation(Summary = "Утвердить период — после этого записи изменить нельзя")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReportingPeriodResponse>> Approve(int id, CancellationToken ct) =>
        await service.ApproveAsync(id, ct);

    [HttpGet("{id:int}/report")]
    [SwaggerOperation(Summary = "Отчёт: итого т CO2e, разбивка по Scope и объектам")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PeriodReport>> GetReport(int id, CancellationToken ct) =>
        await service.GetReportAsync(id, ct);
}
