using GrabAndClimbIt.Core;
using KydlCore.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
/// Decides whether a jump press becomes a ledge climb (D-004, D-005, D-006, D-008). Pure: facts in, decision out; every branch is
/// unit-tested (tests/Unit/LedgeRulesTests.cs). The checks run in priority order and the first failing one names the reason.
/// </summary>
internal static class LedgeRules
{
    internal const string Busy = "player busy";
    internal const string NotOnGround = "not on the ground";
    internal const string NoForwardInput = "not moving forward";
    internal const string Encumbered = "encumbered";
    internal const string NoWall = "no wall in front";
    internal const string WallTooFar = "wall too far";
    internal const string TooLow = "top below the climb range (vanilla jump)";
    internal const string TooHigh = "top above the reach";
    internal const string TopTooSteep = "top too steep to stand on";
    internal const string NoHeadroom = "no room to stand on the top";
    internal const string Accepted = "ledge accepted";

    /// <summary>Expected outcome: Success with the top height (m) when the ledge can be climbed; Rejected with the first failing reason otherwise.</summary>
    internal static OperationResponse<float> Decide(in LedgeShape shape, in ClimberState climber, in LedgeLimits limits)
    {
        if (RuleLog.IsOn()) RuleLog.Verbose($"LedgeRules.Decide(shape=[{shape}], climber=[{climber}], limits=[{limits}])");
        string reason = FirstFailure(shape, climber, limits);
        OperationResponse<float> result = reason == null
            ? OperationResponse<float>.Success(shape.TopHeight, Accepted)
            : OperationResponse<float>.Rejected(reason);
        if (RuleLog.IsOn()) RuleLog.Verbose($"LedgeRules.Decide: returns {RuleLog.Shown(result)}");
        return result;
    }

    private static string FirstFailure(in LedgeShape shape, in ClimberState climber, in LedgeLimits limits)
    {
        if (RuleLog.IsOn()) RuleLog.Every("LedgeRules.FirstFailure", 2d, $"LedgeRules.FirstFailure(shape={shape}, climber={climber}, limits={limits})");
        if (climber.Busy) { var returnedAt39 = Busy; if (RuleLog.IsOn()) RuleLog.Every("LedgeRules.FirstFailure:39", 2d, $"LedgeRules.FirstFailure: returns {returnedAt39} (line 39)"); return returnedAt39; }
        if (!climber.OnGround) { var returnedAt40 = NotOnGround; if (RuleLog.IsOn()) RuleLog.Every("LedgeRules.FirstFailure:40", 2d, $"LedgeRules.FirstFailure: returns {returnedAt40} (line 40)"); return returnedAt40; }
        if (climber.ForwardInput < limits.MinForwardInput) { var returnedAt41 = NoForwardInput; if (RuleLog.IsOn()) RuleLog.Every("LedgeRules.FirstFailure:41", 2d, $"LedgeRules.FirstFailure: returns {returnedAt41} (line 41)"); return returnedAt41; }
        if (climber.Encumbered) { var returnedAt42 = Encumbered; if (RuleLog.IsOn()) RuleLog.Every("LedgeRules.FirstFailure:42", 2d, $"LedgeRules.FirstFailure: returns {returnedAt42} (line 42)"); return returnedAt42; }
        if (!shape.WallHit) { var returnedAt43 = NoWall; if (RuleLog.IsOn()) RuleLog.Every("LedgeRules.FirstFailure:43", 2d, $"LedgeRules.FirstFailure: returns {returnedAt43} (line 43)"); return returnedAt43; }
        if (shape.WallDistance > limits.MaxWallDistance) { var returnedAt44 = WallTooFar; if (RuleLog.IsOn()) RuleLog.Every("LedgeRules.FirstFailure:44", 2d, $"LedgeRules.FirstFailure: returns {returnedAt44} (line 44)"); return returnedAt44; }
        if (shape.TopHeight < limits.MinHeight) { var returnedAt45 = TooLow; if (RuleLog.IsOn()) RuleLog.Every("LedgeRules.FirstFailure:45", 2d, $"LedgeRules.FirstFailure: returns {returnedAt45} (line 45)"); return returnedAt45; }
        if (shape.TopHeight > limits.MaxHeight) { var returnedAt46 = TooHigh; if (RuleLog.IsOn()) RuleLog.Every("LedgeRules.FirstFailure:46", 2d, $"LedgeRules.FirstFailure: returns {returnedAt46} (line 46)"); return returnedAt46; }
        if (shape.TopNormalY < limits.MinTopNormalY) { var returnedAt47 = TopTooSteep; if (RuleLog.IsOn()) RuleLog.Every("LedgeRules.FirstFailure:47", 2d, $"LedgeRules.FirstFailure: returns {returnedAt47} (line 47)"); return returnedAt47; }
        { var returnedAt48 = shape.HeadroomFree ? null : NoHeadroom; if (RuleLog.IsOn()) RuleLog.Every("LedgeRules.FirstFailure:48", 2d, $"LedgeRules.FirstFailure: returns {returnedAt48} (line 48)"); return returnedAt48; }
    }
}
