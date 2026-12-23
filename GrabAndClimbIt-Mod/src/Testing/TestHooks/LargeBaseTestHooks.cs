// LargeBaseTestHooks.cs - TEST ONLY: what does the ledge check of a jump cost in a big base?

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using GrabAndClimbIt.Features.LedgeClimb.Infrastructure;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GrabAndClimbIt.Testing.TestHooks;

/// <summary>
///     TEST ONLY (user 2026-12-23: every mod gets a test with large amounts): builds a field of walls and times the
///     check that runs at every jump press.
/// </summary>
internal static class LargeBaseTestHooks
{
    private const int Columns = 40;
    private const int Decimals = 3;
    private const float FirstRowMetres = 6f;
    private const float SpacingMetres = 1f;

    private static readonly List<GameObject> Built = new();

    /// Puts `count` pieces of the prefab on the ground in front of the player. Expected outcome: "built N".
    [TestHook("GrabAndClimbIt.largeBuild")]
    private static string Build(string prefab, int count)
    {
        GameObject source = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        for (int i = 0; source != null && i < count; i++)
        {
            int place = Built.Count;
            float dx = (place % Columns - Columns / 2f) * SpacingMetres;
            float dz = FirstRowMetres + place / Columns * SpacingMetres;
            Built.Add(Object.Instantiate(source, TestArena.InFront(dx, dz), Quaternion.identity));
        }

        string text = source != null ? "built " + count : "Failed: no prefab " + prefab;
        ModLog.Info($"LargeBase: {text}, {Built.Count} in all");
        return text;
    }

    /// Takes every built piece away again. Expected outcome: "cleared N".
    [TestHook("GrabAndClimbIt.largeClear")]
    private static string Clear()
    {
        List<GameObject> left = Built.Where(go => go != null).ToList();
        left.ForEach(ZNetScene.instance.Destroy);
        Built.Clear();
        ModLog.Info($"LargeBase: cleared {left.Count} piece(s)");
        return "cleared " + left.Count;
    }

    /// The mean of `times` ledge checks in milliseconds. Expected outcome: a small part of a frame.
    [TestHook("GrabAndClimbIt.largeCheckMs")]
    private static double CheckMs(int times)
    {
        Player player = Player.m_localPlayer;
        string facts = string.Empty;
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < times; i++)
        {
            LedgeClimbFeature.Evaluate(player, out _, out facts);
        }

        double mean = watch.Elapsed.TotalMilliseconds / times;
        ModLog.Info(string.Format(CultureInfo.InvariantCulture,
            "LargeBase result: {0} ledge checks among {1} built piece(s): mean {2:0.000} ms - {3}", times,
            Built.Count, mean, facts));
        return Math.Round(mean, Decimals);
    }
}
