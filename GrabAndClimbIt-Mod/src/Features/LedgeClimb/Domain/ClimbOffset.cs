// ClimbOffset.cs - where the player stands at one moment of the climb, relative to the start.

using GrabAndClimbIt.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
///     Where the player stands at one moment of the climb, relative to where it started: up and toward the wall (m).
/// </summary>
internal readonly struct ClimbOffset
{
    internal ClimbOffset(float up, float forward)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbOffset.ClimbOffset", RuleLog.StatusSeconds,
                $"ClimbOffset.ClimbOffset(up={up}, forward={forward})");
        }

        Up = up;
        Forward = forward;
    }

    internal float Up { get; }

    internal float Forward { get; }

    public override string ToString()
    {
        string text = $"up={Up:0.000}m, forward={Forward:0.000}m";
        if (RuleLog.Due("ClimbOffset.ToString", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClimbOffset.ToString", RuleLog.DetailSeconds, $"ClimbOffset.ToString: returns {text}");
        }

        return text;
    }
}
