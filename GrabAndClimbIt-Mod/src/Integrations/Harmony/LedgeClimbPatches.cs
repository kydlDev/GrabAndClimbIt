// LedgeClimbPatches.cs - the Harmony patch that turns a walk + jump press at a ledge into a climb.

using GrabAndClimbIt.Core;
using GrabAndClimbIt.Features.LedgeClimb.Infrastructure;
using HarmonyLib;
using KydlCore.Common;

namespace GrabAndClimbIt.Integrations.Harmony;

/// <summary>
///     A walk + jump press in front of a ledge becomes a climb instead of a jump (D-004). Only the local player, only
///     an unforced jump (the game's own forced jumps stay vanilla), only while the feature runs.
/// </summary>
[HarmonyPatch(typeof(Character), nameof(Character.Jump))]
internal static class JumpToClimbPatch
{
    internal static bool Prefix(Character __instance, bool force)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("JumpToClimbPatch.Prefix", RuleLog.StatusSeconds,
                $"JumpToClimbPatch.Prefix(__instance={__instance}, force={force})");
        }

        LedgeClimbFeature feature = LedgeClimbFeature.Instance;
        if (force || feature == null || !feature.Running || !ReferenceEquals(__instance, Player.m_localPlayer))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("JumpToClimbPatch.Prefix:19", RuleLog.StatusSeconds,
                    $"JumpToClimbPatch.Prefix: returns true (line 19) - inputs (__instance={__instance}, " +
                    $"force={force})");
            }

            return true;
        }

        {
            bool returnedAt20 = !feature.TryStartClimb((Player)__instance);
            if (RuleLog.IsOn())
            {
                ModLog.Every("JumpToClimbPatch.Prefix:20", RuleLog.StatusSeconds,
                    $"JumpToClimbPatch.Prefix: returns {returnedAt20} (line 20)");
            }

            return returnedAt20;
        }
    }
}

/// <summary>
///     While climbing, the game's own movement (walking forces, gravity handling, turning) is skipped: the climb moves
///     the body. Runs for every character every physics step, so it is one reference compare (rule 38).
/// </summary>
[HarmonyPatch(typeof(Character), "UpdateMotion")]
internal static class SkipMotionWhileClimbingPatch
{
    internal static bool Prefix(Character __instance)
    {
        bool runGameMotion = !ReferenceEquals(__instance, ClimbController.Active);
        if (!runGameMotion && ModLog.IsDue("SkipMotionWhileClimbingPatch.Prefix", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkipMotionWhileClimbingPatch.Prefix", RuleLog.StatusSeconds,
                $"SkipMotionWhileClimbingPatch.Prefix: returns {runGameMotion} - the game's motion " +
                $"of {__instance.name} is skipped while it climbs");
        }

        return runGameMotion;
    }
}

/// <summary>While climbing, the player's input (move, jump, attack, use) is ignored.</summary>
[HarmonyPatch(typeof(Player), "TakeInput")]
internal static class NoInputWhileClimbingPatch
{
    internal static void Postfix(Player __instance, ref bool __result)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("NoInputWhileClimbingPatch.Postfix", RuleLog.StatusSeconds,
                $"NoInputWhileClimbingPatch.Postfix(__instance={__instance}, __result={__result})");
        }

        if (__result && ReferenceEquals(__instance, ClimbController.Active))
        {
            __result = false;
        }
    }
}
