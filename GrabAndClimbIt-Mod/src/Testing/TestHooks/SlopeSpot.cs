// SlopeSpot.cs - the best spot found so far for the hillSpot hook: the slope closest to the asked angle.
// kydl:test-only - keeps the best slope spot of HillHooks.hillSpot

using System;
using GrabAndClimbIt.Core;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Testing.TestHooks;

/// <summary>
///     The spot whose uphill slope over the next metre is closest to the asked angle, among every spot tried: where it
///     is (the lower end of that metre), which way is uphill, and its angle.
/// </summary>
internal sealed class SlopeSpot
{
    private readonly float _degrees;
    private float _err = float.MaxValue;

    internal SlopeSpot(Vector3 start, float degrees)
    {
        _degrees = degrees;
        At = start;
        Dir = Vector3.forward;
        ModLog.Verbose($"SlopeSpot: looking for {degrees:0} deg from {start:F1}");
    }

    /// <summary>The lower end of the best metre (ground height in y).</summary>
    internal Vector3 At { get; private set; }

    /// <summary>Uphill along the best metre (flat, unit length).</summary>
    internal Vector3 Dir { get; private set; }

    /// <summary>The best metre's slope in degrees.</summary>
    internal float Angle { get; private set; }

    /// <summary>
    ///     Tries the metre from <paramref name="at" /> toward the hill's centre (against <paramref name="outward" />):
    ///     a pit rises away from the centre, so the spot faces whichever way goes up. Keeps it when it is closer to the
    ///     asked angle.
    /// </summary>
    internal void Try(Vector3 at, Vector3 outward)
    {
        if (!HillHooks.Ground(at.x, at.z, out float y0) ||
            !HillHooks.Ground(at.x - outward.x, at.z - outward.z, out float y1))
        {
            return;
        }

        float rise = y1 - y0;
        float angle = Mathf.Atan(Math.Abs(rise)) * Mathf.Rad2Deg;
        float err = Math.Abs(angle - _degrees);
        if (err < _err)
        {
            _err = err;
            Angle = angle;
            At = rise >= 0f ? new Vector3(at.x, y0, at.z) : new Vector3(at.x - outward.x, y1, at.z - outward.z);
            Dir = rise >= 0f ? -outward : outward;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("SlopeSpot.Try", RuleLog.DetailSeconds,
                $"SlopeSpot.Try: {at:F1} slope {angle:0} deg, best {Angle:0} deg at {At:F1}");
        }
    }
}
