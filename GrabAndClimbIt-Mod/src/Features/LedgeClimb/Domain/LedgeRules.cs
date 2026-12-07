// LedgeRules.cs - the pure decision whether a jump press becomes a ledge climb.

using System;
using GrabAndClimbIt.Core;
using KydlCore.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
///     Decides whether a jump press becomes a ledge climb (D-004, D-006, D-008, D-018). Pure: facts in, decision out;
///     every branch is unit-tested (tests/Unit/LedgeRulesTests.cs). The checks run in priority order and the first
///     failing one names the reason. Heights: the top's height above the ground below the player decides the climb
///     range; the top's height above the feet decides the reach (a normal jump from the ground, the hands from where
///     the player is in the air).
/// </summary>
internal static class LedgeRules
{
    internal const string Busy = "player busy";
    internal const string NoForwardInput = "not moving forward";
    internal const string Encumbered = "encumbered";
    internal const string NoWall = "no wall in front";
    internal const string WallTooFar = "wall too far";
    internal const string TooLow = "top below the climb range (vanilla jump)";
    internal const string TooHigh = "top above the climb range";
    internal const string AboveJumpReach = "top above a jump's reach (jump again at the wall to grab it)";
    internal const string AboveHandReach = "top above the hands' reach";
    internal const string BelowHands = "top below the hands (landing on it)";
    internal const string TopTooSteep = "top too steep to stand on";
    internal const string NoHeadroom = "no room to stand on the top";
    internal const string Accepted = "ledge accepted";

    /// <summary>
    ///     Expected outcome: Success with the top's height above the feet (m) when the ledge can be climbed; Rejected
    ///     with the first failing reason otherwise.
    /// </summary>
    internal static OperationResponse<float> Decide(in LedgeShape shape, in ClimberState climber, in LedgeLimits limits)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeRules.Decide", RuleLog.StatusSeconds,
                $"LedgeRules.Decide(shape=[{shape}], climber=[{climber}], limits=[{limits}])");
        }

        string reason = FirstFailure(shape, climber, limits);
        OperationResponse<float> result = reason == null
            ? OperationResponse<float>.Success(shape.TopHeight, Accepted)
            : OperationResponse<float>.Rejected(reason);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeRules.Decide:result", RuleLog.StatusSeconds,
                $"LedgeRules.Decide: returns {(result.IsSuccess ? "Success" : "Rejected")}: {result.Reason}");
        }

        return result;
    }

    /// <summary>
    ///     How far above the top's hit point the standing check must start so it does not touch the top itself (m): on
    ///     a slope the surface rises by radius * tan(slope) inside the check's radius (Unity check: 0.05 m skin alone
    ///     refused every sloped top, user's rock 2026-12-07). Expected outcome: skin on a flat top, skin + radius *
    ///     tan(acos(normalY)) on a slope; skin + radius when the normal is not positive.
    /// </summary>
    internal static float StandClearance(float topNormalY, float radius, float skin)
    {
        float clearance = topNormalY > 0f && topNormalY <= 1f
            ? skin + radius * (float)(Math.Sqrt(1.0 - topNormalY * topNormalY) / topNormalY)
            : skin + radius;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeRules.StandClearance", RuleLog.StatusSeconds,
                $"LedgeRules.StandClearance: returns {clearance:0.000}m - normalY={topNormalY:0.000}, " +
                $"radius={radius:0.000}, skin={skin:0.000}");
        }

        return clearance;
    }

    private static string FirstFailure(in LedgeShape shape, in ClimberState climber, in LedgeLimits limits)
    {
        string reason = ClimberFailure(climber, limits) ?? WallFailure(shape, limits) ??
            HeightFailure(shape, climber, limits) ?? ReachFailure(shape, climber, limits) ?? TopFailure(shape, limits);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeRules.FirstFailure", RuleLog.StatusSeconds,
                $"LedgeRules.FirstFailure: returns {reason ?? "<none>"} - shape=[{shape}], climber=[{climber}], " +
                $"limits=[{limits}]");
        }

        return reason;
    }

    /// <summary>
    ///     The climber itself: busy, no forward input, encumbered. Expected outcome: the failure reason, or null when
    ///     this check passes.
    /// </summary>
    private static string ClimberFailure(in ClimberState climber, in LedgeLimits limits)
    {
        string reason = null;
        if (climber.Busy)
        {
            reason = Busy;
        }
        else if (climber.ForwardInput < limits.MinForwardInput)
        {
            reason = NoForwardInput;
        }
        else if (climber.Encumbered)
        {
            reason = Encumbered;
        }
        else
        {
            // the climber can climb
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeRules.ClimberFailure", RuleLog.StatusSeconds,
                $"LedgeRules.ClimberFailure: returns {reason ?? "<none>"} - climber=[{climber}]");
        }

        return reason;
    }

    /// <summary>
    ///     The wall in front: none, or too far away. Expected outcome: the failure reason, or null when this check
    ///     passes.
    /// </summary>
    private static string WallFailure(in LedgeShape shape, in LedgeLimits limits)
    {
        string reason = null;
        if (!shape.WallHit)
        {
            reason = NoWall;
        }
        else if (shape.WallDistance > limits.MaxWallDistance)
        {
            reason = WallTooFar;
        }
        else
        {
            // a wall within reach
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeRules.WallFailure", RuleLog.StatusSeconds,
                $"LedgeRules.WallFailure: returns {reason ?? "<none>"} - wallHit={shape.WallHit}, " +
                $"wall={shape.WallDistance:0.00}m");
        }

        return reason;
    }

    /// <summary>
    ///     The top above the ground: unknown (above the window), too low, too high. Expected outcome: the failure
    ///     reason, or null when this check passes.
    /// </summary>
    private static string HeightFailure(in LedgeShape shape, in ClimberState climber, in LedgeLimits limits)
    {
        string reason = null;
        float aboveGround = shape.TopHeight + climber.HeightAboveGround;
        // the wall goes on above the probe's window: its top is unknown, only that the reach of this press ends below
        // it (reach2: a 3.4 m wall from the ground said "above the climb range" instead of "jump again at the wall")
        if (float.IsPositiveInfinity(shape.TopHeight))
        {
            reason = climber.OnGround ? AboveJumpReach : AboveHandReach;
        }
        else if (aboveGround < limits.MinHeight)
        {
            reason = TooLow;
        }
        else if (aboveGround > limits.MaxHeight)
        {
            reason = TooHigh;
        }
        else
        {
            // the top is in the climb range
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeRules.HeightFailure", RuleLog.StatusSeconds,
                $"LedgeRules.HeightFailure: returns {reason ?? "<none>"} - top={shape.TopHeight:0.00}m above the " +
                $"feet, feet {climber.HeightAboveGround:0.00}m above the ground");
        }

        return reason;
    }

    /// <summary>
    ///     The top against the reach of this press: a jump from the ground or the hands in the air. Expected outcome:
    ///     the failure reason, or null when this check passes.
    /// </summary>
    private static string ReachFailure(in LedgeShape shape, in ClimberState climber, in LedgeLimits limits)
    {
        string reason = null;
        if (climber.OnGround)
        {
            reason = shape.TopHeight > limits.MaxGroundReach ? AboveJumpReach : null;
        }
        else if (shape.TopHeight > limits.MaxAirReach)
        {
            reason = AboveHandReach;
        }
        else if (shape.TopHeight < limits.MinAirReach)
        {
            reason = BelowHands;
        }
        else
        {
            // in the air with the top within the hands' reach
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeRules.ReachFailure", RuleLog.StatusSeconds,
                $"LedgeRules.ReachFailure: returns {reason ?? "<none>"} - top={shape.TopHeight:0.00}m, " +
                $"onGround={climber.OnGround}");
        }

        return reason;
    }

    /// <summary>
    ///     The top itself: too steep, or no headroom above it. Expected outcome: the failure reason, or null when this
    ///     check passes.
    /// </summary>
    private static string TopFailure(in LedgeShape shape, in LedgeLimits limits)
    {
        string reason = null;
        if (shape.TopNormalY < limits.MinTopNormalY)
        {
            reason = TopTooSteep;
        }
        else if (!shape.HeadroomFree)
        {
            reason = NoHeadroom;
        }
        else
        {
            // a flat top with room to stand
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeRules.TopFailure", RuleLog.StatusSeconds,
                $"LedgeRules.TopFailure: returns {reason ?? "<none>"} - topNormalY={shape.TopNormalY:0.00}, " +
                $"headroom={shape.HeadroomFree}");
        }

        return reason;
    }
}
