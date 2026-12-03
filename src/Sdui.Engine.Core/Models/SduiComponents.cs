using System.Text.Json.Serialization;

namespace Sdui.Engine.Core.Models;

/// <summary>
/// Polymorphic SDUI component contract serialized with a clean "type" discriminator
/// so iOS (Codable) and Android (kotlinx.serialization) decode strongly-typed nodes.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(BannerComponent), "banner")]
[JsonDerivedType(typeof(MetricStripComponent), "metric_strip")]
[JsonDerivedType(typeof(ActionGridComponent), "action_grid")]
[JsonDerivedType(typeof(CardListComponent), "card_list")]
[JsonDerivedType(typeof(NoticeComponent), "notice")]
[JsonDerivedType(typeof(SpacerComponent), "spacer")]
public abstract record SduiComponent
{
    public required string Id { get; init; }

    /// <summary>
    /// Minimum mobile app version required to render this component natively.
    /// </summary>
    public string? MinVersion { get; init; }

    /// <summary>
    /// Optional upper bound if a component was deprecated after a certain version.
    /// </summary>
    public string? MaxVersion { get; init; }

    /// <summary>
    /// Optional platform filter (empty = all platforms).
    /// </summary>
    public List<MobilePlatform>? TargetPlatforms { get; init; }

    /// <summary>
    /// Percentage of devices (0-100) eligible to see this component. Defaults to 100.
    /// </summary>
    public int RolloutPercentage { get; init; } = 100;

    /// <summary>
    /// Optional experiment identifier used with DeviceId for deterministic bucketing.
    /// </summary>
    public string? ExperimentKey { get; init; }

    /// <summary>
    /// Optional backward-compatible component rendered when client version is below MinVersion.
    /// </summary>
    public SduiComponent? FallbackComponent { get; init; }
}

public sealed record BannerComponent : SduiComponent
{
    public required string Title { get; init; }
    public required string Subtitle { get; init; }
    public string? Tag { get; init; }
    public string? CtaLabel { get; init; }
    public string? ActionUri { get; init; }
    public string Variant { get; init; } = "default"; // default | highlight | critical
}

public sealed record MetricStripComponent : SduiComponent
{
    public required List<MetricItem> Items { get; init; }
}

public sealed record MetricItem(string Label, string Value, string? Sublabel = null);

public sealed record ActionGridComponent : SduiComponent
{
    public string? SectionTitle { get; init; }
    public int Columns { get; init; } = 2;
    public required List<ActionTile> Items { get; init; }
}

public sealed record ActionTile(
    string Id,
    string Title,
    string Subtitle,
    string Icon, // Semantic icon key mapped to SF Symbols on iOS / Material Icons on Android
    string ActionUri,
    string? Badge = null
);

public sealed record CardListComponent : SduiComponent
{
    public required string SectionTitle { get; init; }
    public required List<CardRowItem> Items { get; init; }
}

public sealed record CardRowItem(
    string Id,
    string Title,
    string Subtitle,
    string Meta,
    string ActionUri
);

public sealed record NoticeComponent : SduiComponent
{
    public required string Title { get; init; }
    public required string Message { get; init; }
    public string Severity { get; init; } = "info"; // info | warning
    public string? ActionLabel { get; init; }
    public string? ActionUri { get; init; }
}

public sealed record SpacerComponent : SduiComponent
{
    public int HeightDp { get; init; } = 12;
}
