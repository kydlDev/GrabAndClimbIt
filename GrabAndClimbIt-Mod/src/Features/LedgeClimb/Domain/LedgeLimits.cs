// LedgeLimits.cs - the height and reach limits a ledge must meet to be climbed (D-018).

using GrabAndClimbIt.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
///     The limits a ledge must meet (D-018, user 2026-12-07): its top 1.8..3.8 m above the ground; from the ground a
///     press reaches what a normal jump reaches (~3.0 m above the feet), higher tops need a press in the air (the
///     wall-contact double jump) with the edge within the hands' reach. Built from the Tunables in ModSettings at each
///     probe.
/// </summary>
internal readonly struct LedgeLimits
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
}
