// TerrainMapWriter.cs - the rows and the summary of the terrainMap hook's CSV (ray and world-generator heights).
// kydl:test-only - collects the terrain map of HillHooks.terrainMap

using System.Text;
using GrabAndClimbIt.Core;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Testing.TestHooks;

/// <summary>
///     One CSV row per map point (x, z, raycast height or empty when that zone is not loaded, world-generator height)
///     and the running numbers of the summary: points, hits, lowest and highest height and where the highest is.
/// </summary>
internal sealed class TerrainMapWriter
{
    private readonly StringBuilder _csv = new("x,z,ray,gen\n");
    private float _hi = float.MinValue;
    private int _hits;
    private float _lo = float.MaxValue;
    private int _points;
    private Vector3 _top;

    /// <summary>The CSV text so far.</summary>
    internal string Csv => _csv.ToString();

    /// <summary>"map written: N points, H hits, heights LO..HI m (highest at X, Z)".</summary>
    internal string Summary =>
        "map written: " + _points + " points, " + _hits + " hits, heights " + _lo.ToString("0.0") + ".." +
        _hi.ToString("0.0") + " m (highest at " + _top.x.ToString("0") + ", " + _top.z.ToString("0") + ")";

    /// <summary>Reads the ground at (<paramref name="x" />, <paramref name="z" />) and adds its row.</summary>
    internal void Add(float x, float z)
    {
        bool hit = HillHooks.Ground(x, z, out float y);
        float gen = WorldGenerator.instance != null ? WorldGenerator.instance.GetHeight(x, z) : 0f;
        _csv.Append(x.ToString("0")).Append(',').Append(z.ToString("0")).Append(',')
            .Append(hit ? y.ToString("0.00") : "").Append(',').Append(gen.ToString("0.00")).Append('\n');
        _points++;
        _hits += hit ? 1 : 0;
        float h = hit ? y : gen;
        _lo = Mathf.Min(_lo, h);
        if (h > _hi)
        {
            _hi = h;
            _top = new Vector3(x, h, z);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("TerrainMapWriter.Add", RuleLog.DetailSeconds,
                $"TerrainMapWriter.Add: ({x:0}, {z:0}) ray {(hit ? y.ToString("0.00") : "<none>")}, gen {gen:0.00}, " +
                $"{_points} points");
        }
    }
}
