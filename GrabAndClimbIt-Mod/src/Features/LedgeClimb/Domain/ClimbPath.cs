// ClimbPath.cs - the clip's root travel fitted to a real ledge from the measured clip facts.

using System;
using System.Collections.Generic;
using System.Globalization;
using GrabAndClimbIt.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
///     The root travel of the GrabClimb clip plus the clip facts measured on it played in place (GrabClimbPath.json,
///     written by the Unity editor;
///     D-013, D-015). The clip body plays in place, so the mod moves the player root along this path, offset to fit the
///     real ledge:
///     <list type="bullet">
///         <item>
///             start: the in-place pose holds the feet <see cref="ClimbPathFacts.FootLiftStart" /> above the root (the
///             clip starts mid-jump), so the
///             root starts that much lower and the feet stand on the ground;
///         </item>
///         <item>
///             grip: the body keeps the clip's height and distance to the ledge, so the palms meet the real edge on
///             every ledge height;
///         </item>
///         <item>
///             end: the feet land exactly on the top (the pose lifts them
///             <see cref="ClimbPathFacts.FootLiftEnd" />);
///         </item>
///         <item>
///             while the clip fades in / out, the game's own pose (feet at the root) is mixed in: the root is raised by
///             the faded share of the lift;
///         </item>
///         <item>
///             floor: on a ledge lower than the clip's, keeping the clip's hang would sink the feet into the ground, so
///             the root never goes below <c>-weight * FootLiftStart</c> (feet on the ground); the palm IK then reaches
///             down to the edge (Unity check: a 1.0 m ledge sank them 0.57 m).
///         </item>
///     </list>
///     Pure, unit-tested (tests/Unit/ClimbPathTests.cs).
/// </summary>
internal sealed class ClimbPath
{
    // The key of the samples array in the clip's path JSON, and the fewest samples a path needs.
    private const string SamplesKey = "\"samples\":[";
    private const int MinSamples = 2;

    private const float MinTravel = 0.01f;

    // Columns of one GrabClimbPath.json sample: (t, x, y, z) - time, sideways, up, toward the wall.
    private const int TimeColumn = 0;
    private const int UpColumn = 2;
    private const int ForwardColumn = 3;
    private readonly float[] _forward;
    private readonly float[] _time;
    private readonly float[] _up;

    private ClimbPath(float[] time, float[] up, float[] forward, ClimbPathFacts facts)
    {
        _time = time;
        _up = up;
        _forward = forward;
        Facts = facts;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ClimbPath: built - samples={time.Length}, facts=[{facts}]");
        }
    }

    /// <summary>The clip facts (foot lift, ledge, wall, grip window).</summary>
    internal ClimbPathFacts Facts { get; }

    /// <summary>Clip length (s): the time of the last sample.</summary>
    internal float Length => _time[_time.Length - 1];

    /// <summary>How far the clip root itself rises (m).</summary>
    internal float ClipRise => _up[_up.Length - 1];

    /// <summary>How far the clip root itself travels toward the wall (m).</summary>
    internal float ClipForward => _forward[_forward.Length - 1];

    internal int SampleCount => _time.Length;

    /// <summary>
    ///     How long the reach before the grip lasts (s, D-018): the clip's own reach
    ///     (<see cref="ClimbPathFacts.GripStart" />) plus <paramref name="secondsPerMetre" /> for every metre the root
    ///     must travel to bring the palms to this ledge (up from the start lift to the grip height, and toward the
    ///     wall), at most <paramref name="maxSeconds" />. A ledge at the clip's own height and distance keeps the
    ///     clip's time; a higher one gets a longer, visible reach instead of a snap. Expected outcome:
    ///     GripStart..max(GripStart, maxSeconds).
    /// </summary>
    internal float ReachSeconds(float rise, float wallDistance, float secondsPerMetre, float maxSeconds)
    {
        ClimbPathFacts f = Facts;
        float up = rise - f.LedgeHeight + f.FootLiftStart;
        float toWall = wallDistance - f.WallDistance;
        float travel = (float)Math.Sqrt(up * up + toWall * toWall);
        float seconds = Clamp(f.GripStart + travel * secondsPerMetre, f.GripStart, Math.Max(f.GripStart, maxSeconds));
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"ClimbPath.ReachSeconds: returns {seconds:0.000}s - rise={rise:0.00}m, wall={wallDistance:0.00}m, " +
                $"travel={travel:0.00}m, {secondsPerMetre:0.00}s/m, max={maxSeconds:0.00}s");
        }

        return seconds;
    }

    /// <summary>
    ///     When the climb ends (s) for a clip of <paramref name="clipLength" /> s: the shorter of the path and the
    ///     clip. The playable's time stops at the clip's duration, and the path's last time is written rounded (1.967
    ///     for a 1.9667 s clip), so waiting for the path length alone never ended the 59-frame climb (TestLab climb3).
    ///     Expected outcome: min(Length, clipLength), or Length when the clip length is not positive.
    /// </summary>
    internal float EndTime(float clipLength)
    {
        float end = clipLength > 0f && clipLength < Length ? clipLength : Length;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"ClimbPath.EndTime: returns {end:0.0000}s - path={Length:0.0000}s, clip={clipLength:0.0000}s");
        }

        return end;
    }

    /// <summary>
    ///     Reads GrabClimbPath.json (<c>"samples":[[t,x,y,z],...]</c>, character space: y up, z forward, plus the fact
    ///     numbers). Expected outcome: a path with at least two samples, rising times and a rise and forward travel
    ///     above 1 cm; null otherwise, with the reason in <paramref name="error" />.
    /// </summary>
    internal static ClimbPath Parse(string json, out string error)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ClimbPath.Parse(json={(json == null ? "<none>" : json.Length + " chars")})");
        }

        List<float[]> rows = ReadSamples(json, out error);
        ClimbPath path = rows == null ? null : Build(rows, json, ref error);
        if (RuleLog.IsOn())
        {
            string shown = path == null
                ? "<none>"
                : $"{path.SampleCount} samples, length={path.Length:0.###}s, rise={path.ClipRise:0.###}m, " +
                  $"forward={path.ClipForward:0.###}m";
            RuleLog.Verbose($"ClimbPath.Parse: returns {shown}, error={error ?? "<none>"}");
        }

        return path;
    }

    /// <summary>
    ///     Where the player root is at <paramref name="time" /> (s, clamped to the clip), relative to where the climb
    ///     started, for a ledge top <paramref name="rise" /> m above the start feet, a wall face
    ///     <paramref name="wallDistance" /> m ahead and a final stand point <paramref name="standDistance" /> m ahead.
    ///     <paramref name="clipWeight" /> is the clip's fade (0 = the game's own pose, 1 = the clip). Expected outcome:
    ///     (0, 0) at the start and (rise, standDistance) at the end, both with the clip faded out.
    /// </summary>
    internal ClimbOffset OffsetAt(float time, float rise, float wallDistance, float standDistance, float clipWeight)
    {
        float t = Clamp(time, 0f, Length);
        Sample(t, out float clipUp, out float clipForward);
        ClimbPathFacts f = Facts;
        float gripUp = rise - f.LedgeHeight;
        float gripForward = wallDistance - f.WallDistance;
        float shiftUp;
        float shiftForward;
        if (t < f.GripStart)
        {
            float k = Smooth(f.GripStart > 0f ? t / f.GripStart : 1f);
            shiftUp = Lerp(-f.FootLiftStart, gripUp, k);
            shiftForward = Lerp(0f, gripForward, k);
        }
        else if (t <= f.GripEnd)
        {
            shiftUp = gripUp;
            shiftForward = gripForward;
        }
        else
        {
            float k = Smooth(Length > f.GripEnd ? (t - f.GripEnd) / (Length - f.GripEnd) : 1f);
            shiftUp = Lerp(gripUp, rise - f.FootLiftEnd - ClipRise, k);
            shiftForward = Lerp(gripForward, standDistance - ClipForward, k);
        }

        float weight = Clamp(clipWeight, 0f, 1f);
        float lift = t < Length * 0.5f ? f.FootLiftStart : f.FootLiftEnd;
        float up = clipUp + shiftUp + (1f - weight) * lift;
        float floor = -weight * f.FootLiftStart;
        var offset = new ClimbOffset(up < floor ? floor : up, clipForward + shiftForward);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPath.OffsetAt", RuleLog.StatusSeconds,
                $"ClimbPath.OffsetAt: returns {offset} - t={t:0.000}s, clip=({clipUp:0.000}, {clipForward:0.000})m, " +
                $"shift=({shiftUp:0.000}, {shiftForward:0.000})m, weight={clipWeight:0.00}");
        }

        return offset;
    }

    private static ClimbPath Build(List<float[]> rows, string json, ref string error)
    {
        float[] time = Column(rows, TimeColumn);
        float[] up = Column(rows, UpColumn);
        float[] forward = Column(rows, ForwardColumn);
        error = error ?? TimeOrderError(time);
        ClimbPath path = null;
        if (error == null)
        {
            path = new ClimbPath(time, up, forward, ClimbPathFacts.Read(json, out string missing));
            error = UsableError(path, missing);
        }

        ClimbPath built = error == null ? path : null;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"ClimbPath.Build: returns {(built == null ? "<none>" : built.SampleCount + " samples")}, " +
                $"error={error ?? "<none>"}");
        }

        return built;
    }

    /// <summary>Expected outcome: column <paramref name="column" /> of every sample row.</summary>
    private static float[] Column(List<float[]> rows, int column)
    {
        float[] values = new float[rows.Count];
        for (int i = 0; i < rows.Count; i++)
        {
            values[i] = rows[i][column];
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ClimbPath.Column: returns {values.Length} values of column {column}");
        }

        return values;
    }

    /// <summary>Expected outcome: why the sample times do not rise strictly, or null when they do.</summary>
    private static string TimeOrderError(float[] time)
    {
        string error = null;
        for (int i = 1; i < time.Length && error == null; i++)
        {
            if (time[i] <= time[i - 1])
            {
                error = $"sample {i} time {time[i]:0.###}s is not after {time[i - 1]:0.###}s";
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ClimbPath.TimeOrderError: returns {error ?? "<none>"} - {time.Length} samples");
        }

        return error;
    }

    /// <summary>
    ///     Expected outcome: why a built path cannot drive a climb (too little travel, missing clip facts), or null.
    /// </summary>
    private static string UsableError(ClimbPath path, string missing)
    {
        string error = null;
        if (path.ClipRise < MinTravel || path.ClipForward < MinTravel)
        {
            error = $"travel too small: rise {path.ClipRise:0.###}m, forward {path.ClipForward:0.###}m";
        }
        else if (missing.Length > 0)
        {
            error = $"clip facts missing: {missing}";
        }
        else
        {
            // the path is usable: error stays null
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ClimbPath.UsableError: returns {error ?? "<none>"}");
        }

        return error;
    }

    private void Sample(float t, out float up, out float forward)
    {
        int i = 1;
        while (i < _time.Length - 1 && _time[i] < t)
        {
            i++;
        }

        float span = _time[i] - _time[i - 1];
        float k = span > 0f ? (t - _time[i - 1]) / span : 1f;
        up = Lerp(_up[i - 1], _up[i], k);
        forward = Lerp(_forward[i - 1], _forward[i], k);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPath.Sample", RuleLog.StatusSeconds,
                $"ClimbPath.Sample: t={t:0.000}s -> segment {i}, up={up:0.000}m, forward={forward:0.000}m");
        }
    }

    private static List<float[]> ReadSamples(string json, out string error)
    {
        int start = SamplesStart(json);
        var rows = new List<float[]>();
        error = start < 0 ? "no \"samples\" array" : null;
        if (error == null)
        {
            ReadRows(json, start + SamplesKey.Length, rows, ref error);
        }

        error = error ?? TooFewError(rows.Count);
        List<float[]> result = error == null ? rows : null;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ClimbPath.ReadSamples: {rows.Count} rows read, returns them={result != null}, " +
                            $"error={error ?? "<none>"}");
        }

        return result;
    }

    /// <summary>
    ///     Expected outcome: where the samples array starts in <paramref name="json" />, -1 when it has none.
    /// </summary>
    private static int SamplesStart(string json)
    {
        int start = json == null ? -1 : json.IndexOf(SamplesKey, StringComparison.Ordinal);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ClimbPath.SamplesStart: returns {start} - json of {json?.Length ?? 0} chars");
        }

        return start;
    }

    /// <summary>Expected outcome: why <paramref name="count" /> samples cannot make a path, or null.</summary>
    private static string TooFewError(int count)
    {
        string error = count < MinSamples ? $"{count} sample(s), expected at least {MinSamples}" : null;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ClimbPath.TooFewError: returns {error ?? "<none>"}");
        }

        return error;
    }

    /// <summary>Adds every "[t,x,y,z]" row from <paramref name="pos" /> on to <paramref name="rows" />.</summary>
    private static void ReadRows(string json, int pos, List<float[]> rows, ref string error)
    {
        int end = 0;
        while (error == null && end >= 0 && pos < json.Length && json[pos] == '[')
        {
            end = json.IndexOf(']', pos);
            float[] row = end < 0 ? null : ReadRow(json.Substring(pos + 1, end - pos - 1), rows.Count, ref error);
            if (row != null)
            {
                rows.Add(row);
            }

            pos = SkipComma(json, end + 1);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ClimbPath.ReadRows: read {rows.Count} rows, error={error ?? "<none>"}");
        }
    }

    /// <summary>Expected outcome: <paramref name="pos" />, past a comma when one stands there.</summary>
    private static int SkipComma(string json, int pos)
    {
        int next = pos > 0 && pos < json.Length && json[pos] == ',' ? pos + 1 : pos;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPath.SkipComma", RuleLog.DetailSeconds, $"ClimbPath.SkipComma: returns {next}");
        }

        return next;
    }

    private static float[] ReadRow(string text, int index, ref string error)
    {
        string[] cells = text.Split(',');
        float[] row = new float[cells.Length];
        for (int c = 0; c < cells.Length && error == null; c++)
        {
            if (!float.TryParse(cells[c], NumberStyles.Float, CultureInfo.InvariantCulture, out row[c]))
            {
                error = $"sample {index} cell {c} is not a number: '{cells[c]}'";
            }
        }

        if (error == null && row.Length != 4)
        {
            error = $"sample {index} has {row.Length} values, expected 4 (t, x, y, z)";
        }

        float[] result = error == null ? row : null;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPath.ReadRow", RuleLog.StatusSeconds,
                $"ClimbPath.ReadRow: returns {(result == null ? "<none>" : result.Length + " values")} - " +
                $"index={index}, error={error ?? "<none>"}");
        }

        return result;
    }

    private static float Clamp(float value, float min, float max)
    {
        float clamped = value;
        if (value < min)
        {
            clamped = min;
        }
        else if (value > max)
        {
            clamped = max;
        }
        else
        {
            // inside the range: the value is kept
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPath.Clamp", RuleLog.StatusSeconds,
                $"ClimbPath.Clamp: returns {clamped:0.###} - value={value:0.###}, range={min:0.###}..{max:0.###}");
        }

        return clamped;
    }

    private static float Lerp(float a, float b, float k)
    {
        float value = a + (b - a) * k;
        if (RuleLog.Due("ClimbPath.Lerp", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClimbPath.Lerp", RuleLog.DetailSeconds,
                $"ClimbPath.Lerp: returns {value:0.###} - a={a:0.###}, b={b:0.###}, k={k:0.###}");
        }

        return value;
    }

    private static float Smooth(float k)
    {
        float c = Clamp(k, 0f, 1f);
        float smooth = c * c * (3f - 2f * c);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ClimbPath.Smooth", RuleLog.StatusSeconds,
                $"ClimbPath.Smooth: returns {smooth:0.###} - k={k:0.###}");
        }

        return smooth;
    }
}
