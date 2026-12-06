using KydlCore.Core;
using GrabAndClimbIt.Features.Example.Domain;
using GrabAndClimbIt.Features.Example.Infrastructure;
using GrabAndClimbIt.Presentation.Hub.Commands;
using GrabAndClimbIt.Ui;
using GrabAndClimbIt.Core;
using KydlCore.Common;

namespace GrabAndClimbIt.Presentation.Hub.ViewModels
{
    /// <summary>
    /// WHAT the example tab shows (MIGRATION_PLAN A6): built from the feature's state every time the tab opens. The data contract
    /// (<see cref="ExamplePage"/>) lives in the Unity project's Runtime folder so the Unity preview can fill it too; HOW it is drawn is
    /// ExampleTabView there. A UI change goes through the command dispatcher, never straight into the feature.
    /// </summary>
    internal static class ExamplePageModel
    {
        internal static ExamplePage Build(ExampleFeature feature, CommandDispatcher commands)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"ExamplePageModel.Build(feature={RuleLog.Shown(feature)}, commands={RuleLog.Shown(commands)})");
            return new ExamplePage(feature.Value, ExampleRules.Min, ExampleRules.Max, v => ExampleCommands.SetValue(commands, v));
        }
    }
}
