// ReachTiming.cs - how long the reach before the grip may last (D-018).

using System;
using GrabAndClimbIt.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
///     How long the reach before the grip lasts (D-018): seconds per metre of way to the ledge, capped. Built from the
///     Tunables in ModSettings at each climb start.
/// </summary>
internal readonly struct ReachTiming : IEquatable<ReachTiming>
{
    internal ReachTiming(float secondsPerMetre, float maxSeconds)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ReachTiming.ReachTiming", RuleLog.StatusSeconds,
                $"ReachTiming.ReachTiming(secondsPerMetre={secondsPerMetre}, maxSeconds={maxSeconds})");
        }

        SecondsPerMetre = secondsPerMetre;
        MaxSeconds = maxSeconds;
    }

    /// <summary>Reach time per metre of way from the hands to the edge (s/m).</summary>
    internal float SecondsPerMetre { get; }

    /// <summary>Longest reach, however far the edge is (s).</summary>
    internal float MaxSeconds { get; }

    public override string ToString()
    {
        string text = $"reach={SecondsPerMetre:0.00}s/m, max={MaxSeconds:0.00}s";
        if (RuleLog.Due("ReachTiming.ToString", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ReachTiming.ToString", RuleLog.DetailSeconds, $"ReachTiming.ToString: returns {text}");
        }

        return text;
    }

    /// <summary>Same values in every property (value equality, S3898).</summary>
    public bool Equals(ReachTiming other)
    {
        bool same = (SecondsPerMetre, MaxSeconds).Equals((other.SecondsPerMetre, other.MaxSeconds));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ReachTiming.Equals", RuleLog.DetailSeconds, $"ReachTiming.Equals: returns {same}");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is ReachTiming other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ReachTiming.Equals(object)", RuleLog.DetailSeconds,
                $"ReachTiming.Equals(object): returns {same}");
        }

        return same;
    }

    public override int GetHashCode()
    {
        int hash = (SecondsPerMetre, MaxSeconds).GetHashCode();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ReachTiming.GetHashCode", RuleLog.DetailSeconds, $"ReachTiming.GetHashCode: returns {hash}");
        }

        return hash;
    }

    public static bool operator ==(ReachTiming left, ReachTiming right)
    {
        bool same = left.Equals(right);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ReachTiming.operator==", RuleLog.DetailSeconds, $"ReachTiming.operator==: returns {same}");
        }

        return same;
    }

    public static bool operator !=(ReachTiming left, ReachTiming right)
    {
        bool differ = !left.Equals(right);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ReachTiming.operator!=", RuleLog.DetailSeconds, $"ReachTiming.operator!=: returns {differ}");
        }

        return differ;
    }
}
