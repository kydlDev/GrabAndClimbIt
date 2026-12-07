// ClimbPathFacts.cs - the clip facts the Unity extractor measures (foot lift, ledge height, wall distance).

using System;
using System.Globalization;
using GrabAndClimbIt.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
///     The clip facts the Unity extractor measures on the clip played in place and writes next to the samples in
///     GrabClimbPath.json (D-015): foot lift at the first / last frame, the ledge height and wall distance the gripping
///     wrists define, and the grip window. Pure.
/// </summary>
internal readonly struct ClimbPathFacts : IEquatable<ClimbPathFacts>
{
    /// <summary>The characters that end a value in the clip's JSON.</summary>
    private static readonly char[] ValueEnds = { ',', '}' };

    internal ClimbPathFacts(float footLiftStart, float footLiftEnd, float ledgeHeight, float wallDistance,
        float gripStart, float gripEnd)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPathFacts.ClimbPathFacts", RuleLog.StatusSeconds,
                $"ClimbPathFacts.ClimbPathFacts(footLiftStart={footLiftStart}, footLiftEnd={footLiftEnd}, " +
                $"ledgeHeight={ledgeHeight}, wallDistance={wallDistance}, gripStart={gripStart}, gripEnd={gripEnd})");
        }

        FootLiftStart = footLiftStart;
        FootLiftEnd = footLiftEnd;
        LedgeHeight = ledgeHeight;
        WallDistance = wallDistance;
        GripStart = gripStart;
        GripEnd = gripEnd;
    }

    internal float FootLiftStart { get; }

    internal float FootLiftEnd { get; }

    internal float LedgeHeight { get; }

    internal float WallDistance { get; }

    internal float GripStart { get; }

    internal float GripEnd { get; }

    /// <summary>
    ///     Reads the facts from the JSON. A missing number keeps the path usable: no foot lift, no grip window (the
    ///     whole clip is "approach"), ledge and wall 0. Expected outcome: the facts, with each missing key named in
    ///     <paramref name="missing" /> (empty when all were found).
    /// </summary>
    internal static ClimbPathFacts Read(string json, out string missing)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ClimbPathFacts.Read(json={(json == null ? "<none>" : json.Length + " chars")})");
        }

        missing = string.Empty;
        var facts = new ClimbPathFacts(
            Number(json, "footLiftStart", ref missing),
            Number(json, "footLiftEnd", ref missing),
            Number(json, "ledgeHeight", ref missing),
            Number(json, "wallDistance", ref missing),
            Number(json, "gripStart", ref missing),
            Number(json, "gripEnd", ref missing));
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ClimbPathFacts.Read: returns [{facts}], missing=[{missing}]");
        }

        return facts;
    }

    public override string ToString()
    {
        string text =
            $"footLift={FootLiftStart:0.000}/{FootLiftEnd:0.000}m, ledge={LedgeHeight:0.000}m, " +
            $"wall={WallDistance:0.000}m, grip={GripStart:0.000}..{GripEnd:0.000}s";
        if (RuleLog.Due("ClimbPathFacts.ToString", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClimbPathFacts.ToString", RuleLog.DetailSeconds, $"ClimbPathFacts.ToString: returns {text}");
        }

        return text;
    }

    private static float Number(string json, string key, ref string missing)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPathFacts.Number", RuleLog.StatusSeconds,
                $"ClimbPathFacts.Number(json={(json == null ? "<none>" : json.Length + " chars")}, key={key}, " +
                $"missing={missing})");
        }

        string text = ValueText(json, key);
        float value = 0f;
        bool found = text != null &&
                     float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        if (!found)
        {
            missing = missing.Length == 0 ? key : $"{missing}, {key}";
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ClimbPathFacts.Number: returns {value:0.####} - key={key}, found={found}");
        }

        return value;
    }

    /// <summary>
    ///     Expected outcome: the raw text after <c>"key":</c> up to the next comma or closing brace, or null when the
    ///     key is not in <paramref name="json" />.
    /// </summary>
    private static string ValueText(string json, string key)
    {
        string marker = $"\"{key}\":";
        int at = json?.IndexOf(marker, StringComparison.Ordinal) ?? -1;
        string text = null;
        if (at >= 0)
        {
            int start = at + marker.Length;
            int end = json.IndexOfAny(ValueEnds, start);
            text = json.Substring(start, (end < 0 ? json.Length : end) - start);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPathFacts.ValueText", RuleLog.StatusSeconds,
                $"ClimbPathFacts.ValueText: returns {text ?? "<null: key missing>"} - key={key}");
        }

        return text;
    }

    /// <summary>Same values in every property (value equality, S3898).</summary>
    public bool Equals(ClimbPathFacts other)
    {
        bool same = (FootLiftStart, FootLiftEnd, LedgeHeight, WallDistance, GripStart, GripEnd).Equals((
            other.FootLiftStart, other.FootLiftEnd, other.LedgeHeight, other.WallDistance, other.GripStart,
            other.GripEnd));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPathFacts.Equals", RuleLog.DetailSeconds, $"ClimbPathFacts.Equals: returns {same}");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is ClimbPathFacts other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPathFacts.Equals(object)", RuleLog.DetailSeconds,
                $"ClimbPathFacts.Equals(object): returns {same}");
        }

        return same;
    }

    public override int GetHashCode()
    {
        int hash = (FootLiftStart, FootLiftEnd, LedgeHeight, WallDistance, GripStart, GripEnd).GetHashCode();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPathFacts.GetHashCode", RuleLog.DetailSeconds,
                $"ClimbPathFacts.GetHashCode: returns {hash}");
        }

        return hash;
    }

    public static bool operator ==(ClimbPathFacts left, ClimbPathFacts right)
    {
        bool same = left.Equals(right);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPathFacts.operator==", RuleLog.DetailSeconds,
                $"ClimbPathFacts.operator==: returns {same}");
        }

        return same;
    }

    public static bool operator !=(ClimbPathFacts left, ClimbPathFacts right)
    {
        bool differ = !left.Equals(right);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPathFacts.operator!=", RuleLog.DetailSeconds,
                $"ClimbPathFacts.operator!=: returns {differ}");
        }

        return differ;
    }
}
