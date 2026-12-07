// ModSettings.cs - the player config entries and the dev-only Tunable values of the mod.

using System.Collections;
using System.Reflection;
using BepInEx.Configuration;
using GrabAndClimbIt.Core;
using KydlCore.Common;

namespace GrabAndClimbIt.Configuration;

/// <summary>
///     All settings in one place (user rule, every mod):
///     * PLAYER CONFIG (BepInEx entries below, bound once from Plugin.Awake): only what a player should change. Clear
///     descriptions, ranges, drop-downs (enums). Descriptions never mention older versions, old names or old values.
///     * DEV-ONLY values (Tunable fields below): fixed values chosen by the user, NOT in the player's file. The user's
///     KydlTools mod (F7) finds every static Tunable here by itself and lets the user change it in game - nothing to
///     register. When the user settles a value in game, it becomes the new fixed value / default here.
/// </summary>
internal static class ModSettings
{
    // Old(...) takes its arguments as (section, key) pairs.
    private const int SectionKeyPair = 2;

    // --- dev-only fixed values (Tunables): not in the config file, KydlTools changes them for testing
    // ----------------------------------- [LedgeClimb] limits of a climbable ledge (D-006, D-018) and the climb motion;
    // read at every jump press, so a change applies at once
    internal static readonly Tunable<float> MinLedgeHeight = new("LedgeClimb", "MinLedgeHeight", 1.8f, 1.0f, 3.0f,
        "Lowest ledge top that starts a climb, in m above the ground (1.0-3.0; D-018: 1.8). Lower tops are left to " +
        "the vanilla jump.");

    internal static readonly Tunable<float> MaxLedgeHeight = new("LedgeClimb", "MaxLedgeHeight", 3.8f, 2.0f, 5.0f,
        "Highest ledge top that can be grabbed at all, in m above the ground (2.0-5.0; D-018: 3.8, reached with a " +
        "jump again at the wall).");

    internal static readonly Tunable<float> MaxGroundReach = new("LedgeClimb", "MaxGroundReach", 3.0f, 2.0f, 4.0f,
        "From the ground: highest ledge top a walk + jump grabs, in m above the feet (2.0-4.0; D-018: what a normal " +
        "jump reaches, ~3.0).");

    internal static readonly Tunable<float> MaxAirReach = new("LedgeClimb", "MaxAirReach", 2.5f, 1.5f, 3.0f,
        "In the air: highest ledge top the palms reach from where the feet are, in m (1.5-3.0; fingertips with the " +
        "arms up: ~2.5; TestLab reach1: a jump at a 3.8 m wall is 1.4 m up).");

    internal static readonly Tunable<float> MinAirReach = new("LedgeClimb", "MinAirReach", 1.2f, 0.5f, 2.0f,
        "In the air: a ledge top lower than this above the feet is landed on, not grabbed, in m (0.5-2.0).");

    internal static readonly Tunable<float> MaxWallDistance = new("LedgeClimb", "MaxWallDistance", 0.8f, 0.3f, 1.5f,
        "Farthest wall the player can grab from, in m (0.3-1.5).");

    internal static readonly Tunable<float> MinTopNormalY = new("LedgeClimb", "MinTopNormalY", 0.7f, 0.3f, 1.0f,
        "Flattest allowed ledge top: up part of its surface normal (0.3-1.0; 0.7 = about 45 degrees).");

    internal static readonly Tunable<float> MinForwardInput = new("LedgeClimb", "MinForwardInput", 0.5f, 0.0f, 1.0f,
        "Share of the movement input that must point forward for walk + jump to climb (0-1).");

    internal static readonly Tunable<float> StandBeyondEdge = new("LedgeClimb", "StandBeyondEdge", 0.35f, 0.1f, 0.8f,
        "Where the player stands after the climb: m past the ledge edge (0.1-0.8).");

    internal static readonly Tunable<float> ReachSecondsPerMetre = new("LedgeClimb", "ReachSecondsPerMetre", 0.25f,
        0.0f,
        1.0f,
        "Reach before the grip: extra s for every m the body travels to bring the palms to the ledge (0-1; D-018: a " +
        "higher ledge gets a longer reach).");

    internal static readonly Tunable<float> MaxReachSeconds = new("LedgeClimb", "MaxReachSeconds", 0.6f, 0.2f, 1.5f,
        "Longest reach before the grip, in s (0.2-1.5).");

    internal static readonly Tunable<float> BlendSeconds = new("LedgeClimb", "BlendSeconds", 0.15f, 0.0f, 0.5f,
        "Fade between the game's animation and the climb clip at the start and the end, in s (0-0.5).");

    // [General]
    internal static ConfigEntry<bool> EnableMod { get; private set; }

    // no MenuKey: the mod's menu is a set of tabs in the KY hub (F6, KydlCore), see
    // src/Presentation/Hub/Registration/HubTabs.cs One functionality = one [General] switch "Enable <Category>"
    // (PROJECT_RULES 11), only when the mod has several of them, e.g.:
    //   public static ConfigEntry<bool> ColoursEnable; // bound in General as "Enable Colours" with the value of the
    //   old Colours Enable entry; on only when On && ColoursEnable.Value
    // [DebugLog]
    internal static ConfigEntry<bool> DebugLog { get; private set; }

    /// Is the mod switched on ([General] Enable Mod)? Off = inert: no effects; nothing built is removed.
    internal static bool On => EnableMod == null || EnableMod.Value;

    /// The gate of one feature (IFeature.IsEnabled): Enable Mod AND its own [General] Enable {Feature} (null = a mod
    /// with one feature: Enable Mod only). Read at call time, never cached, so a config change applies at once.
    internal static bool FeatureOn(ConfigEntry<bool> ownEnable)
    {
        bool on = On && (ownEnable == null || ownEnable.Value);
        if (ModLog.IsDue("ModSettings.FeatureOn", RuleLog.DetailSeconds))
        {
            ModLog.Every("ModSettings.FeatureOn", RuleLog.DetailSeconds,
                $"ModSettings.FeatureOn: returns {on} - enableMod={On}, " +
                $"own={(ownEnable == null ? "<none>" : ownEnable.Value.ToString())}");
        }

        return on;
    }

    /// The value the player had in an entry that moved (still in the file as an orphan before DropRemoved deletes it):
    /// the first of the given (section, key, section, key, ...) pairs that holds a bool; true when there is none.
    private static bool Old(ConfigFile c, params string[] sectionAndKey)
    {
        IDictionary dict = Orphans(c);
        bool found = false;
        bool value = true;
        for (int i = 0; dict != null && !found && i + 1 < sectionAndKey.Length; i += SectionKeyPair)
        {
            found = OrphanBool(dict, new ConfigDefinition(sectionAndKey[i], sectionAndKey[i + 1]), out bool b);
            value = found ? b : value;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"ModSettings.Old: returns {value} - found={found} in {sectionAndKey.Length / SectionKeyPair} " +
                $"section/key pair(s), orphans {(dict != null ? dict.Count : 0)} (no orphan holding a bool = true)");
        }

        return value;
    }

    /// <summary>
    ///     Expected outcome: the config file's orphaned entries (moved or removed settings still in the file), or null
    ///     when this BepInEx build does not have them.
    /// </summary>
    private static IDictionary Orphans(ConfigFile c)
    {
        // OrphanedEntries is not a public member of every BepInEx 5 build (ConfigTools.DropRemoved reaches it the same
        // way)
#pragma warning disable S3011 // D-030: OrphanedEntries has no public accessor
        PropertyInfo orphans = typeof(ConfigFile).GetProperty("OrphanedEntries",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
#pragma warning restore S3011
        IDictionary dict = orphans != null ? orphans.GetValue(c, null) as IDictionary : null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.Orphans: returns {(dict != null ? dict.Count + " entries" : "<none>")}");
        }

        return dict;
    }

    /// <summary>Expected outcome: true when the orphan <paramref name="def" /> holds a bool, given in value.</summary>
    private static bool OrphanBool(IDictionary dict, ConfigDefinition def, out bool value)
    {
        value = false;
        bool found = dict.Contains(def) && bool.TryParse((dict[def] as string ?? "").Trim(), out value);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.OrphanBool: returns {found} - [{def.Section}] {def.Key} = {value}");
        }

        return found;
    }

    /// Expected outcome: every player entry is bound (returns that check).
    internal static bool Bind(ConfigFile c)
    {
        string[]
            savedLines =
                ConfigTools.Capture(c); // before the first Bind: every Bind saves the file with what BepInEx parsed

        EnableMod = c.Bind("General", "Enable Mod", Old(c, "General", "Enable mod", "General", "EnableAll"),
            ConfigOrder.First(
                "Switches the whole mod on / off while playing. Off: no effects from this mod; things already built " +
                "stay in the world."));
        DebugLog = c.Bind("DebugLog", "Enable", false,
            "Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off " +
            "while playing normally.");

        ConfigTools.ApplyCommaFix(c, savedLines); // after every Bind: "3,5" typed by hand means 3.5, not 35
        ConfigTools.DropRemoved(c);

        EnableMod.SettingChanged += (s, e) => ModLog.Info("Config: Enable Mod = " + EnableMod.Value +
                                                          (EnableMod.Value
                                                              ? ", the mod is on"
                                                              : ", the mod is inert (no effects)"));
        ModLog.Verbose("Config: bound (Enable Mod " + EnableMod.Value + ", debug log " + DebugLog.Value + ")");
        return EnableMod != null && DebugLog != null;
    }
}
