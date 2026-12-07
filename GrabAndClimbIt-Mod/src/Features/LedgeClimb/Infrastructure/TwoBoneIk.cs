// TwoBoneIk.cs - analytic two-bone arm IK that keeps the clip's elbow plane.

using GrabAndClimbIt.Core;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Features.LedgeClimb.Infrastructure;

/// <summary>
///     Analytic two-bone IK (upper arm, forearm, hand) after Daniel Holden's "simple two joint IK": the elbow bends in
///     the plane the animation already has, so the clip's elbow direction is kept. Runs on posed bones after the
///     Animator (LateUpdate). Allocation-free.
/// </summary>
internal static class TwoBoneIk
{
    private const float Epsilon = 0.001f;

    /// <summary>
    ///     Moves <paramref name="end" /> toward <paramref name="target" /> by rotating <paramref name="upper" /> and
    ///     <paramref name="lower" />. Expected outcome: the remaining distance (m) from the end bone to the target (0
    ///     when reachable).
    /// </summary>
    internal static float Solve(Transform upper, Transform lower, Transform end, Vector3 target)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("TwoBoneIk.Solve", RuleLog.StatusSeconds,
                $"TwoBoneIk.Solve(upper={upper}, lower={lower}, end={end}, target={target})");
        }

        Vector3 a = upper.position;
        Vector3 b = lower.position;
        Vector3 c = end.position;
        float lab = Vector3.Distance(a, b);
        float lcb = Vector3.Distance(b, c);
        float lat = Mathf.Clamp(Vector3.Distance(a, target), Epsilon, lab + lcb - Epsilon);

        float acAb0 = Angle(c - a, b - a);
        float baBc0 = Angle(a - b, c - b);
        float acAt0 = Angle(c - a, target - a);
        float acAb1 = Mathf.Acos(Mathf.Clamp((lcb * lcb - lab * lab - lat * lat) / (-2f * lab * lat), -1f, 1f));
        float baBc1 = Mathf.Acos(Mathf.Clamp((lat * lat - lab * lab - lcb * lcb) / (-2f * lab * lcb), -1f, 1f));

        var bendAxis = Vector3.Cross(c - a, b - a);
        if (bendAxis.sqrMagnitude < Epsilon * Epsilon)
        {
            bendAxis = Vector3.Cross(c - a, upper.forward); // arm straight: any plane through it
        }

        bendAxis.Normalize();
        var swingAxis = Vector3.Cross(c - a, target - a);
        bool swing = swingAxis.sqrMagnitude > Epsilon * Epsilon;

        Quaternion upperWorld = upper.rotation;
        Quaternion lowerWorld = lower.rotation;
        var r0 = Quaternion.AngleAxis((acAb1 - acAb0) * Mathf.Rad2Deg, Quaternion.Inverse(upperWorld) * bendAxis);
        var r1 = Quaternion.AngleAxis((baBc1 - baBc0) * Mathf.Rad2Deg, Quaternion.Inverse(lowerWorld) * bendAxis);
        Quaternion r2 = swing
            ? Quaternion.AngleAxis(acAt0 * Mathf.Rad2Deg, Quaternion.Inverse(upperWorld) * swingAxis.normalized)
            : Quaternion.identity;
        upper.localRotation *= r0 * r2;
        lower.localRotation *= r1;
        {
            float returnedAt46 = Vector3.Distance(end.position, target);
            if (RuleLog.IsOn())
            {
                ModLog.Every("TwoBoneIk.Solve:46", RuleLog.StatusSeconds,
                    $"TwoBoneIk.Solve: returns {returnedAt46} (line 46)");
            }

            return returnedAt46;
        }
    }

    private static float Angle(Vector3 from, Vector3 to)
    {
        float angle = Mathf.Acos(Mathf.Clamp(Vector3.Dot(from.normalized, to.normalized), -1f, 1f));
        if (ModLog.IsDue("TwoBoneIk.Angle", RuleLog.DetailSeconds))
        {
            ModLog.Every("TwoBoneIk.Angle", RuleLog.DetailSeconds,
                $"TwoBoneIk.Angle: returns {angle * Mathf.Rad2Deg:0.0}deg - from={from:F3}, to={to:F3}");
        }

        return angle;
    }
}
