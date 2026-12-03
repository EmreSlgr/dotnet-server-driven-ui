using Microsoft.AspNetCore.Mvc;
using Sdui.Engine.Core.Models;
using Sdui.Engine.Core.Services;

namespace Sdui.Engine.Api.Controllers;

public sealed record UpdateScreenRequest(
    string Title,
    string Description,
    List<SduiComponent> Components
);

[ApiController]
[Route("api/v1/admin/screens")]
public sealed class AdminScreensController : ControllerBase
{
    private readonly IScreenCatalogStore _store;

    public AdminScreensController(IScreenCatalogStore store)
    {
        _store = store;
    }

    [HttpGet]
    public ActionResult<IReadOnlyCollection<ScreenDefinition>> GetAll()
    {
        return Ok(_store.GetAll());
    }

    [HttpGet("{screenKey}")]
    public ActionResult<ScreenDefinition> GetByKey(string screenKey)
    {
        var screen = _store.GetByKey(screenKey);
        return screen == null ? NotFound(new { error = $"Screen '{screenKey}' not found." }) : Ok(screen);
    }

    /// <summary>
    /// Updates a screen schema in real time without app store submission. Increments schema revision and invalidates ETags.
    /// </summary>
    [HttpPut("{screenKey}")]
    public ActionResult<ScreenDefinition> Update(string screenKey, [FromBody] UpdateScreenRequest request)
    {
        if (request.Components == null)
        {
            return BadRequest(new { error = "Components list is required." });
        }

        var updated = _store.Upsert(screenKey, request.Title, request.Description, request.Components);
        return Ok(updated);
    }

    [HttpPost("{screenKey}/reset")]
    public ActionResult<ScreenDefinition> Reset(string screenKey)
    {
        var restored = _store.Reset(screenKey);
        return restored == null ? NotFound(new { error = $"No preset exists for '{screenKey}'." }) : Ok(restored);
    }
}
