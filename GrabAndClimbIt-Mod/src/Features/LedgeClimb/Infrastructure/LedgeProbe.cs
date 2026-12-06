using GrabAndClimbIt.Core;
using GrabAndClimbIt.Features.LedgeClimb.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Features.LedgeClimb.Infrastructure;

/// <summary>
/// Reads the world in front of the player into a <see cref="LedgeShape"/> with three physics queries (runs only on a jump press, never per frame):
/// 1) a knee-height ray toward the movement finds the wall, 2) a ray above the reach tells whether the wall goes on higher,
/// 3) a downward ray just behind the wall finds the top, 4) a capsule on the top checks that a standing player fits (D-006: every solid surface).
/// </summary>
internal static class LedgeProbe
{
    private const float KneeHeight = 0.6f;
    private const float TopProbeDepth = 0.25f;
    private const float AboveReach = 0.15f;
    private const float WallMargin = 0.5f;
    private const float StandRadius = 0.3f;
    private const float StandHeight = 1.8f;
    private const float SkinAboveTop = 0.05f;
    private const QueryTriggerInteraction NoTriggers = QueryTriggerInteraction.Ignore;
    private static int s_mask;

    /// <summary>Solid world layers, as Valheim's own ground ray uses them, without characters (the player's capsule must not count).</summary>
    private static int Mask => s_mask != 0
        ? s_mask
        : s_mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");

    /// <summary>Expected outcome: the shape found along <paramref name="direction"/>; geometry is filled when a wall and a top were hit.</summary>
    internal static LedgeShape Read(Vector3 feet, Vector3 direction, in LedgeLimits limits, out LedgeGeometry geometry)
    {
        if (RuleLog.IsOn()) ModLog.Every("LedgeProbe.Read", 2d, $"LedgeProbe.Read(feet={feet}, direction={direction}, limits={limits})");
        geometry = default;
        Vector3 dir = Flat(direction, Vector3.forward);
        float reach = limits.MaxWallDistance + WallMargin;
        if (!Physics.Raycast(feet + (Vector3.up * KneeHeight), dir, out RaycastHit wall, reach, Mask, NoTriggers))
        {
            { var returnedAt39 = new LedgeShape(false, 0f, 0f, 0f, false); if (RuleLog.IsOn()) ModLog.Every("LedgeProbe.Read:39", 2d, $"LedgeProbe.Read: returns {returnedAt39} (line 39)"); return returnedAt39; }
        }
        Vector3 normal = Flat(wall.normal, -dir);
        Vector3 inward = -normal;
        float wallDistance = Vector3.Dot(wall.point - feet, dir);
        float probeHeight = limits.MaxHeight + AboveReach;
        if (Physics.Raycast(feet + (Vector3.up * probeHeight), inward, wallDistance + WallMargin, Mask, NoTriggers))
        {
            { var returnedAt47 = new LedgeShape(true, wallDistance, float.PositiveInfinity, 0f, false); if (RuleLog.IsOn()) ModLog.Every("LedgeProbe.Read:47", 2d, $"LedgeProbe.Read: returns {returnedAt47} (line 47)"); return returnedAt47; }
        }
        Vector3 topStart = wall.point + (inward * TopProbeDepth);
        topStart.y = feet.y + probeHeight;
        if (!Physics.Raycast(topStart, Vector3.down, out RaycastHit top, probeHeight, Mask, NoTriggers))
        {
            { var returnedAt53 = new LedgeShape(true, wallDistance, 0f, 0f, false); if (RuleLog.IsOn()) ModLog.Every("LedgeProbe.Read:53", 2d, $"LedgeProbe.Read: returns {returnedAt53} (line 53)"); return returnedAt53; }
        }
        bool headroom = !Physics.CheckCapsule(
            top.point + (Vector3.up * (StandRadius + SkinAboveTop)),
            top.point + (Vector3.up * (StandHeight - StandRadius)),
            StandRadius, Mask, NoTriggers);
        geometry = new LedgeGeometry(wall.point, normal, top.point);
        { var returnedAt60 = new LedgeShape(true, wallDistance, top.point.y - feet.y, top.normal.y, headroom); if (RuleLog.IsOn()) ModLog.Every("LedgeProbe.Read:60", 2d, $"LedgeProbe.Read: returns {returnedAt60} (line 60)"); return returnedAt60; }
    }

    private static Vector3 Flat(Vector3 v, Vector3 fallback)
    {
        if (RuleLog.IsOn()) ModLog.Every("LedgeProbe.Flat", 2d, $"LedgeProbe.Flat(v={v}, fallback={fallback})");
        v.y = 0f;
        { var returnedAt67 = v.sqrMagnitude > 1e-4f ? v.normalized : fallback; if (RuleLog.IsOn()) ModLog.Every("LedgeProbe.Flat:67", 2d, $"LedgeProbe.Flat: returns {returnedAt67} (line 67)"); return returnedAt67; }
    }
}
