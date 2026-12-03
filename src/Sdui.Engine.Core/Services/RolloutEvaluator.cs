using System.Security.Cryptography;
using System.Text;

namespace Sdui.Engine.Core.Services;

public interface IRolloutEvaluator
{
    int GetBucket(string deviceId, string experimentKey);
    bool IsEligible(string deviceId, string experimentKey, int rolloutPercentage);
}

/// <summary>
/// Deterministic percentage rollout evaluator using SHA-256 hashing.
/// Ensures the same DeviceId consistently receives the same UI variant across requests.
/// </summary>
public sealed class DeterministicRolloutEvaluator : IRolloutEvaluator
{
    public int GetBucket(string deviceId, string experimentKey)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            deviceId = "anonymous-device";

        var input = $"{experimentKey.Trim().ToLowerInvariant()}:{deviceId.Trim().ToLowerInvariant()}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));

        // Use first 4 bytes to compute uniform bucket 0..99
        uint value = BitConverter.ToUInt32(hash, 0);
        return (int)(value % 100);
    }

    public bool IsEligible(string deviceId, string experimentKey, int rolloutPercentage)
    {
        if (rolloutPercentage >= 100) return true;
        if (rolloutPercentage <= 0) return false;

        var bucket = GetBucket(deviceId, experimentKey);
        return bucket < rolloutPercentage;
    }
}
