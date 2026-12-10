using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenChatAgents.Application.Dtos;
using OpenChatAgents.Application.Services;

namespace OpenChatAgents.Api.Controllers;

[ApiController]
[Route("api/v1/skill-sources")]
public class SkillSourcesController(SkillSourceService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SkillSourceListResponse>> List()
    {
        var sources = await service.ListAsync();
        return Ok(new SkillSourceListResponse
        {
            Sources = [.. sources.Select(SkillSourceResponse.FromEntity)],
            Total = sources.Count,
        });
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<SkillSourceResponse>> Create([FromBody] SkillSourceCreate payload)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
        var source = await service.CreateAsync(payload, userId);
        return StatusCode(StatusCodes.Status201Created, SkillSourceResponse.FromEntity(source));
    }

    [HttpDelete("{sourceId:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid sourceId)
    {
        await service.DeleteAsync(sourceId);
        return NoContent();
    }

    [HttpGet("{sourceId:guid}/skills")]
    public async Task<ActionResult<CatalogResponse>> ListSkills(Guid sourceId) =>
        Ok(await service.ListSkillsAsync(sourceId));
}
