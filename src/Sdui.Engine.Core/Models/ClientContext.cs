using System.Text.Json.Serialization;

namespace Sdui.Engine.Core.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MobilePlatform
{
    Ios,
    Android,
    Web
}

/// <summary>
/// Semantic version value object (Major.Minor.Patch) for client capability negotiation.
/// </summary>
public readonly record struct AppVersion(int Major, int Minor, int Patch) : IComparable<AppVersion>
{
    public static AppVersion Default => new(1, 0, 0);

    public static bool TryParse(string? raw, out AppVersion version)
    {
        version = Default;
        if (string.IsNullOrWhiteSpace(raw))
            return false;

        var cleaned = raw.Trim().TrimStart('v', 'V');
        var preReleaseIndex = cleaned.IndexOf('-');
        if (preReleaseIndex >= 0)
            cleaned = cleaned[..preReleaseIndex];

        var parts = cleaned.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length is < 2 or > 3)
            return false;

        if (!int.TryParse(parts[0], out var major) || major < 0)
            return false;
        if (!int.TryParse(parts[1], out var minor) || minor < 0)
            return false;

        var patch = 0;
        if (parts.Length == 3 && (!int.TryParse(parts[2], out patch) || patch < 0))
            return false;

        version = new AppVersion(major, minor, patch);
        return true;
    }

    public static AppVersion ParseOrDefault(string? raw) =>
        TryParse(raw, out var version) ? version : Default;

    public int CompareTo(AppVersion other)
    {
        var majorCmp = Major.CompareTo(other.Major);
        if (majorCmp != 0) return majorCmp;

        var minorCmp = Minor.CompareTo(other.Minor);
        return minorCmp != 0 ? minorCmp : Patch.CompareTo(other.Patch);
    }

    public static bool operator <(AppVersion left, AppVersion right) => left.CompareTo(right) < 0;
    public static bool operator >(AppVersion left, AppVersion right) => left.CompareTo(right) > 0;
    public static bool operator <=(AppVersion left, AppVersion right) => left.CompareTo(right) <= 0;
    public static bool operator >=(AppVersion left, AppVersion right) => left.CompareTo(right) >= 0;

    public override string ToString() => $"{Major}.{Minor}.{Patch}";
}

public sealed record ClientContext(
    MobilePlatform Platform,
    AppVersion AppVersion,
    string DeviceId,
    string Locale = "tr"
);
