// HillHooks.cs - TestLab hooks that find hills and put the player on a slope of a chosen steepness.
// kydl:test-only - finds the hills of the test world and puts the player on a slope of a chosen steepness

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using GrabAndClimbIt.Core;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Testing.TestHooks;

/// <summary>
///     Slope tests on the kydlFlat world's hills (user 2026-12-07: "the height of the object is correctly checked" on
///     every kind of slope). findHills raycasts the loaded terrain around the player in a grid and keeps the prominent
///     local highs; hillSpot stands the player at the foot of hill N on the spot whose uphill slope (over the next
///     metre) is closest to the asked angle, facing uphill. The tests then press W + Space for real and compare the
///     probe's top with the world (ClimbInputHooks.lastTopCheck).
/// </summary>
internal static class HillHooks
{
    private const float SkyY = 400f;

    // A hill needs this many grid cells above / below the flat ground around it.
    private const int MinHillCells = 4;

    // PutOnSlope searches outward from a hill's centre: 36 directions 10 degrees apart, every 0.5 m from 2 to 70 m (a
    // long plateau's centre is up to ~55 m from its faces).
    private const int SearchDirections = 36;
    private const float DirectionStepDegrees = 10f;
    private const float SearchStart = 2f;
    private const float SearchEnd = 70f;
    private const float SearchStep = 0.5f;

    // The player stands this far above the ground under them; the slope ahead is read 1 m and this far up the hill.
    private const float StandLift = 0.05f;
    private const float FarRiseDistance = 3f;
    private static readonly List<Vector3> s_hills = new();

    private static int TerrainMask => LayerMask.GetMask("terrain", "static_solid", "Default");

    /// <summary>
    ///     The ground height at (x, z): the ray hit, else the game's ground height, else the player's own height (zone
    ///     not loaded and no zone system).
    /// </summary>
    private static float GroundOrFallback(float x, float z, Player p)
    {
        float y = p.transform.position.y;
        string from = "player";
        if (Ground(x, z, out float hit))
        {
            y = hit;
            from = "ray";
        }
        else if (ZoneSystem.instance != null)
        {
            y = ZoneSystem.instance.GetGroundHeight(new Vector3(x, 0f, z));
            from = "zone system";
        }

        // no ray hit and no zone system: the player height stays
        ModLog.Verbose($"HillHooks.GroundOrFallback: returns {y:0.00}m from the {from} - x={x:0.0}, z={z:0.0}");
        return y;
    }

    private static bool Ground(float x, float z, out float y)
    {
        bool hit = Physics.Raycast(new Vector3(x, SkyY, z), Vector3.down, out RaycastHit h, SkyY + 200f, TerrainMask,
            QueryTriggerInteraction.Ignore);
        y = hit ? h.point.y : 0f;
        return hit;
    }

    /// <summary>
    ///     Finds the hills (and pits) around the player as connected areas of ground more than
    ///     <paramref name="minRise" /> m above (below) the flat ground (the median height of the scan) - kydlFlat's
    ///     hills are long plateaus and ramps, a local-maximum search listed one plateau three times and missed another
    ///     (reach3). Expected outcome: "N hills: #0 (x, z) top Y, rise R m, steepest S deg, A
    ///     cells;
    ///     ..." (biggest rise first, at most 8; a pit shows a negative rise), remembered for hillSpot.
    /// </summary>
    [TestHook("GrabAndClimbIt.findHills")]
    private static string FindHills(double radius = 200, double step = 4, double minRise = 2)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"HillHooks.FindHills(radius={radius}, step={step}, minRise={minRise})");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            return "no player";
        }

        Vector3 c = p.transform.position;
        int n = (int)(radius / step), size = 2 * n + 1;
        float?[,] h = new float?[size, size];
        var all = new List<float>();
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                if (Ground(c.x + (i - n) * (float)step, c.z + (j - n) * (float)step, out float y))
                {
                    h[i, j] = y;
                    all.Add(y);
                }
            }
        }

        if (all.Count == 0)
        {
            return "0 hills: no terrain hit around " + c.ToString("F0");
        }

        all.Sort();
        float flat = all[all.Count / 2];
        bool[,] seen = new bool[size, size];
        var found = new List<(Vector3 centre, float rise, float steep, int cells)>();
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                if (seen[i, j] || h[i, j] == null || Math.Abs(h[i, j].Value - flat) < minRise)
                {
                    continue;
                }

                int sign = h[i, j].Value > flat ? 1 : -1;
                var queue = new Queue<(int, int)>();
                queue.Enqueue((i, j));
                seen[i, j] = true;
                int cells = 0;
                float sx = 0f, sz = 0f, extreme = flat, steep = 0f;
                while (queue.Count > 0)
                {
                    (int a, int b) = queue.Dequeue();
                    float y = h[a, b].Value;
                    cells++;
                    sx += c.x + (a - n) * (float)step;
                    sz += c.z + (b - n) * (float)step;
                    extreme = sign > 0 ? Math.Max(extreme, y) : Math.Min(extreme, y);
                    foreach ((int da, int db) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int na = a + da, nb = b + db;
                        if (na < 0 || nb < 0 || na >= size || nb >= size || h[na, nb] == null)
                        {
                            continue;
                        }

                        steep = Math.Max(steep,
                            Mathf.Atan(Math.Abs(h[na, nb].Value - y) / (float)step) * Mathf.Rad2Deg);
                        if (seen[na, nb] || (h[na, nb].Value - flat) * sign < minRise)
                        {
                            continue;
                        }

                        seen[na, nb] = true;
                        queue.Enqueue((na, nb));
                    }
                }

                if (cells >= MinHillCells)
                {
                    found.Add((new Vector3(sx / cells, extreme, sz / cells), extreme - flat, steep, cells));
                }
            }
        }

        s_hills.Clear();
        var best = found.OrderByDescending(f => Math.Abs(f.rise)).Take(8).ToList();
        s_hills.AddRange(best.Select(f => f.centre));
        string r = best.Count + " hills: " + string.Join("; ",
            best.Select((f, k) => "#" + k + " (" + f.centre.x.ToString("0") + ", " + f.centre.z.ToString("0") +
                                  ") top " + f.centre.y.ToString("0.0") + ", rise " + f.rise.ToString("0.0") +
                                  " m, steepest " + f.steep.ToString("0") + " deg, " + f.cells + " cells"));
        ModLog.Info("HillHooks: scanned " + all.Count + " points around " + c.ToString("F0") + ", flat ground " +
                    flat.ToString("0.0") + " - " + r);
        return r;
    }

    /// <summary>
    ///     Moves the player onto the ground at (<paramref name="x" />, <paramref name="z" />) facing north, so the
    ///     zones there load (kydlFlat's hills lie ~130 m south of the arena, outside the zones loaded at the arena).
    ///     Expected outcome: "player at P (ground from the world generator)".
    /// </summary>
    [TestHook("GrabAndClimbIt.goTo")]
    private static string GoTo(double x, double z)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"HillHooks.GoTo(x={x}, z={z})");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            return "no player";
        }

        float y = GroundOrFallback((float)x, (float)z, p);
        var pos = new Vector3((float)x, y + 0.3f, (float)z);
        Teleport(p, pos, Vector3.forward);
        string r = "player at " + pos.ToString("F1");
        ModLog.Info("HillHooks: " + r);
        return r;
    }

    /// <summary>
    ///     Writes the terrain around the player to BepInEx/cache/GrabAndClimbIt/terrain-map.csv (x, z, raycast height
    ///     or empty when that zone is not loaded, world-generator height) to see where the world's hills are. Expected
    ///     outcome: "map written: N points, H hits, heights LO..HI m (highest at X, Z)".
    /// </summary>
    [TestHook("GrabAndClimbIt.terrainMap")]
    private static string TerrainMap(double radius = 300, double step = 5)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"HillHooks.TerrainMap(radius={radius}, step={step})");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            return "no player";
        }

        Vector3 c = p.transform.position;
        string dir = Path.Combine(Paths.CachePath, "GrabAndClimbIt");
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, "terrain-map.csv");
        var sb = new StringBuilder("x,z,ray,gen\n");
        int points = 0, hits = 0;
        float lo = float.MaxValue, hi = float.MinValue;
        Vector3 top = c;
        for (float x = -(float)radius; x <= radius; x += (float)step)
        {
            for (float z = -(float)radius; z <= radius; z += (float)step)
            {
                float wx = c.x + x, wz = c.z + z;
                bool hit = Ground(wx, wz, out float y);
                float gen = WorldGenerator.instance != null ? WorldGenerator.instance.GetHeight(wx, wz) : 0f;
                sb.Append(wx.ToString("0")).Append(',').Append(wz.ToString("0")).Append(',')
                    .Append(hit ? y.ToString("0.00") : "").Append(',').Append(gen.ToString("0.00")).Append('\n');
                points++;
                float h = hit ? y : gen;
                if (hit)
                {
                    hits++;
                }

                if (h < lo)
                {
                    lo = h;
                }

                if (h > hi)
                {
                    hi = h;
                    top = new Vector3(wx, h, wz);
                }
            }
        }

        File.WriteAllText(file, sb.ToString());
        string r = "map written: " + points + " points, " + hits + " hits, heights " + lo.ToString("0.0") + ".." +
                   hi.ToString("0.0") + " m (highest at " + top.x.ToString("0") + ", " + top.z.ToString("0") + ")";
        ModLog.Info("HillHooks: " + r + " -> " + file);
        return r;
    }

    /// <summary>
    ///     Stands the player at the foot of hill <paramref name="index" /> on the spot whose uphill slope over the next
    ///     metre is closest to <paramref name="degrees" /> (90 = the steepest there is), 0.6 m down-slope from it,
    ///     facing uphill. Expected outcome: "hill N: at P facing uphill, slope ahead A deg (asked D), rise over 1 m R1
    ///     m, over 3 m R3 m".
    /// </summary>
    [TestHook("GrabAndClimbIt.hillSpot")]
    private static string HillSpot(double index, double degrees)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"HillHooks.HillSpot(index={index}, degrees={degrees})");
        }

        Player p = Player.m_localPlayer;
        int k = (int)index;
        if (p != null && s_hills.Count == 0)
        {
            FindHills();
        }

        if (p == null || k < 0 || k >= s_hills.Count)
        {
            return "no hill " + k + " (found " + s_hills.Count + "; run findHills first)";
        }

        Vector3 c = s_hills[k];
        float bestErr = float.MaxValue, bestAngle = 0f;
        Vector3 bestAt = c, bestDir = Vector3.forward;
        for (int d = 0; d < SearchDirections; d++)
        {
            Vector3 outward = Quaternion.AngleAxis(d * DirectionStepDegrees, Vector3.up) * Vector3.forward;
            for (float r = SearchStart; r < SearchEnd; r += SearchStep)
            {
                Vector3 at = c + outward * r;
                if (!Ground(at.x, at.z, out float y0) || !Ground(at.x - outward.x, at.z - outward.z, out float y1))
                {
                    continue;
                }

                // rise over the next 1 m toward the centre; a pit rises away from it: face whichever way goes up
                float rise = y1 - y0;
                Vector3 up = rise >= 0f ? -outward : outward;
                Vector3 from = rise >= 0f
                    ? new Vector3(at.x, y0, at.z)
                    : new Vector3(at.x - outward.x, y1, at.z - outward.z);
                float angle = Mathf.Atan(Math.Abs(rise)) * Mathf.Rad2Deg;
                float err = Math.Abs(angle - (float)degrees);
                if (err < bestErr)
                {
                    bestErr = err;
                    bestAngle = angle;
                    bestAt = from;
                    bestDir = up;
                }
            }
        }

        Vector3 stand = bestAt - bestDir * 0.6f;
        Ground(stand.x, stand.z, out float sy);
        stand.y = sy + StandLift;
        Ground(bestAt.x + bestDir.x, bestAt.z + bestDir.z, out float r1);
        Ground(bestAt.x + bestDir.x * FarRiseDistance, bestAt.z + bestDir.z * FarRiseDistance, out float r3);
        Teleport(p, stand, bestDir);
        string res = "hill " + k + ": at " + stand.ToString("F2") + " facing uphill " + bestDir.ToString("F2") +
                     ", slope ahead " + bestAngle.ToString("0") + " deg (asked " + degrees + "), rise over 1 m " +
                     (r1 - bestAt.y).ToString("0.00") + " m, over 3 m " + (r3 - bestAt.y).ToString("0.00") + " m";
        ModLog.Info("HillHooks: " + res);
        return res;
    }

    private static void Teleport(Player p, Vector3 pos, Vector3 facing)
    {
        Rigidbody body = p.GetComponent<Rigidbody>();
        p.transform.position = pos;
        p.transform.rotation = Quaternion.LookRotation(facing);
        if (body != null)
        {
            body.position = pos;
            body.linearVelocity = Vector3.zero;
        }

        p.SetLookDir(facing);
        Physics.SyncTransforms();
    }
}
