// ClimbInputHooks.cs - TestLab hooks that press the game's Jump button and read the last climb decision.
// kydl:test-only - presses the game's own Jump button through DrakesTestLab's input injector; reads the last climb
// decision

using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using GrabAndClimbIt.Core;
using GrabAndClimbIt.Features.LedgeClimb.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Testing.TestHooks;

/// <summary>
///     Real key input for the climb tests (user 2026-12-07: the first tests set the move direction and called Jump()
///     themselves, so the path keyboard -> PlayerController -> SetControls -> Jump was never tested). A suite holds W
///     with the built-in step <c>{"do":"pressKey","button":"Forward","frames":N}</c>; that step waits until every held
///     key is up, so the Jump presses that must happen WHILE W is held are armed here first and fired through the same
///     DrakesTestLab injector (DrakesTestLab.Automation.InputInjector.PressButton), which the game reads as a real
///     button press.
/// </summary>
internal static class ClimbInputHooks
{
    private const string InjectorType = "DrakesTestLab.Automation.InputInjector";
    private const int FirstPress = 1;
    private const int SecondPress = 2;
    private static MethodInfo s_press;
    private static float s_startY;
    private static float s_maxY;
    private static bool s_tracking;

    private static MethodInfo Press =>
        s_press ?? (s_press = StaticPressButton(AccessTools.TypeByName(InjectorType)));

    // the injector also has an instance overload of the same name: only the static one takes (button, frames)
    private static MethodInfo StaticPressButton(Type injector)
    {
        return injector == null
            ? null
            : AccessTools.GetDeclaredMethods(injector).FirstOrDefault(m => m.IsStatic && m.Name == "PressButton");
    }

    /// <summary>
    ///     Arms a Jump press <paramref name="seconds" /> s from now and, when <paramref name="again" /> &gt; 0, a
    ///     second one that many s later (the wall-contact double jump). Seconds, not frames: the lab runs at ~150 fps.
    ///     Expected outcome: "jump armed at +S s
    ///     (and +T s)";
    ///     "no input injector" without DrakesTestLab.
    /// </summary>
    [TestHook("GrabAndClimbIt.jumpAfter")]
    private static string JumpAfter(double seconds, double again = 0)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ClimbInputHooks.JumpAfter(seconds={seconds}, again={again})");
        }

        Player p = Player.m_localPlayer;
        if (p == null || Press == null)
        {
            string why = p == null ? "no player" : "no input injector (" + InjectorType + ".PressButton not found)";
            ModLog.Warn("ClimbInputHooks: jump not armed - " + why);
            return why;
        }

        p.StartCoroutine(Presses((float)seconds, (float)again));
        string result = "jump armed at +" + seconds.ToString("0.00") + " s" +
                        (again > 0 ? " and +" + (seconds + again).ToString("0.00") + " s" : "");
        ModLog.Info("ClimbInputHooks: " + result + " (frame " + Time.frameCount + ")");
        return result;
    }

    private static IEnumerator Presses(float seconds, float again)
    {
        yield return new WaitForSeconds(seconds);
        Fire(FirstPress);
        if (again <= 0f)
        {
            yield break;
        }

        yield return new WaitForSeconds(again);
        Fire(SecondPress);
    }

    private static void Fire(int n)
    {
        Player p = Player.m_localPlayer;
        // held ~0.08 s like a real key: the game reads Jump in its 50 Hz physics step (PlayerController.FixedUpdate,
        // held-now-not-before), a 2-frame press at ~150 fps fell between two steps and was lost (TestLab reach1)
        int hold = Mathf.Max(4, Mathf.CeilToInt(0.08f / Mathf.Max(0.001f, Time.unscaledDeltaTime)));
        // DrakesTestLab 2026-12: PressButton(name, holdFrames, down); older versions: PressButton(name, holdFrames)
        object[] args = Press.GetParameters().Length >= 3
            ? new object[] { "Jump", hold, true }
            : new object[] { "Jump", hold };
        Press.Invoke(null, args);
        ModLog.Info("ClimbInputHooks: Jump press " + n + " at frame " + Time.frameCount + " held " + hold + " frames" +
                    (p != null
                        ? ", feet " + p.transform.position.ToString("F2") + ", on ground " + p.IsOnGround() +
                          ", above ground " + LedgeProbe.HeightAboveGround(p.transform.position).ToString("0.00") + " m"
                        : ""));
    }

    /// <summary>
    ///     Forgets the last decision, so a press that never reaches the game reads "&lt;none&gt;" instead of the
    ///     previous test's answer.
    /// </summary>
    [TestHook("GrabAndClimbIt.clearDecision")]
    private static string ClearDecision()
    {
        LedgeClimbFeature.ResetLastDecision();
        const string outcome = "cleared";
        ModLog.Info($"ClimbInputHooks: last decision {outcome}");
        return outcome;
    }

    /// <summary>
    ///     The last real jump press's decision with all its inputs ("climb: ..." / "vanilla jump (reason): ..."), or "
    ///     &lt;none&gt;".
    /// </summary>
    [TestHook("GrabAndClimbIt.lastDecision")]
    private static string LastDecision()
    {
        string d = LedgeClimbFeature.LastDecision;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("ClimbInputHooks.LastDecision: returns " + d);
        }

        return d;
    }

    /// <summary>
    ///     Checks the last press's top against the world without the probe: a ray straight down at the same spot from
    ///     10 m above. Expected outcome: "top matches (probe Y, world Y, off D m)" within 0.1 m; "top OFF ..."
    ///     otherwise; "no top" when the press found none.
    /// </summary>
    [TestHook("GrabAndClimbIt.lastTopCheck")]
    private static string LastTopCheck()
    {
        Vector3 top = LedgeClimbFeature.LastTop;
        if (top == Vector3.zero)
        {
            const string outcome = "no top";
            ModLog.Info($"ClimbInputHooks: last top check - {outcome}");
            return outcome;
        }

        int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
        bool hit = Physics.Raycast(top + Vector3.up * 10f, Vector3.down, out RaycastHit h, 20f, mask,
            QueryTriggerInteraction.Ignore);
        float off = hit ? Mathf.Abs(h.point.y - top.y) : float.PositiveInfinity;
        string r = (off <= 0.1f ? "top matches" : "top OFF") + " (probe " + top.y.ToString("0.00") + ", world " +
                   (hit ? h.point.y.ToString("0.00") : "<none>") + ", off " + off.ToString("0.00") + " m)";
        ModLog.Info("ClimbInputHooks: last top check - " + r + " at " + top.ToString("F2"));
        return r;
    }

    /// <summary>
    ///     Starts recording the player's highest point (to measure what a jump really reaches). Expected outcome:
    ///     "tracking from Y".
    /// </summary>
    [TestHook("GrabAndClimbIt.trackHeight")]
    private static string TrackHeight()
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            return "no player";
        }

        s_startY = s_maxY = p.transform.position.y;
        bool running = s_tracking;
        s_tracking = true; // before StartCoroutine: the coroutine runs to its first yield at once
        if (!running)
        {
            p.StartCoroutine(Track());
        }

        ModLog.Info("ClimbInputHooks: tracking the feet height from " + s_startY.ToString("0.00"));
        return "tracking from " + s_startY.ToString("0.00");
    }

    private static IEnumerator Track()
    {
        while (s_tracking && Player.m_localPlayer != null)
        {
            s_maxY = Math.Max(s_maxY, Player.m_localPlayer.transform.position.y);
            yield return null;
        }
    }

    /// <summary>
    ///     Stops recording. Expected outcome: "feet rose R m" (the highest point above where the recording started).
    /// </summary>
    [TestHook("GrabAndClimbIt.trackedHeight")]
    private static string TrackedHeight()
    {
        s_tracking = false;
        string r = "feet rose " + (s_maxY - s_startY).ToString("0.00") + " m";
        ModLog.Info("ClimbInputHooks: " + r + " (from " + s_startY.ToString("0.00") + " to " + s_maxY.ToString("0.00") +
                    ")");
        return r;
    }
}
