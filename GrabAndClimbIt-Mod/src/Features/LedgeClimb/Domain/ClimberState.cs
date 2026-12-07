// ClimberState.cs - the local player's state at a jump press, as pure data for the ledge rules.

using GrabAndClimbIt.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
///     The local player's state at a jump press, read from the game by the adapter (pure data for
///     <see cref="LedgeRules" />).
/// </summary>
internal readonly struct ClimberState
{
    internal ClimberState(bool onGround, bool encumbered, bool busy, float forwardInput, float heightAboveGround = 0f)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimberState.ClimberState", RuleLog.StatusSeconds,
                $"ClimberState.ClimberState(onGround={onGround}, encumbered={encumbered}, busy={busy}, " +
                $"forwardInput={forwardInput}, heightAboveGround={heightAboveGround})");
        }

        OnGround = onGround;
        Encumbered = encumbered;
        Busy = busy;
        ForwardInput = forwardInput;
        HeightAboveGround = heightAboveGround;
    }

    /// <summary>
    ///     The game counts the player as on the ground (a vanilla jump would start; also a mid-air touch of a steep
    ///     object, D-018).
    /// </summary>
    internal bool OnGround { get; }

    /// <summary>Over the weight limit (D-008: no climb, the vanilla jump refuses too).</summary>
    internal bool Encumbered { get; }

    /// <summary>
    ///     Dead, attacking, dodging, swimming, attached, staggered, sitting, teleporting, flying or already climbing.
    /// </summary>
    internal bool Busy { get; }

    /// <summary>How much of the movement input points forward (0..1; walk + jump = D-004).</summary>
    internal float ForwardInput { get; }

    /// <summary>
    ///     How far the feet are above the ground below them (m; 0 standing, more in a jump). Ledge heights are measured
    ///     from that ground (D-018).
    /// </summary>
    internal float HeightAboveGround { get; }

    public override string ToString()
    {
        string text =
            $"onGround={OnGround}, encumbered={Encumbered}, busy={Busy}, forward={ForwardInput:0.00}, " +
            $"aboveGround={HeightAboveGround:0.00}m";
        if (RuleLog.Due("ClimberState.ToString", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClimberState.ToString", RuleLog.DetailSeconds, $"ClimberState.ToString: returns {text}");
        }

        return text;
    }
}
