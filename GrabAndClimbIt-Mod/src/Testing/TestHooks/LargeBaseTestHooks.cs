// LargeBaseTestHooks.cs - TEST ONLY: what does the ledge check of a jump cost in a big base?

using System;
using System.Diagnostics;
using System.Globalization;
using GrabAndClimbIt.Features.LedgeClimb.Infrastructure;
using KydlCore.Common;

namespace GrabAndClimbIt.Testing.TestHooks;

/// <summary>
///     TEST ONLY (user 2026-12-23: every mod gets a test with large amounts): builds a field of walls and times the
///     check that runs at every jump press.
/// </summary>
internal static class LargeBaseTestHooks
{
    private const int Decimals = 3;

    private static readonly TestCrowd Crowd = new(40, 1f, 6f);

    /// Puts `count` pieces of the prefab on the ground in front of the player. Expected outcome: "built N".
    [TestHook("GrabAndClimbIt.largeBuild")]
    private static string Build(string prefab, int count)
    {
        return Crowd.Build(prefab, count);
    }

    /// Takes every built piece away again. Expected outcome: "cleared N".
    [TestHook("GrabAndClimbIt.largeClear")]
    private static string Clear()
    {
        return Crowd.Clear();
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
            Crowd.Built().Count, mean, facts));
        return Math.Round(mean, Decimals);
    }
}
