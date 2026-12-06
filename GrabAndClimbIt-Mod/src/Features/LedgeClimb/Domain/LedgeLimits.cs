using GrabAndClimbIt.Core;
namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>The limits a ledge must meet (D-005: up to arm's reach, ~2.2 m). Built from the Tunables in ModSettings at each probe.</summary>
internal readonly struct LedgeLimits
{
    internal LedgeLimits(float minHeight, float maxHeight, float maxWallDistance, float minTopNormalY, float minForwardInput)
    {
        if (RuleLog.IsOn()) RuleLog.Every("LedgeLimits.LedgeLimits", 2d, $"LedgeLimits.LedgeLimits(minHeight={minHeight}, maxHeight={maxHeight}, maxWallDistance={maxWallDistance}, minTopNormalY={minTopNormalY}, minForwardInput={minForwardInput})");
        MinHeight = minHeight;
        MaxHeight = maxHeight;
        MaxWallDistance = maxWallDistance;
        MinTopNormalY = minTopNormalY;
        MinForwardInput = minForwardInput;
    }

    /// <summary>Lower tops are left to the vanilla jump (m above the feet).</summary>
    internal float MinHeight { get; }

    /// <summary>Highest top the palms can reach in a jump (m above the feet).</summary>
    internal float MaxHeight { get; }

    /// <summary>Farthest wall the player can grab from (m).</summary>
    internal float MaxWallDistance { get; }

    /// <summary>Flattest allowed top: up component of its normal (0.7 = about 45 degrees).</summary>
    internal float MinTopNormalY { get; }

    /// <summary>Share of the movement input that must point forward (0..1).</summary>
    internal float MinForwardInput { get; }

    public override string ToString() =>
        $"height={MinHeight:0.00}..{MaxHeight:0.00}m, wallDist<={MaxWallDistance:0.00}m, topNormalY>={MinTopNormalY:0.00}, forward>={MinForwardInput:0.00}";
}
