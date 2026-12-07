// UiText.cs - the mod's player-facing English texts, shared by the game and the Unity preview.

using System.Collections.Generic;

namespace GrabAndClimbIt.Ui;

/// <summary>
///     Player-facing text of the mod, English only (user rule: no other languages). Shared by the game (registered in
///     Plugin.Awake through KydlCore.Common.Loc) and the Unity preview (English). Every key starts with
///     "grabandclimbit_" so it never clashes with another mod.
/// </summary>
internal static class UiText
{
    internal static readonly Dictionary<string, string> En = new()
    {
        { "grabandclimbit_menu_title", "GrabAndClimbIt" },
        { "grabandclimbit_menu_footer", "Esc to close" },
        { "grabandclimbit_tab_settings", "Settings" },
        {
            "grabandclimbit_preview_note", "GrabAndClimbIt has no page of its own yet: its F6 tab is Settings " +
                                           "(Enable Mod and the debug log)."
        }
    };


    /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
    internal static string English(string key)
    {
        string s;
        return En.TryGetValue(key, out s) ? s : key;
    }
}
