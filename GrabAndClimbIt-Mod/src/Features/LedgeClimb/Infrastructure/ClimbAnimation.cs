using System;
using GrabAndClimbIt.Core;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace GrabAndClimbIt.Features.LedgeClimb.Infrastructure;

/// <summary>
/// The temporary Playables overlay of D-013: one graph with the climb clip, output to the player's own Animator. The output weight fades
/// the clip over Valheim's AnimatorController and back; Valheim's controller asset is never touched. Disposing destroys the graph,
/// which hands the Animator back to its controller.
/// </summary>
internal sealed class ClimbAnimation : IDisposable
{
    private PlayableGraph _graph;
    private AnimationClipPlayable _clip;
    private AnimationPlayableOutput _output;

    private ClimbAnimation()
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"ClimbAnimation: created - graphValid={_graph.IsValid()}");
    }

    /// <summary>Clip time (s), advanced by the graph with game time; the climb path follows it.</summary>
    internal float Time => _graph.IsValid() ? (float)_clip.GetTime() : 0f;

    internal bool IsValid => _graph.IsValid();

    /// <summary>Expected outcome: a playing graph whose output drives <paramref name="animator"/> at weight 0 (fade in with <see cref="SetWeight"/>).</summary>
    internal static ClimbAnimation Play(Animator animator, AnimationClip clip)
    {
        if (RuleLog.IsOn()) ModLog.Every("ClimbAnimation.Play", 2d, $"ClimbAnimation.Play(animator={animator}, clip={clip})");
        var anim = new ClimbAnimation { _graph = PlayableGraph.Create("GrabAndClimbIt.GrabClimb") };
        anim._graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        anim._clip = AnimationClipPlayable.Create(anim._graph, clip);
        anim._clip.SetApplyFootIK(false);
        anim._clip.SetDuration(clip.length);
        anim._output = AnimationPlayableOutput.Create(anim._graph, "climb", animator);
        anim._output.SetSourcePlayable(anim._clip);
        anim._output.SetWeight(0f);
        anim._graph.Play();
        { var returnedAt44 = anim; if (RuleLog.IsOn()) ModLog.Every("ClimbAnimation.Play:44", 2d, $"ClimbAnimation.Play: returns {returnedAt44} (line 44)"); return returnedAt44; }
    }

    /// <summary>0 = the game's own animation, 1 = the climb clip.</summary>
    internal void SetWeight(float weight)
    {
        if (RuleLog.IsOn()) ModLog.Every("ClimbAnimation.SetWeight", 2d, $"ClimbAnimation.SetWeight(weight={weight})");
        if (_graph.IsValid()) _output.SetWeight(Mathf.Clamp01(weight));
    }

    public void Dispose()
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"ClimbAnimation.Dispose: graph={(_graph.IsValid() ? "valid, destroying" : "<none>")}, clip time={Time:0.00}s");
        if (_graph.IsValid()) _graph.Destroy();
    }
}
