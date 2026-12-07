using MasterLookup.Api.Models;
using MasterLookup.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace MasterLookup.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class MastersController(JsonLookupStore store) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MasterItem>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] bool? activeOnly)
    {
        var items = await store.GetMastersAsync(search, activeOnly);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MasterItem>> GetById(int id)
    {
        var item = await store.GetMasterByIdAsync(id);
        return item is null ? NotFound(new { message = $"Master with id {id} was not found." }) : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<MasterItem>> Create([FromBody] CreateMasterRequest request)
    {
        var result = await store.CreateMasterAsync(request);
        if (!result.Success)
            return Conflict(new { message = result.Error });

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<MasterItem>> Update(int id, [FromBody] UpdateMasterRequest request)
    {
        var result = await store.UpdateMasterAsync(id, request);
        if (result.NotFound)
            return NotFound(new { message = result.Error });
        if (!result.Success)
            return Conflict(new { message = result.Error });

        return Ok(result.Data);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await store.DeleteMasterAsync(id);
        if (result.NotFound)
            return NotFound(new { message = result.Error });

        return NoContent();
    }

    [HttpGet("{masterId:int}/details")]
    public async Task<ActionResult<IReadOnlyList<MasterDetailItem>>> GetDetails(
        int masterId,
        [FromQuery] string? search,
        [FromQuery] bool? activeOnly)
    {
        var result = await store.GetDetailsByMasterAsync(masterId, search, activeOnly);
        if (result.NotFound)
            return NotFound(new { message = result.Error });

        return Ok(result.Data);
    }
}
