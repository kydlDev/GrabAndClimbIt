// LedgeReach.cs - how high above the feet the hands reach, from the ground and in the air (D-018).

using System;
using GrabAndClimbIt.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
///     How high above the feet a ledge top may be (D-018): from the ground what a normal jump reaches, in the air what
///     the hands reach from where the feet are now, and below which an air press lands instead of grabbing.
/// </summary>
internal readonly struct LedgeReach : IEquatable<LedgeReach>
{
    internal LedgeReach(float maxGround, float maxAir, float minAir)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeReach.LedgeReach", RuleLog.StatusSeconds,
                $"LedgeReach.LedgeReach(maxGround={maxGround}, maxAir={maxAir}, minAir={minAir})");
        }

        MaxGround = maxGround;
        MaxAir = maxAir;
        MinAir = minAir;
    }

    /// <summary>From the ground: highest top a normal jump brings the palms to (m above the feet).</summary>
    internal float MaxGround { get; }

    /// <summary>In the air: highest top the palms reach from where the feet are now (m above the feet).</summary>
    internal float MaxAir { get; }

    /// <summary>In the air: a top lower than this above the feet is landed on, not grabbed (m).</summary>
    internal float MinAir { get; }

    public override string ToString()
    {
        string text = $"ground<={MaxGround:0.00}m, air={MinAir:0.00}..{MaxAir:0.00}m";
        if (RuleLog.Due("LedgeReach.ToString", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LedgeReach.ToString", RuleLog.DetailSeconds, $"LedgeReach.ToString: returns {text}");
        }

        return text;
    }

    /// <summary>Same values in every property (value equality, S3898).</summary>
    public bool Equals(LedgeReach other)
    {
        bool same = (MaxGround, MaxAir, MinAir).Equals((other.MaxGround, other.MaxAir, other.MinAir));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeReach.Equals", RuleLog.DetailSeconds, $"LedgeReach.Equals: returns {same}");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is LedgeReach other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeReach.Equals(object)", RuleLog.DetailSeconds,
                $"LedgeReach.Equals(object): returns {same}");
        }

        return same;
    }

    public override int GetHashCode()
    {
        int hash = (MaxGround, MaxAir, MinAir).GetHashCode();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeReach.GetHashCode", RuleLog.DetailSeconds, $"LedgeReach.GetHashCode: returns {hash}");
        }

        return hash;
    }

    public static bool operator ==(LedgeReach left, LedgeReach right)
    {
        bool same = left.Equals(right);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeReach.operator==", RuleLog.DetailSeconds, $"LedgeReach.operator==: returns {same}");
        }

        return same;
    }

    public static bool operator !=(LedgeReach left, LedgeReach right)
    {
        bool differ = !left.Equals(right);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LedgeReach.operator!=", RuleLog.DetailSeconds, $"LedgeReach.operator!=: returns {differ}");
        }

        return differ;
    }
}
