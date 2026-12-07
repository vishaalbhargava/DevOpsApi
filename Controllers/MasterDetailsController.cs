using MasterLookup.Api.Models;
using MasterLookup.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace MasterLookup.Api.Controllers;

[ApiController]
[Route("api/master-details")]
public sealed class MasterDetailsController(JsonLookupStore store) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<MasterDetailItem>> GetById(int id)
    {
        var item = await store.GetDetailByIdAsync(id);
        return item is null ? NotFound(new { message = $"Detail item with id {id} was not found." }) : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<MasterDetailItem>> Create([FromBody] CreateMasterDetailRequest request)
    {
        var result = await store.CreateDetailAsync(request);
        if (result.NotFound)
            return NotFound(new { message = result.Error });
        if (!result.Success)
            return Conflict(new { message = result.Error });

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<MasterDetailItem>> Update(int id, [FromBody] UpdateMasterDetailRequest request)
    {
        var result = await store.UpdateDetailAsync(id, request);
        if (result.NotFound)
            return NotFound(new { message = result.Error });
        if (!result.Success)
            return Conflict(new { message = result.Error });

        return Ok(result.Data);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await store.DeleteDetailAsync(id);
        if (result.NotFound)
            return NotFound(new { message = result.Error });

        return NoContent();
    }

    [HttpGet("/api/lookup/{masterCode}")]
    public async Task<ActionResult<LookupResponseDto>> LookupByCode(string masterCode)
    {
        var result = await store.GetLookupByMasterCodeAsync(masterCode);
        if (result.NotFound)
            return NotFound(new { message = result.Error });

        return Ok(result.Data);
    }
}
