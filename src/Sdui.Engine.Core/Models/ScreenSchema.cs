using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sdui.Engine.Core.Models;

public sealed record ScreenDefinition
{
    public required string ScreenKey { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public int Revision { get; init; } = 1;
    public DateTime UpdatedAtUtc { get; init; } = DateTime.UtcNow;
    public required List<SduiComponent> Components { get; init; }
}

public sealed record ResolutionDecision(
    string ComponentId,
    string Outcome, // Included | OmittedPlatform | OmittedVersion | ReplacedWithFallback | OmittedRollout
    string Reason
);

public sealed record ResolvedScreenResponse
{
    public required string ScreenKey { get; init; }
    public required string Title { get; init; }
    public int SchemaRevision { get; init; }
    public required string Platform { get; init; }
    public required string AppVersion { get; init; }
    public required string Locale { get; init; }
    public required string ETag { get; init; }
    public DateTime ResolvedAtUtc { get; init; }
    public required List<SduiComponent> Components { get; init; }
    public required List<ResolutionDecision> Diagnostics { get; init; }
}

public static class SduiJsonOptions
{
    public static readonly JsonSerializerOptions Default = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };
}
