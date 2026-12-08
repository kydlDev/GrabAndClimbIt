// ModTestHooks.cs - the DrakesTestLab hooks of the GrabAndClimbIt suite.

using GrabAndClimbIt.Bootstrap;
using GrabAndClimbIt.Features.LedgeClimb.Infrastructure;
using GrabAndClimbIt.Presentation.Hub.Registration;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using UnityEngine;

namespace GrabAndClimbIt.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks (spec 8.7) for the suite in tests/TestLab/suites/GrabAndClimbIt. A hook is a static method
///     with
///     [TestHook("name")];
///     DrakesTestLab finds it by the attribute's NAME (the mod has no reference to DrakesTestLab; TestHookAttribute
///     comes from KydlCore.dll: KydlCore.Common.TestHookAttribute,
///     KydlCore\KydlCore-Mod\src\Shared\Common\TestLabSupport.cs). Names start with "GrabAndClimbIt." so two mods never
///     clash. Hooks call the REAL code paths (the command dispatcher, the feature registry), never a copy of a rule.
///     Only add a hook where a normal player action or a built-in check cannot reach the behaviour. Reads return short
///     values a suite compares with expect / contains / notContains / regex (NOT min / max: a `do: hook` step silently
///     ignores them, PROJECT_RULES 21 - numeric limits go into `wait until`, a `check` step or `asserts`). A hook that
///     returns false for a reason logs that reason (throttled, ModLog.IsDue): lessons\DIAGNOSTIC_LOGGING.md section 3.
/// </summary>
internal static class ModTestHooks
{
    // the wall a test placed with wallAhead (pieces are not removed by killall: removeWall does it) stone_wall_4x2 is 2
    // m high at scale 1: the test wall is scaled to the asked height.
    private const float WallPrefabHeight = 2f;

    // the player's movement input, written the way the game's own input code writes it (Player.SetControls ->
    // m_moveDir)
    private static readonly AccessTools.FieldRef<Character, Vector3> MoveDir =
        AccessTools.FieldRefAccess<Character, Vector3>("m_moveDir");

    private static GameObject s_wall;

    /// Every test starts here (MIGRATION_PLAN C26, lessons TESTLAB_PLAYBOOK): the player on the open arena spot 70 m
    /// from the lab start, facing +z, god mode on.
    [TestHook("GrabAndClimbIt.arena")]
    private static string Arena()
    {
        return TestArena.MovePlayer();
    }

    /// All Startup_* / World_* checks of InGameTests (the ones Kydl.GameProbe runs): "PASS: ..." or "FAIL: ...".
    [TestHook("GrabAndClimbIt.selftest")]
    private static string SelfTest()
    {
        return TestLabSupport.RunInGameTests(typeof(InGameTests));
    }

    /// Is the feature running (FeatureRegistry state after its Enable switches)?
    [TestHook("GrabAndClimbIt.featureRunning")]
    private static bool FeatureRunning(string id)
    {
        return ModInstaller.Current != null && ModInstaller.Current.Features.IsRunning(id);
    }

    /// What a jump press would decide right now, with every input (the same builder as the Jump patch): "climb: ..." or
    /// "vanilla jump (reason): ...". walking = true evaluates with the forward movement walkJump sets (a standing
    /// player is "not moving forward" by
    /// design);
    /// the input is restored.
    [TestHook("GrabAndClimbIt.probe")]
    private static string Probe(bool walking = true)
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            return "no player";
        }

        Vector3 before = MoveDir(p);
        MoveDir(p) = walking ? Vector3.ProjectOnPlane(p.GetLookDir(), Vector3.up).normalized : Vector3.zero;
        OperationResponse<float> decision = LedgeClimbFeature.Evaluate(p, out _, out string facts);
        MoveDir(p) = before;
        return (decision.IsSuccess ? "climb" : "vanilla jump (" + decision.Reason + ")") + ": " + facts;
    }

    /// Is a climb running right now?
    [TestHook("GrabAndClimbIt.climbing")]
    private static bool Climbing()
    {
        return ClimbController.Active != null;
    }

    /// Places a stone_wall_4x2 (rip: 4 x 2 x 1 m) with its face `distance` m in front of the player, facing them,
    /// scaled to `height` m (D-018 height matrix 1.5..4.2 m; the scale is local only, fine for a test piece). Spawn
    /// steps are relative to the test START, not to the player after the arena move, so the wall is placed here.
    /// Returns where it went and how high its top really is above the feet.
    [TestHook("GrabAndClimbIt.wallAhead")]
    private static string WallAhead(double distance, double height = 2.0)
    {
        Player p = Player.m_localPlayer;
        GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab("stone_wall_4x2") : null;
        if (p == null || prefab == null)
        {
            return "no wall: player=" + (p != null) + ", prefab=" + (prefab != null);
        }

        if (s_wall != null)
        {
            RemoveWall();
        }

        Vector3 ahead = Vector3.ProjectOnPlane(p.GetLookDir(), Vector3.up).normalized;
        Vector3 pos = p.transform.position +
                      ahead * ((float)distance + 0.5f); // + half the 1 m thickness, if the pivot is centred
        s_wall = Object.Instantiate(prefab, pos, Quaternion.LookRotation(ahead));
        s_wall.transform.localScale = new Vector3(1f, (float)height / WallPrefabHeight, 1f);
        Physics.SyncTransforms();
        // stone_wall_4x2 has its pivot in its middle (run climb1: half of it was in the ground): stand it on the ground
        // at the player's feet
        Bounds bounds = SolidBounds(s_wall, pos);
        // on the measured ground, not on the player's y (reach2: the player hovered 8 cm up, a "3.8 m" wall was 3.88 m
        // above the ground)
        float ground = p.transform.position.y - LedgeProbe.HeightAboveGround(p.transform.position);
        s_wall.transform.position += Vector3.up * (ground - bounds.min.y);
        Physics.SyncTransforms();
        bounds = SolidBounds(s_wall, s_wall.transform.position);
        string where = "wall at " + s_wall.transform.position.ToString("F2") + ", solid bounds min " +
                       bounds.min.ToString("F2") + " max " + bounds.max.ToString("F2")
                       + ", top " + (bounds.max.y - ground).ToString("F2") + " m above the ground, player " +
                       p.transform.position.ToString("F2");
        ModLog.Info("ModTestHooks: " + where);
        return where;
    }

    private static Bounds SolidBounds(GameObject go, Vector3 fallback)
    {
        var bounds = new Bounds(fallback, Vector3.zero);
        bool any = false;
        foreach (Collider c in go.GetComponentsInChildren<Collider>())
        {
            if (c.isTrigger || !c.enabled)
            {
                continue;
            }

            if (any)
            {
                bounds.Encapsulate(c.bounds);
            }
            else
            {
                bounds = c.bounds;
            }

            any = true;
        }

        return bounds;
    }

    /// Shows / hides the test wall's meshes (its colliders stay): a camera in FRONT of the climber looks through the
    /// wall at him. Expected outcome: "wall shown" / "wall hidden (N renderers)"; "no wall".
    [TestHook("GrabAndClimbIt.wallVisible")]
    private static string WallVisible(bool visible)
    {
        if (s_wall == null)
        {
            return "no wall";
        }

        Renderer[] renderers = s_wall.GetComponentsInChildren<Renderer>();
        foreach (Renderer r in renderers)
        {
            r.enabled = visible;
        }

        string result = (visible ? "wall shown" : "wall hidden") + " (" + renderers.Length + " renderers)";
        ModLog.Info("ModTestHooks: " + result);
        return result;
    }

    /// <summary>
    ///     Turns the player's view back to the test wall (g16d-1: the view had turned 137 degrees between wallAhead and
    ///     the jump press, so W walked away from the wall). Expected outcome: "facing the wall"; "no wall" / "no
    ///     player".
    /// </summary>
    [TestHook("GrabAndClimbIt.faceWall")]
    private static string FaceWall()
    {
        Player p = Player.m_localPlayer;
        string result;
        if (s_wall == null || p == null)
        {
            result = s_wall == null ? "no wall" : "no player";
        }
        else
        {
            Vector3 before = p.GetLookDir();
            p.SetLookDir(s_wall.transform.forward);
            result = "facing the wall: look " + before.ToString("F2") + " -> " + p.GetLookDir().ToString("F2");
        }

        ModLog.Info("ModTestHooks.FaceWall: " + result);
        return result;
    }

    /// Removes the wall placed by wallAhead. Returns "removed" or "no wall".
    [TestHook("GrabAndClimbIt.removeWall")]
    private static string RemoveWall()
    {
        if (s_wall == null)
        {
            return "no wall";
        }

        ZNetView nview = s_wall.GetComponent<ZNetView>();
        if (nview != null && nview.IsValid())
        {
            ZNetScene.instance.Destroy(s_wall);
        }
        else
        {
            Object.Destroy(s_wall);
        }

        s_wall = null;
#pragma warning disable S4055 // D-030: log and TestLab hook text, not player text
        ModLog.Info("ModTestHooks: test wall removed");
        return "removed";
#pragma warning restore S4055
    }

    /// Turns the player's view `degrees` to the right (90 = looking along the wall): the third-person camera then sits
    /// beside the climber.
    [TestHook("GrabAndClimbIt.lookSide")]
    private static string LookSide(double degrees)
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            return "no player";
        }

        Vector3 dir = Quaternion.AngleAxis((float)degrees, Vector3.up) * p.transform.forward;
        p.SetLookDir(dir);
        return "look " + dir.ToString("F2") + " (body faces " + p.transform.forward.ToString("F2") + ")";
    }

    /// Holds the running climb at clip time `time` s (side screenshots). Returns "frozen at t=..." or "not climbing".
    [TestHook("GrabAndClimbIt.climbFreeze")]
    private static string ClimbFreeze(double time)
    {
        ClimbController c = ClimbController.Active != null
            ? ClimbController.Active.GetComponent<ClimbController>()
            : null;
        return c != null ? c.FreezeAt((float)time) : "not climbing";
    }

    /// Lets a frozen climb play on. Returns true when a climb was running.
    [TestHook("GrabAndClimbIt.climbResume")]
    private static bool ClimbResume()
    {
        ClimbController c = ClimbController.Active != null
            ? ClimbController.Active.GetComponent<ClimbController>()
            : null;
        return c != null && c.ResumeClimb();
    }

    /// The outcome of the last climb: "done ontop=True palmsOk=True rise=... climbed=... palm=..."
    /// (ClimbController.LastResult).
    [TestHook("GrabAndClimbIt.lastClimb")]
    private static string LastClimb()
    {
        return ClimbController.LastResult;
    }

    /// Is the settings tab registered in the KY hub right now? It must stay while Enable Mod is off, or the player
    /// cannot switch the mod back on.
    [TestHook("GrabAndClimbIt.settingsTab")]
    private static bool SettingsTab()
    {
        return KyHub.HasTab(Plugin.ModGuid, HubTabs.SettingsId);
    }
}
