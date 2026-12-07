// LedgeProbe.cs - reads the world in front of the player into a LedgeShape at a jump press.

using GrabAndClimbIt.Core;
using GrabAndClimbIt.Features.LedgeClimb.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Features.LedgeClimb.Infrastructure;

/// <summary>
///     Reads the world in front of the player into a <see cref="LedgeShape" /> (runs only on a jump press, never per
///     frame; D-006 every solid surface):
///     1) a knee-height ray toward the movement finds the wall, 2) a ray above the reach tells whether the wall goes on
///     higher, 3) downward rays at growing depths behind the wall find the first top flat enough to stand on (a slanted
///     rock face is skipped, not taken for the top), 4) a ray just below that top finds the lip the palms grab, 5) a
///     capsule on the top, lifted by the slope, checks that a standing player fits. <see cref="HeightAboveGround" />
///     measures the ground under the feet, so heights are right in the middle of a jump (D-018).
/// </summary>
internal static class LedgeProbe
{
    private const float KneeHeight = 0.6f;
    private const float AboveReach = 0.15f;
    private const float WallMargin = 0.5f;
    private const float StandRadius = 0.3f;
    private const float StandHeight = 1.8f;
    private const float SkinAboveTop = 0.05f;
    private const float LipBelowTop = 0.08f;

    // how far past the top point the lip ray still looks (m)
    private const float LipMargin = 0.1f;
    private const float MaxGroundDrop = 6f;
    private const QueryTriggerInteraction NoTriggers = QueryTriggerInteraction.Ignore;
    private static readonly float[] TopDepths = { 0.25f, 0.4f, 0.55f, 0.7f, 0.85f, 1.0f };
    private static int s_mask;

    /// <summary>
    ///     Solid world layers, as Valheim's own ground ray uses them, without characters (the player's capsule must not
    ///     count).
    /// </summary>
    private static int Mask
    {
        get
        {
            if (s_mask == 0)
            {
                s_mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
            }

            return s_mask;
        }
    }

    /// <summary>
    ///     Expected outcome: how far the feet are above the solid ground below them (m); 0 standing;
    ///     <see cref="MaxGroundDrop" /> over a deeper drop.
    /// </summary>
    internal static float HeightAboveGround(Vector3 feet)
    {
        float height = Physics.Raycast(feet + Vector3.up * 0.1f, Vector3.down, out RaycastHit ground,
            MaxGroundDrop + 0.1f, Mask, NoTriggers)
            ? Mathf.Max(0f, feet.y - ground.point.y)
            : MaxGroundDrop;
        if (RuleLog.IsOn())
        {
            ModLog.Every("LedgeProbe.HeightAboveGround", RuleLog.StatusSeconds,
                $"LedgeProbe.HeightAboveGround: returns {height:0.00}m - feet={feet:F2}");
        }

        return height;
    }

    /// <summary>
    ///     The lip the palms grab: the face just below the top, seen from the player (on a slanted face it is deeper
    ///     than the knee hit). Expected outcome: the lip point (the knee hit when the face is not found);
    ///     <paramref name="normal" /> becomes the lip's facing when found.
    /// </summary>
    private static Vector3 Lip(Vector3 feet, Vector3 topPoint, Vector3 inward, Vector3 kneeHit, ref Vector3 normal)
    {
        var lipStart = new Vector3(feet.x, topPoint.y - LipBelowTop, feet.z);
        float lipReach = Vector3.Dot(topPoint - lipStart, inward) + LipMargin;
        Vector3 lipPoint = kneeHit;
        if (lipReach > 0f && Physics.Raycast(lipStart, inward, out RaycastHit lip, lipReach, Mask, NoTriggers))
        {
            lipPoint = lip.point;
            normal = Flat(lip.normal, normal);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("LedgeProbe.Lip", RuleLog.StatusSeconds,
                $"LedgeProbe.Lip: returns {lipPoint:F2} - knee hit {kneeHit:F2}, reach {lipReach:0.00}m");
        }

        return lipPoint;
    }

    /// <summary>Expected outcome: true when a standing player fits on <paramref name="top" />.</summary>
    private static bool HeadroomFree(RaycastHit top)
    {
        float clearance = LedgeRules.StandClearance(top.normal.y, StandRadius, SkinAboveTop);
        bool free = !Physics.CheckCapsule(
            top.point + Vector3.up * (StandRadius + clearance),
            top.point + Vector3.up * (StandHeight - StandRadius + clearance),
            StandRadius, Mask, NoTriggers);
        if (RuleLog.IsOn())
        {
            ModLog.Every("LedgeProbe.HeadroomFree", RuleLog.StatusSeconds,
                $"LedgeProbe.HeadroomFree: returns {free} - top {top.point:F2}, clearance {clearance:0.00}m");
        }

        return free;
    }

    /// <summary>
    ///     Expected outcome: the shape found along <paramref name="direction" /> within
    ///     <paramref name="reachAboveFeet" /> m above the feet; geometry (lip, facing, top) is filled when a wall and a
    ///     top were hit.
    /// </summary>
    internal static LedgeShape Read(Vector3 feet, Vector3 direction, float reachAboveFeet, in LedgeLimits limits,
        out LedgeGeometry geometry)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("LedgeProbe.Read", RuleLog.StatusSeconds,
                $"LedgeProbe.Read(feet={feet:F2}, direction={direction:F2}, reach={reachAboveFeet:0.00}m, " +
                $"limits={limits})");
        }

        geometry = default;
        Vector3 dir = Flat(direction, Vector3.forward);
        if (!Physics.Raycast(feet + Vector3.up * KneeHeight, dir, out RaycastHit wall,
                limits.MaxWallDistance + WallMargin, Mask, NoTriggers))
        {
            var shape = new LedgeShape(false, 0f, 0f, 0f, false);
            if (RuleLog.IsOn())
            {
                ModLog.Every("LedgeProbe.Read:result", RuleLog.StatusSeconds,
                    $"LedgeProbe.Read: returns {shape} - " + "no wall at knee height");
            }

            return shape;
        }

        Vector3 normal = Flat(wall.normal, -dir);
        Vector3 inward = -normal;
        float wallDistance = Vector3.Dot(wall.point - feet, dir);
        float probeHeight = reachAboveFeet + AboveReach;
        if (Physics.Raycast(feet + Vector3.up * probeHeight, inward, wallDistance + WallMargin, Mask, NoTriggers))
        {
            var shape = new LedgeShape(true, wallDistance, float.PositiveInfinity, 0f, false);
            if (RuleLog.IsOn())
            {
                ModLog.Every("LedgeProbe.Read:result", RuleLog.StatusSeconds,
                    $"LedgeProbe.Read: returns {shape} - " + $"the wall goes on above {probeHeight:0.00}m");
            }

            return shape;
        }

        if (!FindTop(wall.point, inward, feet.y + probeHeight, probeHeight, limits.MinTopNormalY, out RaycastHit top,
                out float depth))
        {
            var shape = new LedgeShape(true, wallDistance, 0f, 0f, false);
            if (RuleLog.IsOn())
            {
                ModLog.Every("LedgeProbe.Read:result", RuleLog.StatusSeconds,
                    $"LedgeProbe.Read: returns {shape} - " + "no top behind the wall");
            }

            return shape;
        }

        Vector3 lipPoint = Lip(feet, top.point, inward, wall.point, ref normal);
        float lipDistance = Mathf.Max(wallDistance, Vector3.Dot(lipPoint - feet, inward));
        bool headroom = HeadroomFree(top);
        geometry = new LedgeGeometry(lipPoint, normal, top.point);
        var found = new LedgeShape(true, lipDistance, top.point.y - feet.y, top.normal.y, headroom);
        if (RuleLog.IsOn())
        {
            ModLog.Every("LedgeProbe.Read:found", RuleLog.StatusSeconds,
                $"LedgeProbe.Read: returns {found} - top at depth {depth:0.00}m, lip {lipPoint:F2}, knee " +
                $"wall {wallDistance:0.00}m, headroom {headroom}");
        }

        return found;
    }

    /// <summary>
    ///     Downward rays at growing depths behind the wall; the first top flat enough to stand on wins, else the first
    ///     top hit (it is then too steep). Expected outcome: true with the hit and its depth when any top was hit.
    /// </summary>
    private static bool FindTop(Vector3 wallPoint, Vector3 inward, float fromY, float length, float minNormalY,
        out RaycastHit top, out float depth)
    {
        top = default;
        depth = 0f;
        bool any = false;
        foreach (float d in TopDepths)
        {
            Vector3 start = wallPoint + inward * d;
            start.y = fromY;
            if (!Physics.Raycast(start, Vector3.down, out RaycastHit hit, length, Mask, NoTriggers))
            {
                continue;
            }

            if (!any)
            {
                top = hit;
                depth = d;
                any = true;
            }

            if (hit.normal.y >= minNormalY)
            {
                top = hit;
                depth = d;
                break;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("LedgeProbe.FindTop", RuleLog.StatusSeconds,
                $"LedgeProbe.FindTop: returns {any} - top={(any ? top.point.ToString("F2") : "<none>")}, " +
                $"normalY={(any ? top.normal.y.ToString("0.00") : "-")}, depth={depth:0.00}m");
        }

        return any;
    }

    private static Vector3 Flat(Vector3 v, Vector3 fallback)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("LedgeProbe.Flat", RuleLog.StatusSeconds, $"LedgeProbe.Flat(v={v}, fallback={fallback})");
        }

        v.y = 0f;
        {
            Vector3 returnedAt67 = v.sqrMagnitude > 1e-4f ? v.normalized : fallback;
            if (RuleLog.IsOn())
            {
                ModLog.Every("LedgeProbe.Flat:67", RuleLog.StatusSeconds,
                    $"LedgeProbe.Flat: returns {returnedAt67} (line 67)");
            }

            return returnedAt67;
        }
    }
}
