// GripWindow.cs - the palm IK weight over the GrabClimb clip time (grip frames, fade in and out).

using GrabAndClimbIt.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
///     When the palms hold the ledge during the GrabClimb clip (D-014): the palm IK weight over clip time. Full weight
///     between the first and last grip frame, faded in before and out after. The frames are a fact of the clip:
///     GRIP_FIRST / GRIP_LAST in GrabAndClimbIt-Blender/scripts/author_climb_blocking.py (change both together). Pure,
///     unit-tested.
/// </summary>
internal sealed class GripWindow
{
    /// <summary>The shipped clip: palms on the ledge from frame 5 to 38 at 30 fps, 0.1 s fades.</summary>
    internal static readonly GripWindow GrabClimb = new(5f / 30f, 38f / 30f, 0.1f);

    internal GripWindow(float start, float end, float fade)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"GripWindow.GripWindow(start={start}, end={end}, fade={fade})");
        }

        Start = start;
        End = end;
        Fade = fade;
    }

    /// <summary>First time the palms are on the ledge (s).</summary>
    internal float Start { get; }

    /// <summary>Last time the palms are on the ledge (s).</summary>
    internal float End { get; }

    /// <summary>Fade length before <see cref="Start" /> and after <see cref="End" /> (s).</summary>
    internal float Fade { get; }

    /// <summary>Expected outcome: 0 outside the window and its fades, 1 inside, a linear ramp in the fades.</summary>
    internal float Weight(float time)
    {
        float weight;
        if (time >= Start && time <= End)
        {
            weight = 1f;
        }
        else if (Fade <= 0f)
        {
            weight = 0f;
        }
        else
        {
            float distance = time < Start ? Start - time : time - End;
            weight = distance >= Fade ? 0f : 1f - distance / Fade;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("GripWindow.Weight", RuleLog.StatusSeconds,
                $"GripWindow.Weight: returns {weight:0.00} - time={time:0.000}s, window={Start:0.000}..{End:0.000}s, " +
                $"fade={Fade:0.00}s");
        }

        return weight;
    }
}
