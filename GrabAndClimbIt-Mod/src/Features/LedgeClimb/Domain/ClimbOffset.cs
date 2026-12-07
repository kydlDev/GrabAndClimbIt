using GrabAndClimbIt.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>Where the player stands at one moment of the climb, relative to where it started: up and toward the wall (m).</summary>
internal readonly struct ClimbOffset
{
    internal ClimbOffset(float up, float forward)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbOffset.ClimbOffset", 2d, $"ClimbOffset.ClimbOffset(up={up}, forward={forward})");
        }

        Up = up;
        Forward = forward;
    }

    internal float Up { get; }

    internal float Forward { get; }

    public override string ToString()
    {
        return $"up={Up:0.000}m, forward={Forward:0.000}m";
    }
}
