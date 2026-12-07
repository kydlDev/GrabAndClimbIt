// LedgeGeometry.cs - the world positions of a probed ledge: wall hit, facing and top point.

using GrabAndClimbIt.Core;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Features.LedgeClimb.Infrastructure;

/// <summary>
///     World positions of a probed ledge: where the wall was hit, which way it faces, and the top point the player
///     climbs onto.
/// </summary>
internal readonly struct LedgeGeometry
{
    internal LedgeGeometry(Vector3 wallPoint, Vector3 wallNormal, Vector3 topPoint)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("LedgeGeometry.LedgeGeometry", RuleLog.StatusSeconds,
                $"LedgeGeometry.LedgeGeometry(wallPoint={wallPoint}, wallNormal={wallNormal}, topPoint={topPoint})");
        }

        WallPoint = wallPoint;
        WallNormal = wallNormal;
        TopPoint = topPoint;
    }

    /// <summary>Where the knee-height ray hit the wall.</summary>
    internal Vector3 WallPoint { get; }

    /// <summary>
    ///     The wall's facing, flattened to horizontal and normalised (points out of the wall, toward the player).
    /// </summary>
    internal Vector3 WallNormal { get; }

    /// <summary>Where the downward ray hit the ledge top.</summary>
    internal Vector3 TopPoint { get; }

    /// <summary>The edge point above the wall hit, at top height (the palms go here, T-005).</summary>
    internal Vector3 EdgePoint => new(WallPoint.x, TopPoint.y, WallPoint.z);

    public override string ToString()
    {
        string text = $"wall={WallPoint:F2}, normal={WallNormal:F2}, top={TopPoint:F2}";
        if (ModLog.IsDue("LedgeGeometry.ToString", RuleLog.DetailSeconds))
        {
            ModLog.Every("LedgeGeometry.ToString", RuleLog.DetailSeconds, $"LedgeGeometry.ToString: returns {text}");
        }

        return text;
    }
}
