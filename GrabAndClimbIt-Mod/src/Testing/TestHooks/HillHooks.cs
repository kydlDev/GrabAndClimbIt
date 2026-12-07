// kydl:test-only - finds the hills of the test world and puts the player on a slope of a chosen steepness
using System;
using System.Collections.Generic;
using System.Linq;
using GrabAndClimbIt.Core;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Testing.TestHooks
{
    /// <summary>
    /// Slope tests on the kydlFlat world's hills (user 2026-12-07: "the height of the object is correctly checked" on every kind of slope).
    /// findHills raycasts the loaded terrain around the player in a grid and keeps the prominent local highs; hillSpot stands the player at the
    /// foot of hill N on the spot whose uphill slope (over the next metre) is closest to the asked angle, facing uphill. The tests then press
    /// W + Space for real and compare the probe's top with the world (ClimbInputHooks.lastTopCheck).
    /// </summary>
    internal static class HillHooks
    {
        const float SkyY = 400f;
        static readonly List<Vector3> s_hills = new List<Vector3>();

        static int TerrainMask => LayerMask.GetMask("terrain", "static_solid", "Default");

        static bool Ground(float x, float z, out float y)
        {
            bool hit = Physics.Raycast(new Vector3(x, SkyY, z), Vector3.down, out RaycastHit h, SkyY + 200f, TerrainMask, QueryTriggerInteraction.Ignore);
            y = hit ? h.point.y : 0f;
            return hit;
        }

        /// <summary>
        /// Expected outcome: "N hills: #0 (x, z) top Y, prominence P m, steepest S deg; ..." (most prominent first, at most 8), remembered for hillSpot.
        /// </summary>
        [TestHook("GrabAndClimbIt.findHills")]
        static string FindHills(double radius = 200, double step = 4, double minProminence = 2.5)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"HillHooks.FindHills(radius={radius}, step={step}, minProminence={minProminence})");
            Player p = Player.m_localPlayer;
            if (p == null) return "no player";
            Vector3 c = p.transform.position;
            int n = (int)(radius / step);
            var h = new float?[(2 * n) + 1, (2 * n) + 1];
            for (int i = -n; i <= n; i++)
                for (int j = -n; j <= n; j++)
                    if (Ground(c.x + (i * (float)step), c.z + (j * (float)step), out float y)) h[i + n, j + n] = y;
            int win = Math.Max(2, (int)(12 / step));
            int far = Math.Max(win + 1, (int)(30 / step));
            var found = new List<(Vector3 pos, float prom, float steep)>();
            for (int i = far; i < (2 * n) + 1 - far; i++)
                for (int j = far; j < (2 * n) + 1 - far; j++)
                {
                    if (h[i, j] == null) continue;
                    float y = h[i, j].Value;
                    bool top = true;
                    float low = y, steep = 0f;
                    for (int a = -far; a <= far && top; a++)
                        for (int b = -far; b <= far; b++)
                        {
                            float? v = h[i + a, j + b];
                            if (v == null) continue;
                            if (Math.Abs(a) <= win && Math.Abs(b) <= win && v.Value > y) { top = false; break; }
                            low = Math.Min(low, v.Value);
                        }
                    if (!top || y - low < minProminence) continue;
                    for (int a = -far; a < far; a++)
                        for (int b = -far; b <= far; b++)
                        {
                            float? v0 = h[i + a, j + b], v1 = h[i + a + 1, j + b];
                            if (v0 != null && v1 != null) steep = Math.Max(steep, Mathf.Atan(Math.Abs(v1.Value - v0.Value) / (float)step) * Mathf.Rad2Deg);
                        }
                    var pos = new Vector3(c.x + ((i - n) * (float)step), y, c.z + ((j - n) * (float)step));
                    if (found.Any(f => Vector3.Distance(f.pos, pos) < 40f)) continue;   // a plateau is one hill, not many
                    found.Add((pos, y - low, steep));
                }
            s_hills.Clear();
            var best = found.OrderByDescending(f => f.prom).Take(8).ToList();
            s_hills.AddRange(best.Select(f => f.pos));
            string r = best.Count + " hills: " + string.Join("; ", best.Select((f, k) => "#" + k + " (" + f.pos.x.ToString("0") + ", " + f.pos.z.ToString("0") + ") top " + f.pos.y.ToString("0.0") + ", prominence " + f.prom.ToString("0.0") + " m, steepest " + f.steep.ToString("0") + " deg"));
            ModLog.Info("HillHooks: scanned " + ((2 * n) + 1) * ((2 * n) + 1) + " points around " + c.ToString("F0") + " - " + r);
            return r;
        }

        /// <summary>
        /// Moves the player onto the ground at (<paramref name="x"/>, <paramref name="z"/>) facing north, so the zones there load (kydlFlat's hills
        /// lie ~130 m south of the arena, outside the zones loaded at the arena). Expected outcome: "player at P (ground from the world generator)".
        /// </summary>
        [TestHook("GrabAndClimbIt.goTo")]
        static string GoTo(double x, double z)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"HillHooks.GoTo(x={x}, z={z})");
            Player p = Player.m_localPlayer;
            if (p == null) return "no player";
            float y = Ground((float)x, (float)z, out float hit) ? hit : (ZoneSystem.instance != null ? ZoneSystem.instance.GetGroundHeight(new Vector3((float)x, 0f, (float)z)) : p.transform.position.y);
            var pos = new Vector3((float)x, y + 0.3f, (float)z);
            Teleport(p, pos, Vector3.forward);
            string r = "player at " + pos.ToString("F1");
            ModLog.Info("HillHooks: " + r);
            return r;
        }

        /// <summary>
        /// Writes the terrain around the player to BepInEx/cache/GrabAndClimbIt/terrain-map.csv (x, z, raycast height or empty when that zone is not
        /// loaded, world-generator height) to see where the world's hills are. Expected outcome: "map written: N points, H hits, heights LO..HI m (highest at X, Z)".
        /// </summary>
        [TestHook("GrabAndClimbIt.terrainMap")]
        static string TerrainMap(double radius = 300, double step = 5)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"HillHooks.TerrainMap(radius={radius}, step={step})");
            Player p = Player.m_localPlayer;
            if (p == null) return "no player";
            Vector3 c = p.transform.position;
            string dir = System.IO.Path.Combine(BepInEx.Paths.CachePath, "GrabAndClimbIt");
            System.IO.Directory.CreateDirectory(dir);
            string file = System.IO.Path.Combine(dir, "terrain-map.csv");
            var sb = new System.Text.StringBuilder("x,z,ray,gen\n");
            int points = 0, hits = 0;
            float lo = float.MaxValue, hi = float.MinValue;
            Vector3 top = c;
            for (float x = -(float)radius; x <= radius; x += (float)step)
                for (float z = -(float)radius; z <= radius; z += (float)step)
                {
                    float wx = c.x + x, wz = c.z + z;
                    bool hit = Ground(wx, wz, out float y);
                    float gen = WorldGenerator.instance != null ? WorldGenerator.instance.GetHeight(wx, wz) : 0f;
                    sb.Append(wx.ToString("0")).Append(',').Append(wz.ToString("0")).Append(',').Append(hit ? y.ToString("0.00") : "").Append(',').Append(gen.ToString("0.00")).Append('\n');
                    points++;
                    float h = hit ? y : gen;
                    if (hit) hits++;
                    if (h < lo) lo = h;
                    if (h > hi) { hi = h; top = new Vector3(wx, h, wz); }
                }
            System.IO.File.WriteAllText(file, sb.ToString());
            string r = "map written: " + points + " points, " + hits + " hits, heights " + lo.ToString("0.0") + ".." + hi.ToString("0.0") + " m (highest at " + top.x.ToString("0") + ", " + top.z.ToString("0") + ")";
            ModLog.Info("HillHooks: " + r + " -> " + file);
            return r;
        }

        /// <summary>
        /// Stands the player at the foot of hill <paramref name="index"/> on the spot whose uphill slope over the next metre is closest to
        /// <paramref name="degrees"/> (90 = the steepest there is), 0.6 m down-slope from it, facing uphill. Expected outcome:
        /// "hill N: at P facing uphill, slope ahead A deg (asked D), rise over 1 m R1 m, over 3 m R3 m".
        /// </summary>
        [TestHook("GrabAndClimbIt.hillSpot")]
        static string HillSpot(double index, double degrees)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"HillHooks.HillSpot(index={index}, degrees={degrees})");
            Player p = Player.m_localPlayer;
            int k = (int)index;
            if (p != null && s_hills.Count == 0) FindHills();
            if (p == null || k < 0 || k >= s_hills.Count) return "no hill " + k + " (found " + s_hills.Count + "; run findHills first)";
            Vector3 c = s_hills[k];
            float bestErr = float.MaxValue, bestAngle = 0f;
            Vector3 bestAt = c, bestDir = Vector3.forward;
            for (int d = 0; d < 36; d++)
            {
                Vector3 outward = Quaternion.AngleAxis(d * 10f, Vector3.up) * Vector3.forward;
                for (float r = 2f; r < 45f; r += 0.5f)
                {
                    Vector3 at = c + (outward * r);
                    if (!Ground(at.x, at.z, out float y0) || !Ground(at.x - outward.x, at.z - outward.z, out float y1)) continue;
                    float angle = Mathf.Atan(y1 - y0) * Mathf.Rad2Deg;   // rise over the next 1 m toward the top
                    float err = Math.Abs(angle - (float)degrees);
                    if (err < bestErr) { bestErr = err; bestAngle = angle; bestAt = new Vector3(at.x, y0, at.z); bestDir = -outward; }
                }
            }
            Vector3 stand = bestAt - (bestDir * 0.6f);
            Ground(stand.x, stand.z, out float sy);
            stand.y = sy + 0.05f;
            Ground(bestAt.x + bestDir.x, bestAt.z + bestDir.z, out float r1);
            Ground(bestAt.x + (bestDir.x * 3f), bestAt.z + (bestDir.z * 3f), out float r3);
            Teleport(p, stand, bestDir);
            string res = "hill " + k + ": at " + stand.ToString("F2") + " facing uphill " + bestDir.ToString("F2") + ", slope ahead " + bestAngle.ToString("0") + " deg (asked " + degrees + "), rise over 1 m " + (r1 - bestAt.y).ToString("0.00") + " m, over 3 m " + (r3 - bestAt.y).ToString("0.00") + " m";
            ModLog.Info("HillHooks: " + res);
            return res;
        }

        static void Teleport(Player p, Vector3 pos, Vector3 facing)
        {
            var body = p.GetComponent<Rigidbody>();
            p.transform.position = pos;
            p.transform.rotation = Quaternion.LookRotation(facing);
            if (body != null) { body.position = pos; body.linearVelocity = Vector3.zero; }
            p.SetLookDir(facing);
            Physics.SyncTransforms();
        }
    }
}
