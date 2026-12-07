// ClimbOffset.cs - where the player stands at one moment of the climb, relative to the start.

using System;
using GrabAndClimbIt.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
///     Where the player stands at one moment of the climb, relative to where it started: up and toward the wall (m).
/// </summary>
internal readonly struct ClimbOffset : IEquatable<ClimbOffset>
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

    /// <summary>Same values in every property (value equality, S3898).</summary>
    public bool Equals(ClimbOffset other)
    {
        bool same = (Up, Forward).Equals((other.Up, other.Forward));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbOffset.Equals", RuleLog.DetailSeconds, $"ClimbOffset.Equals: returns {same}");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is ClimbOffset other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbOffset.Equals(object)", RuleLog.DetailSeconds,
                $"ClimbOffset.Equals(object): returns {same}");
        }

        return same;
    }

    public override int GetHashCode()
    {
        int hash = (Up, Forward).GetHashCode();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbOffset.GetHashCode", RuleLog.DetailSeconds, $"ClimbOffset.GetHashCode: returns {hash}");
        }

        return hash;
    }

    public static bool operator ==(ClimbOffset left, ClimbOffset right)
    {
        bool same = left.Equals(right);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbOffset.operator==", RuleLog.DetailSeconds, $"ClimbOffset.operator==: returns {same}");
        }

        return same;
    }

    public static bool operator !=(ClimbOffset left, ClimbOffset right)
    {
        bool differ = !left.Equals(right);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbOffset.operator!=", RuleLog.DetailSeconds, $"ClimbOffset.operator!=: returns {differ}");
        }

        return differ;
    }
}
