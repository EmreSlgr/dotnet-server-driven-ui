using FluentAssertions;
using Sdui.Engine.Core.Models;
using Sdui.Engine.Core.Services;
using Xunit;

namespace Sdui.Engine.Tests;

public class ScreenResolverTests
{
    private readonly DeterministicRolloutEvaluator _rolloutEvaluator = new();
    private readonly ScreenResolver _resolver;

    public ScreenResolverTests()
    {
        _resolver = new ScreenResolver(_rolloutEvaluator);
    }

    [Theory]
    [InlineData("1.0.0", 1, 0, 0)]
    [InlineData("v2.4.1", 2, 4, 1)]
    [InlineData("3.2", 3, 2, 0)]
    [InlineData("2.1.0-beta.1", 2, 1, 0)]
    public void AppVersion_TryParse_ShouldParseValidSemVerStrings(string raw, int major, int minor, int patch)
    {
        var ok = AppVersion.TryParse(raw, out var version);

        ok.Should().BeTrue();
        version.Major.Should().Be(major);
        version.Minor.Should().Be(minor);
        version.Patch.Should().Be(patch);
    }

    [Fact]
    public void Resolve_ShouldFilterComponentsByTargetPlatform()
    {
        var definition = new ScreenDefinition
        {
            ScreenKey = "test",
            Title = "Test",
            Description = "Platform test",
            Components =
            [
                new NoticeComponent { Id = "ios_only", Title = "iOS", Message = "Apple", TargetPlatforms = [MobilePlatform.Ios] },
                new NoticeComponent { Id = "android_only", Title = "Android", Message = "Google", TargetPlatforms = [MobilePlatform.Android] },
                new NoticeComponent { Id = "shared", Title = "Shared", Message = "All" }
            ]
        };

        var iosResult = _resolver.Resolve(definition, new ClientContext(MobilePlatform.Ios, new AppVersion(2, 0, 0), "dev-1"));
        var androidResult = _resolver.Resolve(definition, new ClientContext(MobilePlatform.Android, new AppVersion(2, 0, 0), "dev-1"));

        iosResult.Components.Select(c => c.Id).Should().BeEquivalentTo(["ios_only", "shared"]);
        androidResult.Components.Select(c => c.Id).Should().BeEquivalentTo(["android_only", "shared"]);
    }

    [Fact]
    public void Resolve_WhenClientBelowMinVersion_ShouldReplaceWithFallbackComponent()
    {
        var definition = new ScreenDefinition
        {
            ScreenKey = "home",
            Title = "Home",
            Description = "Version negotiation",
            Components =
            [
                new CardListComponent
                {
                    Id = "v2_feature",
                    MinVersion = "2.0.0",
                    SectionTitle = "Telemetry",
                    Items = [new CardRowItem("1", "Latency", "0ms", "OK", "app://ok")],
                    FallbackComponent = new NoticeComponent
                    {
                        Id = "v1_fallback",
                        Title = "Update Available",
                        Message = "Please update to 2.0.0"
                    }
                }
            ]
        };

        var legacyResult = _resolver.Resolve(definition, new ClientContext(MobilePlatform.Ios, new AppVersion(1, 5, 0), "dev-1"));
        var modernResult = _resolver.Resolve(definition, new ClientContext(MobilePlatform.Ios, new AppVersion(2, 0, 0), "dev-1"));

        legacyResult.Components.Should().ContainSingle().Which.Id.Should().Be("v1_fallback");
        legacyResult.Diagnostics.Should().ContainSingle(d => d.Outcome == "ReplacedWithFallback");

        modernResult.Components.Should().ContainSingle().Which.Id.Should().Be("v2_feature");
        modernResult.Diagnostics.Should().ContainSingle(d => d.Outcome == "Included");
    }

    [Fact]
    public void Resolve_WhenClientExceedsMaxVersion_ShouldOmitDeprecatedComponent()
    {
        var definition = new ScreenDefinition
        {
            ScreenKey = "legacy",
            Title = "Legacy",
            Description = "Deprecation check",
            Components =
            [
                new NoticeComponent
                {
                    Id = "legacy_notice",
                    MaxVersion = "1.9.9",
                    Title = "Old Sync",
                    Message = "15 min cache"
                }
            ]
        };

        var v1Result = _resolver.Resolve(definition, new ClientContext(MobilePlatform.Android, new AppVersion(1, 8, 0), "dev-1"));
        var v2Result = _resolver.Resolve(definition, new ClientContext(MobilePlatform.Android, new AppVersion(2, 0, 0), "dev-1"));

        v1Result.Components.Should().ContainSingle();
        v2Result.Components.Should().BeEmpty();
        v2Result.Diagnostics.Should().ContainSingle(d => d.Outcome == "OmittedVersion");
    }

    [Fact]
    public void RolloutEvaluator_ShouldBeDeterministicForSameDeviceAndExperiment()
    {
        var bucket1 = _rolloutEvaluator.GetBucket("iphone-emre-001", "service_promo_q4");
        var bucket2 = _rolloutEvaluator.GetBucket("IPHONE-EMRE-001", "SERVICE_PROMO_Q4");

        bucket1.Should().Be(bucket2);
        bucket1.Should().BeInRange(0, 99);
    }

    [Fact]
    public void Resolve_ShouldComputeStableETagAndInvalidateOnRevisionChange()
    {
        var store = new InMemoryScreenCatalogStore();
        var def1 = store.GetByKey("home")!;
        var ctx = new ClientContext(MobilePlatform.Ios, new AppVersion(2, 0, 0), "dev-stable");

        var res1 = _resolver.Resolve(def1, ctx);
        var res2 = _resolver.Resolve(def1, ctx);

        res1.ETag.Should().Be(res2.ETag);

        var updated = store.Upsert("home", def1.Title, def1.Description, def1.Components);
        var res3 = _resolver.Resolve(updated, ctx);

        res3.ETag.Should().NotBe(res1.ETag);
    }
}
