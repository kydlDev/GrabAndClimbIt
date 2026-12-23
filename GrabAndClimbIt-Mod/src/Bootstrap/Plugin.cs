// Plugin.cs - the BepInEx entry point of GrabAndClimbIt (log, config, texts, features, Harmony).

using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using GrabAndClimbIt.Bootstrap;
using GrabAndClimbIt.Configuration;
using GrabAndClimbIt.Ui;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Integrations.Harmony;
using UnityEngine;

// the assembly carries the mod version (Sonar S3904); a test keeps ModVersion = manifest.json
[assembly: AssemblyVersion(Plugin.ModVersion)]

namespace GrabAndClimbIt.Bootstrap;

/// <summary>
///     GrabAndClimbIt: client-only ledge grab and climb (walk + jump at a ledge, palms grab, pull up; D-004..D-010).
///     Entry point. Order in Awake matters: log first, then the config (player settings), then text, then everything
///     that uses them.
/// </summary>
[BepInPlugin(ModGuid, ModName, ModVersion)]
// HARD dependency on KydlCore (T-070): BepInEx loads KydlCore first and refuses to load this mod without it (or with an
// older one). The version here = the KydlCore version in manifest.json (a test checks it). Raise both together when the
// mod needs a newer KydlCore.
[BepInDependency("com.kydldev.KydlCore", "1.3.0")]
// Network compatibility (exact version on every player) comes from KydlCore's ServerSync, see ModSync.cs.
public sealed class Plugin : BaseUnityPlugin
{
    // ModGuid never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    // heading (tests check it).
    internal const string ModGuid = "com.kydldev.GrabAndClimbIt";
    internal const string ModName = "GrabAndClimbIt";
    internal const string ModVersion = "1.0.1";
    internal const string BundleName = "grabandclimbit";

    private ModInstaller _installer;

    internal static Plugin Instance { get; private set; }

    /// This mod's AssetBundle (null while the mod has none yet: Unity has not built one).
    internal static AssetBundle Bundle { get; private set; }

    private void Awake()
    {
        Instance = this;
        ModLog.Init(Logger, ModName, () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value);
        RuleLog.Sink = ModLog.Verbose; // the pure code logs through ModLog (PROJECT_RULES 8)
        RuleLog.DebugOn = () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value;
        ModLog.Info(ModName + " " + ModVersion + " loaded (dll built " +
                    File.GetLastWriteTime(typeof(Plugin).Assembly.Location).ToString("yyyy-MM-dd HH:mm:ss") +
                    ")");

        // the UI kit, its log, the input lock and the F6 hub belong to KydlCore: this mod sets no log sink / owner /
        // lock and has no menu key
        ModSettings.Bind(Config);
        // KydlCore ServerSync: the version check and (with KyNetwork.Share(ModSync.Sync, entry)) server-synced settings
        ModSync.Start();
        Loc.Register(UiText.En); // Ui. = GrabAndClimbIt.Ui (the Unity project's views and texts, linked into the mod)

        Bundle = KyBundles.Load(BundleName);
        // Harmony patches live in src/Integrations/Harmony (MIGRATION_PLAN A5); each one asks the FeatureRegistry
        // whether its feature runs
        KyPatches.ApplyAll(new Harmony(ModGuid), "parts of the mod do not work");
        _installer = new ModInstaller(Config);
        bool installed =
            _installer.Install(); // features + the mod's KY hub page (F6), started per their Enable switches
        KyConfigText.Register(Config); // after the last Bind: F6 / F1 texts come from English.json (1.3.0)
        ModLog.Verbose("Plugin: Awake finished, installer " + (installed ? "ok" : "had failures"));
    }

    private void OnDestroy()
    {
        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        ModLog.Verbose($"Plugin: destroyed, installer gone={_installer == null}");
    }
}
