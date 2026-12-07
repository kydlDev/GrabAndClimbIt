// LedgeShape.cs - what the physics probe found in front of the player, as pure data.

using GrabAndClimbIt.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
///     What the physics probe found in front of the player at a jump press. Pure data (no Unity types) so
///     <see cref="LedgeRules" /> stays unit-testable. Heights are measured from the player's feet, distances along the
///     probe direction, all in metres.
/// </summary>
internal readonly struct LedgeShape
{
    internal LedgeShape(bool wallHit, float wallDistance, float topHeight, float topNormalY, bool headroomFree)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeShape.LedgeShape", RuleLog.StatusSeconds,
                $"LedgeShape.LedgeShape(wallHit={wallHit}, wallDistance={wallDistance}, topHeight={topHeight}, " +
                $"topNormalY={topNormalY}, headroomFree={headroomFree})");
        }

        WallHit = wallHit;
        WallDistance = wallDistance;
        TopHeight = topHeight;
        TopNormalY = topNormalY;
        HeadroomFree = headroomFree;
    }

    /// <summary>A solid surface is in front of the player at knee height.</summary>
    internal bool WallHit { get; }

    /// <summary>Horizontal distance from the player to that surface (m).</summary>
    internal float WallDistance { get; }

    /// <summary>
    ///     Height of the walkable top above the feet (m); <see cref="float.PositiveInfinity" /> when the surface
    ///     continues above the reach.
    /// </summary>
    internal float TopHeight { get; }

    /// <summary>Up component of the top's surface normal (1 = flat, 0 = vertical).</summary>
    internal float TopNormalY { get; }

    /// <summary>A standing player fits on the top (nothing solid in the capsule above it).</summary>
    internal bool HeadroomFree { get; }

    public override string ToString()
    {
        string text =
            $"wall={WallHit}, wallDist={WallDistance:0.00}m, top={TopHeight:0.00}m, topNormalY={TopNormalY:0.00}, " +
            $"headroom={HeadroomFree}";
        if (RuleLog.Due("LedgeShape.ToString", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LedgeShape.ToString", RuleLog.DetailSeconds, $"LedgeShape.ToString: returns {text}");
        }

        return text;
    }
}
