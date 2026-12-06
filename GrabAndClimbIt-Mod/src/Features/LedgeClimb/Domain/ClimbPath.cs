using System;
using System.Collections.Generic;
using System.Globalization;
using GrabAndClimbIt.Core;

namespace GrabAndClimbIt.Features.LedgeClimb.Domain;

/// <summary>
/// The root travel of the GrabClimb clip, sampled per frame by the Unity editor (GrabClimbPath.json, D-013). The clip body plays in place
/// (Valheim's CharacterAnimEvent takes the root motion), so the mod moves the player along this path, scaled to the real ledge:
/// up = clip up * (ledge rise / clip rise), forward = clip forward * (ledge distance / clip forward). Pure, unit-tested.
/// </summary>
internal sealed class ClimbPath
{
    private const float MinTravel = 0.01f;
    private readonly float[] _time;
    private readonly float[] _up;
    private readonly float[] _forward;

    private ClimbPath(float[] time, float[] up, float[] forward)
    {
        if (RuleLog.IsOn()) RuleLog.Verbose($"ClimbPath.ClimbPath(time={time}, up={up}, forward={forward})");
        _time = time;
        _up = up;
        _forward = forward;
    }

    /// <summary>Clip length (s): the time of the last sample.</summary>
    internal float Length => _time[_time.Length - 1];

    /// <summary>How far the clip itself rises (m).</summary>
    internal float ClipRise => _up[_up.Length - 1];

    /// <summary>How far the clip itself travels toward the wall (m).</summary>
    internal float ClipForward => _forward[_forward.Length - 1];

    internal int SampleCount => _time.Length;

    /// <summary>
    /// Reads GrabClimbPath.json (<c>"samples":[[t,x,y,z],...]</c>, character space: y up, z forward). Expected outcome: a path with at least
    /// two samples, rising times and a rise and forward travel above 1 cm; null otherwise, with the reason in <paramref name="error"/>.
    /// </summary>
    internal static ClimbPath Parse(string json, out string error)
    {
        if (RuleLog.IsOn()) RuleLog.Verbose($"ClimbPath.Parse(json={(json == null ? "<none>" : json.Length + " chars")})");
        error = null;
        List<float[]> rows = ReadSamples(json, ref error);
        if (rows == null) { if (RuleLog.IsOn()) RuleLog.Verbose($"ClimbPath.Parse: returns null (line 48) - inputs (json={json})"); return null; }
        var time = new float[rows.Count];
        var up = new float[rows.Count];
        var forward = new float[rows.Count];
        for (int i = 0; i < rows.Count; i++)
        {
            time[i] = rows[i][0];
            up[i] = rows[i][2];
            forward[i] = rows[i][3];
            if (i > 0 && time[i] <= time[i - 1])
            {
                error = $"sample {i} time {time[i]:0.###}s is not after {time[i - 1]:0.###}s";
                { if (RuleLog.IsOn()) RuleLog.Verbose($"ClimbPath.Parse: returns null (line 60) - inputs (json={json})"); return null; }
            }
        }
        var path = new ClimbPath(time, up, forward);
        if (path.ClipRise < MinTravel || path.ClipForward < MinTravel)
        {
            error = $"travel too small: rise {path.ClipRise:0.###}m, forward {path.ClipForward:0.###}m";
            { if (RuleLog.IsOn()) RuleLog.Verbose($"ClimbPath.Parse: returns null (line 67) - inputs (json={json})"); return null; }
        }
        if (RuleLog.IsOn()) RuleLog.Verbose($"ClimbPath.Parse: returns {path.SampleCount} samples, length={path.Length:0.###}s, rise={path.ClipRise:0.###}m, forward={path.ClipForward:0.###}m");
        return path;
    }

    /// <summary>The offset at <paramref name="time"/> (s, clamped to the clip) for a ledge <paramref name="rise"/> m up and <paramref name="distance"/> m ahead.</summary>
    internal ClimbOffset OffsetAt(float time, float rise, float distance)
    {
        if (RuleLog.IsOn()) RuleLog.Every("ClimbPath.OffsetAt", 2d, $"ClimbPath.OffsetAt(time={time}, rise={rise}, distance={distance})");
        float t = time <= 0f ? 0f : (time >= Length ? Length : time);
        int i = 1;
        while (i < _time.Length - 1 && _time[i] < t) i++;
        float span = _time[i] - _time[i - 1];
        float k = span > 0f ? (t - _time[i - 1]) / span : 1f;
        float up = _up[i - 1] + ((_up[i] - _up[i - 1]) * k);
        float forward = _forward[i - 1] + ((_forward[i] - _forward[i - 1]) * k);
        { var returnedAt84 = new ClimbOffset(up * (rise / ClipRise), forward * (distance / ClipForward)); if (RuleLog.IsOn()) RuleLog.Every("ClimbPath.OffsetAt:84", 2d, $"ClimbPath.OffsetAt: returns {returnedAt84} (line 84)"); return returnedAt84; }
    }

    private static List<float[]> ReadSamples(string json, ref string error)
    {
        if (RuleLog.IsOn()) RuleLog.Verbose($"ClimbPath.ReadSamples(json={json}, error={error})");
        int start = json?.IndexOf("\"samples\":[", StringComparison.Ordinal) ?? -1;
        if (start < 0)
        {
            error = "no \"samples\" array";
            { if (RuleLog.IsOn()) RuleLog.Verbose($"ClimbPath.ReadSamples: returns null (line 94) - inputs (json={json}, error={error})"); return null; }
        }
        var rows = new List<float[]>();
        int pos = start + "\"samples\":[".Length;
        while (pos < json.Length && json[pos] == '[')
        {
            int end = json.IndexOf(']', pos);
            if (end < 0) break;
            string[] cells = json.Substring(pos + 1, end - pos - 1).Split(',');
            var row = new float[cells.Length];
            for (int c = 0; c < cells.Length; c++)
            {
                if (!float.TryParse(cells[c], NumberStyles.Float, CultureInfo.InvariantCulture, out row[c]))
                {
                    error = $"sample {rows.Count} cell {c} is not a number: '{cells[c]}'";
                    { if (RuleLog.IsOn()) RuleLog.Verbose($"ClimbPath.ReadSamples: returns null (line 109) - inputs (json={json}, error={error})"); return null; }
                }
            }
            if (row.Length != 4)
            {
                error = $"sample {rows.Count} has {row.Length} values, expected 4 (t, x, y, z)";
                { if (RuleLog.IsOn()) RuleLog.Verbose($"ClimbPath.ReadSamples: returns null (line 115) - inputs (json={json}, error={error})"); return null; }
            }
            rows.Add(row);
            pos = end + 1;
            if (pos < json.Length && json[pos] == ',') pos++;
        }
        if (rows.Count < 2) error = $"{rows.Count} sample(s), expected at least 2";
        { var returnedAt122 = rows.Count < 2 ? null : rows; if (RuleLog.IsOn()) RuleLog.Verbose($"ClimbPath.ReadSamples: returns {returnedAt122} (line 122)"); return returnedAt122; }
    }
}
