// LedgeClimbFeature.cs - the ledge climb feature adapter: loads the clip and path, starts climbs.

using System;
using GrabAndClimbIt.Bootstrap;
using GrabAndClimbIt.Configuration;
using GrabAndClimbIt.Core;
using GrabAndClimbIt.Features.LedgeClimb.Domain;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GrabAndClimbIt.Features.LedgeClimb.Infrastructure;

/// <summary>
///     The ledge climb feature (D-004..D-010), the adapter: on Start it loads the clip and its path from the mod
///     bundle;
///     at a jump press (<see cref="TryStartClimb" />, called by the Jump patch) it reads the game into
///     <see cref="LedgeShape" /> + <see cref="ClimberState" />, asks <see cref="LedgeRules" />, and hands an accepted
///     ledge to the player's <see cref="ClimbController" />. Gate: Enable Mod.
/// </summary>
internal sealed class LedgeClimbFeature : IFeature
{
    internal const string FeatureId = "ledgeclimb";
    private const string ClipAsset = "GrabClimb";
    private const string PathAsset = "GrabClimbPath";

    private AnimationClip _clip;
    private ClimbPath _path;

    internal LedgeClimbFeature()
    {
        bool replaced = Instance != null;
        Instance = this;
        ModLog.Verbose($"LedgeClimbFeature: created - replaced an older instance={replaced}, id={FeatureId}");
    }

    /// <summary>The installed feature (the Harmony patches ask it). Null before install.</summary>
    internal static LedgeClimbFeature Instance { get; private set; }

    /// <summary>Started and its assets are loaded: only then does a jump press probe the world.</summary>
    internal bool Running { get; private set; }

    /// <summary>
    ///     The last real jump press's decision and inputs, for TestLab ("climb: ..." / "vanilla jump (reason): ..."); "
    ///     &lt;none&gt;" before the first.
    /// </summary>
    internal static string LastDecision { get; private set; } = "<none>";

    /// <summary>
    ///     The top point the last real jump press found (world; zero when no top was found), for TestLab height checks.
    /// </summary>
    internal static Vector3 LastTop { get; private set; }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.FeatureOn(null);
        if (ModLog.IsDue("LedgeClimbFeature.IsEnabled", RuleLog.DetailSeconds))
        {
            ModLog.Every("LedgeClimbFeature.IsEnabled", RuleLog.DetailSeconds,
                $"LedgeClimbFeature.IsEnabled: returns {enabled} - running={Running}");
        }

        return enabled;
    }

    public bool Start()
    {
        Running = LoadAssets(out string problem);
        ModLog.State("ledge climb feature", "stopped", Running ? "started" : "failed",
            Running
                ? $"clip {_clip.name} {_clip.length:0.00}s, path {_path.SampleCount} samples, " +
                  $"rise {_path.ClipRise:0.00}m"
                : problem);
        {
            bool returnedAt42 = Running;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"LedgeClimbFeature.Start: returns {returnedAt42} (line 42)");
            }

            return returnedAt42;
        }
    }

    public bool Stop()
    {
        Running = false;
        ClimbController controller =
            Player.m_localPlayer != null ? Player.m_localPlayer.GetComponent<ClimbController>() : null;
        bool idle = controller == null || controller.Finish(false, "feature stopped");
        ModLog.State("ledge climb feature", "started", "stopped", $"running climb ended={idle}");
        return idle;
    }

    /// <summary>
    ///     TestLab only: forgets the last decision and top (a press that never arrives then reads "&lt;none&gt;").
    /// </summary>
    internal static void ResetLastDecision()
    {
        LastDecision = "<none>";
        LastTop = Vector3.zero;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"LedgeClimbFeature.ResetLastDecision: cleared - decision={LastDecision}, top={LastTop:F2}");
        }
    }

    /// <summary>
    ///     Expected outcome: true when the jump press started a climb (the Jump patch then skips the vanilla jump).
    /// </summary>
    internal bool TryStartClimb(Player player)
    {
        if (!Running || ClimbController.Active != null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("LedgeClimbFeature.TryStartClimb:57", RuleLog.StatusSeconds,
                    $"LedgeClimbFeature.TryStartClimb: returns false (line 57) - inputs (player={player})");
            }

            return false;
        }

        OperationResponse<float> decision = Evaluate(player, out LedgeGeometry ledge, out string facts);
        ModLog.Decision("ledge climb", decision.IsSuccess ? "climb" : $"vanilla jump ({decision.Reason})", facts);
        LastDecision = (decision.IsSuccess ? "climb" : "vanilla jump (" + decision.Reason + ")") + ": " + facts;
        LastTop = ledge.TopPoint;
        if (!decision.IsSuccess)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("LedgeClimbFeature.TryStartClimb:rejected", RuleLog.StatusSeconds,
                    $"LedgeClimbFeature.TryStartClimb: returns false - {decision.Reason}");
            }

            return false;
        }

        ClimbController controller = player.GetComponent<ClimbController>();
        if (controller == null)
        {
            controller = player.gameObject.AddComponent<ClimbController>(); // Unity's == null, not ??
        }

        {
            var timing = new ReachTiming(ModSettings.ReachSecondsPerMetre.Value, ModSettings.MaxReachSeconds.Value);
            bool returnedAt71 = controller.Begin(player, _path, _clip, ledge, ModSettings.StandBeyondEdge.Value,
                ModSettings.BlendSeconds.Value, timing);
            if (RuleLog.IsOn())
            {
                ModLog.Every("LedgeClimbFeature.TryStartClimb:71", RuleLog.StatusSeconds,
                    $"LedgeClimbFeature.TryStartClimb: returns {returnedAt71} (line 71)");
            }

            return returnedAt71;
        }
    }

    /// <summary>
    ///     Reads the game into the rule's inputs and asks <see cref="LedgeRules" /> (the one input builder: the Jump
    ///     patch and the TestLab probe hook both use it). Expected outcome: the decision; <paramref name="facts" />
    ///     names every input with units.
    /// </summary>
    internal static OperationResponse<float> Evaluate(Player player, out LedgeGeometry ledge, out string facts)
    {
        var reaches = new LedgeReach(ModSettings.MaxGroundReach.Value, ModSettings.MaxAirReach.Value,
            ModSettings.MinAirReach.Value);
        var limits = new LedgeLimits(ModSettings.MinLedgeHeight.Value, ModSettings.MaxLedgeHeight.Value, reaches,
            ModSettings.MaxWallDistance.Value, ModSettings.MinTopNormalY.Value, ModSettings.MinForwardInput.Value);
        Vector3 move = player.GetMoveDir();
        // "walk forward" is relative to where the player looks: the body itself turns toward the movement
        Vector3 facing = Vector3.ProjectOnPlane(player.GetLookDir(), Vector3.up).normalized;
        Vector3 direction = move.sqrMagnitude > 0.01f ? move : facing;
        ClimberState climber = ReadClimber(player, move, facing);
        // D-018: on the ground the probe looks as high as a jump reaches, in the air as high as the hands reach from
        // where the player is
        float reach = climber.OnGround ? limits.MaxGroundReach : limits.MaxAirReach;
        LedgeShape shape = LedgeProbe.Read(player.transform.position, direction, reach, limits, out ledge);
        OperationResponse<float> decision = LedgeRules.Decide(shape, climber, limits);
        facts = $"{shape}, {climber}, feet={player.transform.position:F2}";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"LedgeClimbFeature.Evaluate: returns {decision} - {facts}, limits=[{limits}]");
        }

        return decision;
    }

    private static ClimberState ReadClimber(Player player, Vector3 move, Vector3 facing)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("LedgeClimbFeature.ReadClimber", RuleLog.StatusSeconds,
                $"LedgeClimbFeature.ReadClimber(player={player}, move={move}, facing={facing})");
        }

        // any state in which the game itself drives the body (read once per jump press, not per frame)
        bool[] states =
        {
            player.IsDead(), player.InAttack(), player.InDodge(), player.IsSwimming(), player.IsAttached(),
            player.IsStaggering(), player.IsKnockedBack(), player.IsSitting(), player.IsTeleporting(),
            player.IsDebugFlying(), player.InPlaceMode()
        };
        bool busy = Array.IndexOf(states, true) >= 0;
        float forward = move.sqrMagnitude > 0.01f ? Mathf.Clamp01(Vector3.Dot(move.normalized, facing)) : 0f;
        {
            var returnedAt80 = new ClimberState(player.IsOnGround(), player.IsEncumbered(), busy, forward,
                LedgeProbe.HeightAboveGround(player.transform.position));
            if (RuleLog.IsOn())
            {
                ModLog.Every("LedgeClimbFeature.ReadClimber:80", RuleLog.StatusSeconds,
                    $"LedgeClimbFeature.ReadClimber: returns {returnedAt80} (line 80)");
            }

            return returnedAt80;
        }
    }

    private bool LoadAssets(out string problem)
    {
        AssetBundle bundle = Plugin.Bundle;
        ModLog.Verbose($"LedgeClimbFeature.LoadAssets: bundle={NameOf(bundle)}, clip={ClipAsset}, path={PathAsset}");
        _clip = FromBundle<AnimationClip>(bundle, ClipAsset);
        TextAsset pathText = FromBundle<TextAsset>(bundle, PathAsset);
        string parseError = null;
        _path = pathText != null ? ClimbPath.Parse(pathText.text, out parseError) : null;
        problem = AssetProblem(bundle, pathText, parseError);
        bool loaded = problem == null;
        ModLog.Verbose($"LedgeClimbFeature.LoadAssets: returns {loaded} - problem={problem ?? "<none>"}");
        return loaded;
    }

    /// <summary>
    ///     The asset <paramref name="name" /> of the mod bundle, null when the bundle or the asset is missing.
    /// </summary>
    private static T FromBundle<T>(AssetBundle bundle, string name) where T : Object
    {
        T asset = bundle != null ? bundle.LoadAsset<T>(name) : null;
        ModLog.Verbose(
            $"LedgeClimbFeature.FromBundle: returns {NameOf(asset)} - {typeof(T).Name} '{name}', " +
            $"bundle={NameOf(bundle)}");
        return asset;
    }

    /// <summary>
    ///     What keeps the climb from starting (the first missing piece), null when the clip and the path are both
    ///     usable.
    /// </summary>
    private string AssetProblem(AssetBundle bundle, TextAsset pathText, string parseError)
    {
        string problem = null;
        if (bundle == null)
        {
            problem = "no mod bundle loaded";
        }
        else if (_clip == null)
        {
            problem = $"clip '{ClipAsset}' missing in the bundle";
        }
        else if (pathText == null)
        {
            problem = $"path '{PathAsset}' missing in the bundle";
        }
        else if (_path == null)
        {
            problem = $"path '{PathAsset}' unreadable: {parseError}";
        }
        else
        {
            // clip and path are loaded: no problem
        }

        ModLog.Verbose($"LedgeClimbFeature.AssetProblem: returns {problem ?? "<none>"}");
        return problem;
    }

    private static string NameOf(Object asset)
    {
        string name = asset != null ? asset.name : "<none>";
        ModLog.Verbose($"LedgeClimbFeature.NameOf: returns {name}");
        return name;
    }
}
