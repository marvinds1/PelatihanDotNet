using System.ComponentModel.DataAnnotations;
using Core.Features.Tables;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Application.Controllers;

[Authorize]
public class TableController : BaseController
{
    private readonly IMediator _mediator;

    public TableController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize(Roles = "Users,Admin")]
    [HttpGet("Specification/{id:guid}")]
    public Task<IActionResult> GetTableSpecification(Guid id, CancellationToken ct) => GetById(id, useCache: false, ct);

    [HttpPost("Specification")]
    public async Task<IActionResult> CreateTableSpecification([FromBody] CreateTableSpecificationQuery request, CancellationToken ct) =>
        Ok(await _mediator.Send(request, ct));

    [HttpGet("Specification")]
    public Task<IActionResult> GetAllTableSpecifications(
        [FromQuery, Range(1, int.MaxValue)] int? page, [FromQuery, Range(1, 100)] int? pageSize, CancellationToken ct) =>
        GetAll(page, pageSize, useCache: false, ct);

    [HttpGet("Specification/Redis/{id:guid}")]
    public Task<IActionResult> GetTableSpecificationRedis(Guid id, CancellationToken ct) => GetById(id, useCache: true, ct);

    [HttpPost("Specification/Redis")]
    public async Task<IActionResult> CreateTableSpecificationRedis([FromBody] CreateTableSpecificationRedisQuery request, CancellationToken ct) =>
        Ok(await _mediator.Send(request, ct));

    [HttpGet("Specification/Redis")]
    public Task<IActionResult> GetAllTableSpecificationsRedis(
        [FromQuery, Range(1, int.MaxValue)] int? page, [FromQuery, Range(1, 100)] int? pageSize, CancellationToken ct) =>
        GetAll(page, pageSize, useCache: true, ct);

    private async Task<IActionResult> GetById(Guid id, bool useCache, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetTableSpecificationQuery(id, useCache), ct);
        return result is null ? NotFound() : Ok(result);
    }

    private async Task<IActionResult> GetAll(int? page, int? pageSize, bool useCache, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetAllTableSpecificationsQuery(page, pageSize, useCache), ct);
        Response.Headers["X-Total-Count"] = result.TotalItems.ToString();
        return Ok(result.Items);
    }
}
