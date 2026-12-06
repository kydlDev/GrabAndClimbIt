using GrabAndClimbIt.Bootstrap;
using GrabAndClimbIt.Features.LedgeClimb.Infrastructure;
using GrabAndClimbIt.Presentation.Hub.Registration;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Testing.TestHooks
{
    /// <summary>
    /// DrakesTestLab hooks (spec 8.7) for the suite in tests/TestLab/suites/GrabAndClimbIt. A hook is a static method with [TestHook("name")];
    /// DrakesTestLab finds it by the attribute's NAME (the mod has no reference to DrakesTestLab; TestHookAttribute comes from KydlCore.dll:
    /// KydlCore.Common.TestHookAttribute, KydlCore\KydlCore-Mod\src\Shared\Common\TestLabSupport.cs). Names start with "GrabAndClimbIt." so two mods never clash.
    /// Hooks call the REAL code paths (the command dispatcher, the feature registry), never a copy of a rule. Only add a hook where a normal
    /// player action or a built-in check cannot reach the behaviour. Reads return short values a suite compares with expect / contains / notContains / regex (NOT min / max: a `do: hook` step silently ignores them, PROJECT_RULES 21 - numeric limits go into `wait until`, a `check` step or `asserts`). A hook that returns false for a reason logs that reason (throttled, ModLog.IsDue): lessons\DIAGNOSTIC_LOGGING.md section 3.
    /// </summary>
    internal static class ModTestHooks
    {
        /// Every test starts here (MIGRATION_PLAN C26, lessons TESTLAB_PLAYBOOK): the player on the open arena spot 70 m from the lab start, facing +z, god mode on.
        [TestHook("GrabAndClimbIt.arena")]
        static string Arena() { return TestArena.MovePlayer(); }

        /// All Startup_* / World_* checks of InGameTests (the ones Kydl.GameProbe runs): "PASS: ..." or "FAIL: ...".
        [TestHook("GrabAndClimbIt.selftest")]
        static string SelfTest() { return TestLabSupport.RunInGameTests(typeof(InGameTests)); }

        /// Is the feature running (FeatureRegistry state after its Enable switches)?
        [TestHook("GrabAndClimbIt.featureRunning")]
        static bool FeatureRunning(string id) { return ModInstaller.Current != null && ModInstaller.Current.Features.IsRunning(id); }

        // the player's movement input, written the way the game's own input code writes it (Player.SetControls -> m_moveDir)
        static readonly AccessTools.FieldRef<Character, Vector3> MoveDir = AccessTools.FieldRefAccess<Character, Vector3>("m_moveDir");

        /// What a jump press would decide right now, with every input (the same builder as the Jump patch): "climb: ..." or "vanilla jump (reason): ...".
        /// walking = true evaluates with the forward movement walkJump sets (a standing player is "not moving forward" by design); the input is restored.
        [TestHook("GrabAndClimbIt.probe")]
        static string Probe(bool walking = true)
        {
            var p = Player.m_localPlayer;
            if (p == null) return "no player";
            Vector3 before = MoveDir(p);
            MoveDir(p) = walking ? Vector3.ProjectOnPlane(p.GetLookDir(), Vector3.up).normalized : Vector3.zero;
            var decision = LedgeClimbFeature.Evaluate(p, out _, out string facts);
            MoveDir(p) = before;
            return (decision.IsSuccess ? "climb" : "vanilla jump (" + decision.Reason + ")") + ": " + facts;
        }

        /// Walk + jump (D-004): forward movement where the player looks, then the game's own Jump (the Jump patch and LedgeRules decide).
        /// Returns true when a climb started.
        [TestHook("GrabAndClimbIt.walkJump")]
        static bool WalkJump() { return PressJump(true); }

        /// Jump while standing still: must stay a vanilla jump. Returns true when a climb started (expected false).
        [TestHook("GrabAndClimbIt.standJump")]
        static bool StandJump() { return PressJump(false); }

        /// Is a climb running right now?
        [TestHook("GrabAndClimbIt.climbing")]
        static bool Climbing() { return ClimbController.Active != null; }

        // the wall a test placed with wallAhead (pieces are not removed by killall: removeWall does it)
        static GameObject s_wall;

        /// Places a stone_wall_4x2 (rip: 4 x 2 x 1 m) with its face `distance` m in front of the player, facing them. Spawn steps are relative to the
        /// test START, not to the player after the arena move, so the wall is placed here. Returns where it went.
        [TestHook("GrabAndClimbIt.wallAhead")]
        static string WallAhead(double distance)
        {
            var p = Player.m_localPlayer;
            GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab("stone_wall_4x2") : null;
            if (p == null || prefab == null) return "no wall: player=" + (p != null) + ", prefab=" + (prefab != null);
            if (s_wall != null) RemoveWall();
            Vector3 ahead = Vector3.ProjectOnPlane(p.GetLookDir(), Vector3.up).normalized;
            Vector3 pos = p.transform.position + (ahead * ((float)distance + 0.5f));      // + half the 1 m thickness, if the pivot is centred
            s_wall = Object.Instantiate(prefab, pos, Quaternion.LookRotation(ahead));
            // stone_wall_4x2 has its pivot in its middle (run climb1: half of it was in the ground): stand it on the ground at the player's feet
            Bounds bounds = SolidBounds(s_wall, pos);
            s_wall.transform.position += Vector3.up * (p.transform.position.y - bounds.min.y);
            Physics.SyncTransforms();
            bounds = SolidBounds(s_wall, s_wall.transform.position);
            string where = "wall at " + s_wall.transform.position.ToString("F2") + ", solid bounds min " + bounds.min.ToString("F2") + " max " + bounds.max.ToString("F2")
                + ", top " + (bounds.max.y - p.transform.position.y).ToString("F2") + " m above the feet, player " + p.transform.position.ToString("F2");
            ModLog.Info("ModTestHooks: " + where);
            return where;
        }

        static Bounds SolidBounds(GameObject go, Vector3 fallback)
        {
            var bounds = new Bounds(fallback, Vector3.zero);
            bool any = false;
            foreach (var c in go.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || !c.enabled) continue;
                if (any) bounds.Encapsulate(c.bounds); else bounds = c.bounds;
                any = true;
            }
            return bounds;
        }

        /// Removes the wall placed by wallAhead. Returns "removed" or "no wall".
        [TestHook("GrabAndClimbIt.removeWall")]
        static string RemoveWall()
        {
            if (s_wall == null) return "no wall";
            var nview = s_wall.GetComponent<ZNetView>();
            if (nview != null && nview.IsValid()) ZNetScene.instance.Destroy(s_wall); else Object.Destroy(s_wall);
            s_wall = null;
            ModLog.Info("ModTestHooks: test wall removed");
            return "removed";
        }

        /// Turns the player's view `degrees` to the right (90 = looking along the wall): the third-person camera then sits beside the climber.
        [TestHook("GrabAndClimbIt.lookSide")]
        static string LookSide(double degrees)
        {
            var p = Player.m_localPlayer;
            if (p == null) return "no player";
            Vector3 dir = Quaternion.AngleAxis((float)degrees, Vector3.up) * p.transform.forward;
            p.SetLookDir(dir);
            return "look " + dir.ToString("F2") + " (body faces " + p.transform.forward.ToString("F2") + ")";
        }

        /// Holds the running climb at clip time `time` s (side screenshots). Returns "frozen at t=..." or "not climbing".
        [TestHook("GrabAndClimbIt.climbFreeze")]
        static string ClimbFreeze(double time)
        {
            var c = ClimbController.Active != null ? ClimbController.Active.GetComponent<ClimbController>() : null;
            return c != null ? c.FreezeAt((float)time) : "not climbing";
        }

        /// Lets a frozen climb play on. Returns true when a climb was running.
        [TestHook("GrabAndClimbIt.climbResume")]
        static bool ClimbResume()
        {
            var c = ClimbController.Active != null ? ClimbController.Active.GetComponent<ClimbController>() : null;
            return c != null && c.ResumeClimb();
        }

        /// The outcome of the last climb: "done ontop=True palmsOk=True rise=... climbed=... palm=..." (ClimbController.LastResult).
        [TestHook("GrabAndClimbIt.lastClimb")]
        static string LastClimb() { return ClimbController.LastResult; }

        static bool PressJump(bool walking)
        {
            var p = Player.m_localPlayer;
            if (p == null) { ModLog.Warn("ModTestHooks: jump hook - no local player"); return false; }
            Vector3 look = Vector3.ProjectOnPlane(p.GetLookDir(), Vector3.up).normalized;
            MoveDir(p) = walking ? look : Vector3.zero;
            p.Jump();
            bool climbing = ReferenceEquals(ClimbController.Active, p);
            ModLog.Info("ModTestHooks: " + (walking ? "walk + jump" : "standing jump") + " pressed - climbing=" + climbing + ", last decision in the 'ledge climb' line above");
            return climbing;
        }

        /// Is the settings tab registered in the KY hub right now? It must stay while Enable Mod is off, or the player cannot switch the mod back on.
        [TestHook("GrabAndClimbIt.settingsTab")]
        static bool SettingsTab() { return global::KydlCore.Features.Hub.Contracts.KyHub.HasTab(Plugin.ModGuid, HubTabs.SettingsId); }
    }
}
