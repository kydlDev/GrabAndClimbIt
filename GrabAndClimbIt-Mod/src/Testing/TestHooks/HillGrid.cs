// HillGrid.cs - the terrain heights around a point on a grid, and the hills and pits found in it (findHills).
// kydl:test-only - finds the hills of the test world for HillHooks

using System;
using System.Collections.Generic;
using GrabAndClimbIt.Core;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Testing.TestHooks;

/// <summary>
///     The ground heights on a square grid around a centre (null where the ray hit nothing) and the hills found in it:
///     connected areas of at least <see cref="MinHillCells" /> cells that rise (or sink) <c>minRise</c> m or more above
///     (below) the median height. Each hill is (centre with its top height, rise, steepest slope in degrees, cells).
/// </summary>
internal sealed class HillGrid
{
    // A hill needs this many grid cells above / below the flat ground around it.
    private const int MinHillCells = 4;

    // The median of the sorted heights sits at Count / Halves.
    private const int Halves = 2;

    private static readonly (int, int)[] Neighbours = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    private readonly Vector3 _centre;
    private readonly int _half;
    private readonly float?[,] _height;
    private readonly bool[,] _seen;
    private readonly int _size;
    private readonly float _step;

    internal HillGrid(Vector3 centre, int half, float step)
    {
        _centre = centre;
        _half = half;
        _size = half + half + 1; // half cells each side of the centre cell
        _step = step;
        _height = new float?[_size, _size];
        _seen = new bool[_size, _size];
        var all = new List<float>();
        for (int i = 0; i < _size; i++)
        {
            for (int j = 0; j < _size; j++)
            {
                _height[i, j] = Sample(i, j, all);
            }
        }

        Hits = all.Count;
        all.Sort();
        Flat = all.Count > 0 ? all[all.Count / Halves] : 0f; // the median
        ModLog.Verbose($"HillGrid: {_size}x{_size} cells of {step:0.0}m around {centre:F0}, {Hits} hits, " +
                       $"flat ground {Flat:0.0}m");
    }

    /// <summary>Grid cells whose ray hit the ground.</summary>
    internal int Hits { get; }

    /// <summary>The median ground height (m): what counts as flat.</summary>
    internal float Flat { get; }

    /// <summary>
    ///     Expected outcome: every hill or pit of at least <see cref="MinHillCells" /> cells rising
    ///     <paramref name="minRise" /> m or more above (below) the flat ground.
    /// </summary>
    internal List<(Vector3 centre, float rise, float steep, int cells)> Hills(float minRise)
    {
        var found = new List<(Vector3 centre, float rise, float steep, int cells)>();
        for (int i = 0; i < _size; i++)
        {
            for (int j = 0; j < _size; j++)
            {
                AddHillAt(i, j, minRise, found);
            }
        }

        ModLog.Verbose($"HillGrid.Hills: returns {found.Count} hill(s) - minRise={minRise:0.0}m");
        return found;
    }

    private float? Sample(int i, int j, List<float> all)
    {
        float? y = null;
        if (HillHooks.Ground(X(i), Z(j), out float hit))
        {
            y = hit;
            all.Add(hit);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("HillGrid.Sample", RuleLog.DetailSeconds,
                $"HillGrid.Sample: returns {(y.HasValue ? y.Value.ToString("0.00") : "<no hit>")} at ({i}, {j})");
        }

        return y;
    }

    private float X(int i)
    {
        return _centre.x + (i - _half) * _step;
    }

    private float Z(int j)
    {
        return _centre.z + (j - _half) * _step;
    }

    /// <summary>Floods the hill that starts at (i, j) when that cell is a new one far enough from flat.</summary>
    private void AddHillAt(int i, int j, float minRise, List<(Vector3, float, float, int)> found)
    {
        if (_seen[i, j] || _height[i, j] == null || Math.Abs(_height[i, j].Value - Flat) < minRise)
        {
            return;
        }

        int sign = _height[i, j].Value > Flat ? 1 : -1;
        var hill = new Flood(this, sign, minRise);
        hill.Run(i, j);
        if (hill.Cells >= MinHillCells)
        {
            found.Add((new Vector3(hill.SumX / hill.Cells, hill.Extreme, hill.SumZ / hill.Cells), hill.Extreme - Flat,
                hill.Steep, hill.Cells));
        }

        ModLog.Verbose($"HillGrid.AddHillAt: ({i}, {j}) sign {sign} -> {hill.Cells} cells, kept " +
                       $"{hill.Cells >= MinHillCells}");
    }

    /// <summary>One flood fill over the connected cells of one hill (sign +1) or pit (sign -1).</summary>
    private sealed class Flood
    {
        private readonly HillGrid _grid;
        private readonly float _minRise;
        private readonly Queue<(int, int)> _queue = new();
        private readonly int _sign;

        internal Flood(HillGrid grid, int sign, float minRise)
        {
            _grid = grid;
            _sign = sign;
            _minRise = minRise;
            Extreme = grid.Flat;
        }

        internal int Cells { get; private set; }
        internal float SumX { get; private set; }
        internal float SumZ { get; private set; }
        internal float Extreme { get; private set; }
        internal float Steep { get; private set; }

        internal void Run(int i, int j)
        {
            _queue.Enqueue((i, j));
            _grid._seen[i, j] = true;
            while (_queue.Count > 0)
            {
                (int a, int b) = _queue.Dequeue();
                Take(a, b);
            }

            ModLog.Verbose($"HillGrid.Flood.Run: from ({i}, {j}) {Cells} cells, extreme {Extreme:0.0}m, " +
                           $"steepest {Steep:0}deg");
        }

        private void Take(int a, int b)
        {
            float y = _grid._height[a, b].Value;
            Cells++;
            SumX += _grid.X(a);
            SumZ += _grid.Z(b);
            Extreme = _sign > 0 ? Math.Max(Extreme, y) : Math.Min(Extreme, y);
            foreach ((int da, int db) in Neighbours)
            {
                Visit(a + da, b + db, y);
            }

            if (RuleLog.IsOn())
            {
                ModLog.Every("HillGrid.Flood.Take", RuleLog.DetailSeconds,
                    $"HillGrid.Flood.Take: cell ({a}, {b}) at {y:0.00}m, {Cells} cells so far");
            }
        }

        private void Visit(int na, int nb, float from)
        {
            float? h = Inside(na, nb) ? _grid._height[na, nb] : null;
            if (h == null)
            {
                return;
            }

            Steep = Math.Max(Steep, Mathf.Atan(Math.Abs(h.Value - from) / _grid._step) * Mathf.Rad2Deg);
            if (!_grid._seen[na, nb] && (h.Value - _grid.Flat) * _sign >= _minRise)
            {
                _grid._seen[na, nb] = true;
                _queue.Enqueue((na, nb));
            }
            else
            {
                // seen already, or too close to flat: not part of this hill
            }

            if (RuleLog.IsOn())
            {
                ModLog.Every("HillGrid.Flood.Visit", RuleLog.DetailSeconds,
                    $"HillGrid.Flood.Visit: ({na}, {nb}) at {h.Value:0.00}m, queue {_queue.Count}");
            }
        }

        private bool Inside(int a, int b)
        {
            bool inside = a >= 0 && b >= 0 && a < _grid._size && b < _grid._size;
            if (RuleLog.IsOn())
            {
                ModLog.Every("HillGrid.Flood.Inside", RuleLog.DetailSeconds,
                    $"HillGrid.Flood.Inside: returns {inside} for ({a}, {b})");
            }

            return inside;
        }
    }
}
