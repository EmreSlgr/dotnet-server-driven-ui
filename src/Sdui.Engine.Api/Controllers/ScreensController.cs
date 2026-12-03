using Microsoft.AspNetCore.Mvc;
using Sdui.Engine.Core.Models;
using Sdui.Engine.Core.Services;

namespace Sdui.Engine.Api.Controllers;

[ApiController]
[Route("api/v1/screens")]
public sealed class ScreensController : ControllerBase
{
    private readonly IScreenCatalogStore _store;
    private readonly IScreenResolver _resolver;

    public ScreensController(IScreenCatalogStore store, IScreenResolver resolver)
    {
        _store = store;
        _resolver = resolver;
    }

    /// <summary>
    /// Resolves a mobile screen layout tailored to client platform, semantic version, device rollout bucket, and HTTP ETag.
    /// </summary>
    [HttpGet("{screenKey}")]
    [ProducesResponseType(typeof(ResolvedScreenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetScreen(
        string screenKey,
        [FromQuery] string? platform = null,
        [FromQuery] string? version = null,
        [FromQuery] string? deviceId = null,
        [FromQuery] string? locale = null)
    {
        var definition = _store.GetByKey(screenKey);
        if (definition == null)
        {
            return NotFound(new { error = $"Screen schema '{screenKey}' not found." });
        }

        var rawPlatform = Request.Headers["X-Platform"].FirstOrDefault() ?? platform ?? "ios";
        var parsedPlatform = Enum.TryParse<MobilePlatform>(rawPlatform, ignoreCase: true, out var p)
            ? p
            : MobilePlatform.Ios;

        var rawVersion = Request.Headers["X-App-Version"].FirstOrDefault() ?? version ?? "2.0.0";
        var appVersion = AppVersion.ParseOrDefault(rawVersion);

        var resolvedDeviceId = Request.Headers["X-Device-Id"].FirstOrDefault() ?? deviceId ?? "device-demo-01";
        var resolvedLocale = Request.Headers["X-Locale"].FirstOrDefault() ?? locale ?? "tr";

        var context = new ClientContext(parsedPlatform, appVersion, resolvedDeviceId, resolvedLocale);
        var resolved = _resolver.Resolve(definition, context);

        Response.Headers.ETag = resolved.ETag;
        Response.Headers.CacheControl = "private, max-age=30, must-revalidate";
        Response.Headers["Vary"] = "X-Platform, X-App-Version, X-Device-Id, X-Locale";

        var incomingETag = Request.Headers.IfNoneMatch.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(incomingETag) &&
            string.Equals(incomingETag.Trim(), resolved.ETag, StringComparison.Ordinal))
        {
            return StatusCode(StatusCodes.Status304NotModified);
        }

        return Ok(resolved);
    }
}
