// LedgeLimits.cs - the height and reach limits a ledge must meet to be climbed (D-018).

using System;
using GrabAndClimbIt.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
///     The limits a ledge must meet (D-018, user 2026-12-07): its top 1.8..3.8 m above the ground; from the ground a
///     press reaches what a normal jump reaches (~3.0 m above the feet), higher tops need a press in the air (the
///     wall-contact double jump) with the edge within the hands' reach. Built from the Tunables in ModSettings at each
///     probe.
/// </summary>
internal readonly struct LedgeLimits : IEquatable<LedgeLimits>
{
    internal LedgeLimits(float minHeight, float maxHeight, float maxGroundReach, float maxAirReach, float minAirReach,
        float maxWallDistance,
        float minTopNormalY, float minForwardInput)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeLimits.LedgeLimits", RuleLog.StatusSeconds,
                $"LedgeLimits.LedgeLimits(minHeight={minHeight}, maxHeight={maxHeight}, " +
                $"maxGroundReach={maxGroundReach}, maxAirReach={maxAirReach}, minAirReach={minAirReach}, " +
                $"maxWallDistance={maxWallDistance}, minTopNormalY={minTopNormalY}, " +
                $"minForwardInput={minForwardInput})");
        }

        MinHeight = minHeight;
        MaxHeight = maxHeight;
        MaxGroundReach = maxGroundReach;
        MaxAirReach = maxAirReach;
        MinAirReach = minAirReach;
        MaxWallDistance = maxWallDistance;
        MinTopNormalY = minTopNormalY;
        MinForwardInput = minForwardInput;
    }

    /// <summary>Lower tops are left to the vanilla jump (m above the ground).</summary>
    internal float MinHeight { get; }

    /// <summary>Highest top that can be grabbed at all (m above the ground).</summary>
    internal float MaxHeight { get; }

    /// <summary>From the ground: highest top a normal jump brings the palms to (m above the feet).</summary>
    internal float MaxGroundReach { get; }

    /// <summary>In the air: highest top the palms reach from where the feet are now (m above the feet).</summary>
    internal float MaxAirReach { get; }

    /// <summary>In the air: a top lower than this above the feet is landed on, not grabbed (m).</summary>
    internal float MinAirReach { get; }

    /// <summary>Farthest wall the player can grab from (m).</summary>
    internal float MaxWallDistance { get; }

    /// <summary>Flattest allowed top: up component of its normal (0.7 = about 45 degrees).</summary>
    internal float MinTopNormalY { get; }

    /// <summary>Share of the movement input that must point forward (0..1).</summary>
    internal float MinForwardInput { get; }

    public override string ToString()
    {
        string text =
            $"height={MinHeight:0.00}..{MaxHeight:0.00}m, groundReach<={MaxGroundReach:0.00}m, " +
            $"airReach={MinAirReach:0.00}..{MaxAirReach:0.00}m, wallDist<={MaxWallDistance:0.00}m, " +
            $"topNormalY>={MinTopNormalY:0.00}, forward>={MinForwardInput:0.00}";
        if (RuleLog.Due("LedgeLimits.ToString", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LedgeLimits.ToString", RuleLog.DetailSeconds, $"LedgeLimits.ToString: returns {text}");
        }

        return text;
    }

    /// <summary>Same values in every property (value equality, S3898).</summary>
    public bool Equals(LedgeLimits other)
    {
        bool same =
            (MinHeight, MaxHeight, MaxGroundReach, MaxAirReach, MinAirReach, MaxWallDistance, MinTopNormalY,
                MinForwardInput).Equals((other.MinHeight, other.MaxHeight, other.MaxGroundReach, other.MaxAirReach,
                other.MinAirReach, other.MaxWallDistance, other.MinTopNormalY, other.MinForwardInput));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeLimits.Equals", RuleLog.DetailSeconds, $"LedgeLimits.Equals: returns {same}");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is LedgeLimits other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeLimits.Equals(object)", RuleLog.DetailSeconds,
                $"LedgeLimits.Equals(object): returns {same}");
        }

        return same;
    }

    public override int GetHashCode()
    {
        int hash = (MinHeight, MaxHeight, MaxGroundReach, MaxAirReach, MinAirReach, MaxWallDistance, MinTopNormalY,
            MinForwardInput).GetHashCode();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeLimits.GetHashCode", RuleLog.DetailSeconds, $"LedgeLimits.GetHashCode: returns {hash}");
        }

        return hash;
    }

    public static bool operator ==(LedgeLimits left, LedgeLimits right)
    {
        bool same = left.Equals(right);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeLimits.operator==", RuleLog.DetailSeconds, $"LedgeLimits.operator==: returns {same}");
        }

        return same;
    }

    public static bool operator !=(LedgeLimits left, LedgeLimits right)
    {
        bool differ = !left.Equals(right);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeLimits.operator!=", RuleLog.DetailSeconds, $"LedgeLimits.operator!=: returns {differ}");
        }

        return differ;
    }
}
