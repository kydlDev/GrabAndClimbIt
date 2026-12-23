// ModInstaller.cs - The start and the end of the mod: its page in the F6 menu and its features.

using System.Collections.Generic;
using BepInEx.Configuration;
using GrabAndClimbIt.Features.LedgeClimb.Infrastructure;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;

namespace GrabAndClimbIt.Bootstrap;

/// <summary>
///     The start and the end of the mod: its page in the F6 menu and its features (how that works: KydlCore's
///     KyModInstaller).
/// </summary>
internal sealed class ModInstaller : KyModInstaller
{
    private const int SettingsPlace = 100;

    internal ModInstaller(ConfigFile config) : base(Plugin.ModGuid, Plugin.ModName, config)
    {
        ModLog.Verbose($"ModInstaller: made for {Title}");
    }

    internal static ModInstaller Current => Find<ModInstaller>();

    /// <inheritdoc />
    protected override int SettingsOrder => SettingsPlace;

    /// <inheritdoc />
    protected override IEnumerable<IFeature> CreateFeatures()
    {
        var features = new IFeature[] { new LedgeClimbFeature() };
        ModLog.Verbose($"ModInstaller.CreateFeatures: returns {features.Length} feature(s)");
        return features;
    }
}
