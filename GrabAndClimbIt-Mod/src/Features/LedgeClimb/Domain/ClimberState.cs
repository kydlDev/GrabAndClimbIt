using GrabAndClimbIt.Core;
namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>The local player's state at a jump press, read from the game by the adapter (pure data for <see cref="LedgeRules"/>).</summary>
internal readonly struct ClimberState
{
    internal ClimberState(bool onGround, bool encumbered, bool busy, float forwardInput)
    {
        if (RuleLog.IsOn()) RuleLog.Every("ClimberState.ClimberState", 2d, $"ClimberState.ClimberState(onGround={onGround}, encumbered={encumbered}, busy={busy}, forwardInput={forwardInput})");
        OnGround = onGround;
        Encumbered = encumbered;
        Busy = busy;
        ForwardInput = forwardInput;
    }

    /// <summary>Standing on the ground (a vanilla jump would start).</summary>
    internal bool OnGround { get; }

    /// <summary>Over the weight limit (D-008: no climb, the vanilla jump refuses too).</summary>
    internal bool Encumbered { get; }

    /// <summary>Dead, attacking, dodging, swimming, attached, staggered, sitting, teleporting, flying or already climbing.</summary>
    internal bool Busy { get; }

    /// <summary>How much of the movement input points forward (0..1; walk + jump = D-004).</summary>
    internal float ForwardInput { get; }

    public override string ToString() =>
        $"onGround={OnGround}, encumbered={Encumbered}, busy={Busy}, forward={ForwardInput:0.00}";
}
