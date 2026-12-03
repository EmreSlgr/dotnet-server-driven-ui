using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Sdui.Engine.Core.Models;

namespace Sdui.Engine.Core.Services;

public interface IScreenResolver
{
    ResolvedScreenResponse Resolve(ScreenDefinition definition, ClientContext context);
}

/// <summary>
/// Resolves a master screen definition against a specific mobile client's platform,
/// semantic version, device rollout bucket, and computes a deterministic HTTP ETag.
/// </summary>
public sealed class ScreenResolver : IScreenResolver
{
    private readonly IRolloutEvaluator _rolloutEvaluator;

    public ScreenResolver(IRolloutEvaluator rolloutEvaluator)
    {
        _rolloutEvaluator = rolloutEvaluator;
    }

    public ResolvedScreenResponse Resolve(ScreenDefinition definition, ClientContext context)
    {
        var resolvedComponents = new List<SduiComponent>();
        var diagnostics = new List<ResolutionDecision>();

        foreach (var component in definition.Components)
        {
            EvaluateComponent(component, context, resolvedComponents, diagnostics);
        }

        var etag = ComputeETag(definition.ScreenKey, definition.Revision, context, resolvedComponents);

        return new ResolvedScreenResponse
        {
            ScreenKey = definition.ScreenKey,
            Title = definition.Title,
            SchemaRevision = definition.Revision,
            Platform = context.Platform.ToString().ToLowerInvariant(),
            AppVersion = context.AppVersion.ToString(),
            Locale = context.Locale,
            ETag = etag,
            ResolvedAtUtc = DateTime.UtcNow,
            Components = resolvedComponents,
            Diagnostics = diagnostics
        };
    }

    private void EvaluateComponent(
        SduiComponent component,
        ClientContext context,
        List<SduiComponent> output,
        List<ResolutionDecision> diagnostics)
    {
        // 1. Platform targeting filter
        if (component.TargetPlatforms is { Count: > 0 } && !component.TargetPlatforms.Contains(context.Platform))
        {
            diagnostics.Add(new ResolutionDecision(
                component.Id,
                "OmittedPlatform",
                $"Restricted to [{string.Join(", ", component.TargetPlatforms)}]; client is {context.Platform}."));
            return;
        }

        // 2. Semantic Version Lower Bound Check (with graceful fallback)
        if (!string.IsNullOrWhiteSpace(component.MinVersion) &&
            AppVersion.TryParse(component.MinVersion, out var minVersion) &&
            context.AppVersion < minVersion)
        {
            if (component.FallbackComponent != null)
            {
                var sanitizedFallback = StripRuntimeRules(component.FallbackComponent);
                output.Add(sanitizedFallback);
                diagnostics.Add(new ResolutionDecision(
                    component.Id,
                    "ReplacedWithFallback",
                    $"Client v{context.AppVersion} < minVersion v{minVersion}; downgraded cleanly to fallback '{sanitizedFallback.Id}'."));
            }
            else
            {
                diagnostics.Add(new ResolutionDecision(
                    component.Id,
                    "OmittedVersion",
                    $"Client v{context.AppVersion} < required minVersion v{minVersion}."));
            }
            return;
        }

        // 3. Semantic Version Upper Bound Check (deprecation)
        if (!string.IsNullOrWhiteSpace(component.MaxVersion) &&
            AppVersion.TryParse(component.MaxVersion, out var maxVersion) &&
            context.AppVersion > maxVersion)
        {
            diagnostics.Add(new ResolutionDecision(
                component.Id,
                "OmittedVersion",
                $"Client v{context.AppVersion} > maxVersion v{maxVersion} (deprecated component)."));
            return;
        }

        // 4. Deterministic Percentage / A-B Rollout Check
        if (component.RolloutPercentage < 100)
        {
            var experimentKey = component.ExperimentKey ?? component.Id;
            var bucket = _rolloutEvaluator.GetBucket(context.DeviceId, experimentKey);
            if (!_rolloutEvaluator.IsEligible(context.DeviceId, experimentKey, component.RolloutPercentage))
            {
                diagnostics.Add(new ResolutionDecision(
                    component.Id,
                    "OmittedRollout",
                    $"Device bucket {bucket} >= rollout threshold {component.RolloutPercentage}% for '{experimentKey}'."));
                return;
            }
        }

        // Strip server-side targeting metadata from final mobile wire payload to minimize bytes
        output.Add(StripRuntimeRules(component));
        diagnostics.Add(new ResolutionDecision(
            component.Id,
            "Included",
            $"Matched platform {context.Platform}, v{context.AppVersion}, rollout {component.RolloutPercentage}%."));
    }

    private static SduiComponent StripRuntimeRules(SduiComponent component) => component with
    {
        MinVersion = null,
        MaxVersion = null,
        TargetPlatforms = null,
        RolloutPercentage = 100,
        ExperimentKey = null,
        FallbackComponent = null
    };

    private static string ComputeETag(
        string screenKey,
        int revision,
        ClientContext context,
        List<SduiComponent> components)
    {
        var payload = JsonSerializer.Serialize(new
        {
            screenKey,
            revision,
            platform = context.Platform,
            version = context.AppVersion.ToString(),
            locale = context.Locale,
            components
        }, SduiJsonOptions.Default);

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        var shortHex = Convert.ToHexString(hash)[..16].ToLowerInvariant();
        return $"\"sdui-{screenKey}-r{revision}-{shortHex}\"";
    }
}
