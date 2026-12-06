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
        [TestHook("GrabAndClimbIt.probe")]
        static string Probe()
        {
            var p = Player.m_localPlayer;
            if (p == null) return "no player";
            var decision = LedgeClimbFeature.Evaluate(p, out _, out string facts);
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
