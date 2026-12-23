// HubTabs.cs - what this mod declares to the KydlCore KY hub (F6).

using BepInEx.Configuration;
using GrabAndClimbIt.Bootstrap;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;

namespace GrabAndClimbIt.Presentation.Hub.Registration;

/// <summary>
///     What this mod puts into the KY hub of KydlCore (F6) - the mod DECLARES its page here, KydlCore draws it
///     (MIGRATION_PLAN B11). There is NO menu key, window or input lock in this mod: KydlCore owns them. Row 1 of the
///     hub shows this mod (SetModTitle), row 2 its tabs. The settings tab is always there, also while [General] Enable
///     Mod is off, so the player can switch the mod back on from F6. A feature's own tab (none yet: the ledge climb has
///     no page) would be added by its Start and removed by its Stop (FeatureRegistry), so a switched-off feature leaves
///     no stale tab behind. What a tab DRAWS is a view in the Unity project
///     (GrabAndClimbIt-Unity/Assets/GrabAndClimbIt_UI/Runtime); what it SHOWS (values, callbacks) comes from
///     src/Presentation/Hub/ViewModels.
/// </summary>
internal static class HubTabs
{
    internal const string SettingsId = "settings";
    private const int SettingsOrder = 100;

    /// Once from ModInstaller.Install: the mod's title and its settings tab. Expected outcome: the settings tab is
    /// registered.
    internal static bool RegisterModPage(ConfigFile config)
    {
        KyHub.SetModTitle(Plugin.ModGuid, Plugin.ModName);
        KyConfigText.RegisterTabs("Settings"); // the tab title is translatable through English.json (1.3.0)
        KyTab settings = KyHub.AddTab(Plugin.ModGuid, SettingsId, Loc.T("grabandclimbit_tab_settings"),
            () => KyHub.ConfigEntries(config), SettingsOrder);
        ModLog.Verbose("HubTabs: title + settings tab " + (settings != null ? "registered" : "FAILED"));
        return settings != null;
    }

    /// Mod unload: every tab of this mod is removed. Expected outcome: the settings tab is gone.
    internal static bool UnregisterModPage()
    {
        bool removed = RemoveTab(SettingsId);
        ModLog.Verbose($"HubTabs.UnregisterModPage: returns {removed} - tab={SettingsId}");
        return removed;
    }

    private static bool RemoveTab(string id)
    {
        bool removed = KyHub.RemoveTab(Plugin.ModGuid, id);
        bool gone = !KyHub.HasTab(Plugin.ModGuid, id);
        ModLog.Verbose("HubTabs: tab '" + id + "' " + (removed ? "removed" : "was not registered") +
                       (gone ? "" : " - STILL THERE"));
        return gone;
    }
}
