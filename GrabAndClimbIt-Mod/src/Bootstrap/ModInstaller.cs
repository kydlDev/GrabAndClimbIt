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
    internal ModInstaller(ConfigFile config) : base(Plugin.ModGuid, Plugin.ModName, config)
    {
        ModLog.Verbose($"ModInstaller: made for {Title}");
    }

    internal static ModInstaller Current => Find<ModInstaller>();

    /// <inheritdoc />
    protected override int SettingsOrder => 100;

    /// <inheritdoc />
    protected override IEnumerable<IFeature> CreateFeatures()
    {
        IFeature[] features = new IFeature[] { new LedgeClimbFeature() };
        ModLog.Verbose($"ModInstaller.CreateFeatures: returns {features.Length} feature(s)");
        return features;
    }
}
