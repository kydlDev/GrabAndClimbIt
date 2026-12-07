// ClimbController.cs - runs one climb on the local player: clip, root path, palm IK and the end of the climb.

using System;
using GrabAndClimbIt.Core;
using GrabAndClimbIt.Features.LedgeClimb.Domain;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Contracts;
using UnityEngine;

namespace GrabAndClimbIt.Features.LedgeClimb.Infrastructure;

/// <summary>
///     Runs one climb on the local player (D-004): the body is kinematic, the clip plays through
///     <see cref="ClimbAnimation" /> (in place: Valheim's CharacterAnimEvent consumes the root motion) and the player
///     is moved along <see cref="ClimbPath" /> scaled to the probed ledge. Hand items are put away at the start and the
///     same ones drawn again at the end (D-008). Only the climber sees the clip (D-009).
/// </summary>
internal sealed class ClimbController : MonoBehaviour
{
    private const float InPlaceCheckAt = 0.6f;

    private const float
        HipsMinAboveRoot = 0.9f; // Unity measured 1.19..1.31 m in place; a travelling body would read 2 m and more

    private const float HipsMaxAboveRoot = 1.6f;
    private const float PalmResidualMax = 0.05f;
    private const float OnTopTolerance = 0.05f;

    // A frozen climb (TestLab shots) holds this far before the end time: Update finishes the climb at t >= end.
    private const float FreezeBeforeEnd = 0.01f;

    private static readonly Action<Humanoid, bool, bool> ShowHandItems =
        AccessTools.MethodDelegate<Action<Humanoid, bool, bool>>(AccessTools.Method(typeof(Humanoid), "ShowHandItems",
            new[] { typeof(bool), typeof(bool) }));

    private ClimbAnimation _anim;
    private Animator _animator;
    private float _blend;
    private Rigidbody _body;
    private float _clipWeight;
    private float _end;
    private bool _hidItems;
    private bool _inPlaceChecked;
    private Vector3 _inward;
    private float _midGripResidual = -1f;
    private PalmIk _palms;
    private bool _palmsChecked;
    private ClimbPath _path;

    private Player _player;
    private float _reachSeconds;
    private float _reachSpeed = 1f;
    private float _rise;
    private float _standDistance;
    private Vector3 _start;
    private float _wallDistance;

    /// <summary>
    ///     The character that is climbing (null when none). The per-frame Harmony patches compare against it: one
    ///     reference compare.
    /// </summary>
    internal static Character Active { get; private set; }

    /// <summary>
    ///     Clip time (s) of the running climb, for diagnostics (TestLab pose watch); the last value after a climb
    ///     ended.
    /// </summary>
    internal static float ActiveTime { get; private set; }

    /// <summary>
    ///     Weight of the climb clip of the running climb (0 = the game's own animation, 1 = the clip), for diagnostics.
    /// </summary>
    internal static float ActiveWeight { get; private set; }

    /// <summary>
    ///     The outcome of the last climb, for TestLab: "done ontop=True palmsOk=True rise=2.00m climbed=2.00m
    ///     palm=1.2cm" or "aborted ..."; "<none>" before the first.
    /// </summary>
    internal static string LastResult { get; private set; } = "<none>";

    private void Update()
    {
        if (!StillActive())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClimbController.Update:idle", RuleLog.StatusSeconds,
                    $"ClimbController.Update: returns idle - enabled={enabled}, last result={LastResult}");
            }

            return;
        }

        if (FinishedNow())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ClimbController.Update: returns after the climb finished - result={LastResult}");
            }

            return;
        }

        Advance(_anim.Time);
    }

    /// <summary>
    ///     After the Animator and Valheim's foot IK: the palms onto the edge while the clip grips it (D-014).
    /// </summary>
    private void LateUpdate()
    {
        if (_palms == null || _anim == null || !ReferenceEquals(Active, _player))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClimbController.LateUpdate:skip", RuleLog.StatusSeconds,
                    $"ClimbController.LateUpdate: no palm IK - palms={(_palms != null ? "ready" : "<none>")}, " +
                    $"climbing={ReferenceEquals(Active, _player)}");
            }

            return;
        }

        float t = _anim.Time;
        float residual = _palms.Apply(GripWindow.GrabClimb.Weight(t) * _clipWeight);
        CheckPalmsOnce(t, residual);
    }

    private void OnDestroy()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ClimbController.OnDestroy: climbing={ReferenceEquals(Active, _player)}");
        }

        if (ReferenceEquals(Active, _player))
        {
            Finish(false, "controller destroyed");
        }
    }

    /// <summary>
    ///     Expected outcome: true while this controller's player is the one climbing; false disables the controller.
    /// </summary>
    private bool StillActive()
    {
        bool active = Active != null && ReferenceEquals(Active, _player);
        if (!active)
        {
            enabled = false;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ClimbController.StillActive", RuleLog.StatusSeconds,
                $"ClimbController.StillActive: returns {active} - active={Active}, enabled={enabled}");
        }

        return active;
    }

    /// <summary>
    ///     Ends the climb when it broke (death, teleport, lost graph) or its clip ended. Expected outcome: true when it
    ///     ended this frame.
    /// </summary>
    private bool FinishedNow()
    {
        string broken = BrokenReason();
        bool aborted = broken != null;
        if (aborted)
        {
            Finish(false, broken);
            ModLog.Verbose($"ClimbController.FinishedNow: returns {aborted} - aborted: {broken}");
            return aborted;
        }

        float t = _anim.Time;
        ActiveTime = t;
        bool ended = t >= _end;
        if (ended)
        {
            Finish(true, $"clip ended at t={t:0.00}s");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ClimbController.FinishedNow", RuleLog.FastFrameSeconds,
                $"ClimbController.FinishedNow: returns {ended} - t={t:0.00}s, end={_end:0.00}s");
        }

        return ended;
    }

    /// <summary>
    ///     Expected outcome: why the climb cannot go on (dead, teleporting, no graph), or null when it can.
    /// </summary>
    private string BrokenReason()
    {
        bool dead = _player.IsDead();
        bool teleporting = _player.IsTeleporting();
        bool graph = _anim != null && _anim.IsValid;
        string reason = dead || teleporting || !graph
            ? $"dead={dead}, teleporting={teleporting}, graph valid={graph}"
            : null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ClimbController.BrokenReason", RuleLog.FastFrameSeconds,
                $"ClimbController.BrokenReason: returns {reason ?? "<null: the climb goes on>"}");
        }

        return reason;
    }

    /// <summary>
    ///     One frame of the climb at clip time <paramref name="t" />: speed, blend weight, position, checks.
    /// </summary>
    private void Advance(float t)
    {
        if (_reachSpeed < 1f && t >= _path.Facts.GripStart)
        {
            _reachSpeed = 1f;
            _anim.SetSpeed(1f);
        }

        float fadeIn = _blend > 0f ? t / _blend : 1f;
        float fadeOut = _blend > 0f ? (_end - t) / _blend : 1f;
        _clipWeight = Mathf.Clamp01(Mathf.Min(fadeIn, fadeOut));
        ClimbOffset offset = _path.OffsetAt(t, _rise, _wallDistance, _standDistance, _clipWeight);
        Place(offset);
        _anim.SetWeight(_clipWeight);
        ActiveWeight = _clipWeight;
        CheckInPlaceOnce(t);
        if (RuleLog.IsOn())
        {
            ModLog.Every("LedgeClimb.Update", RuleLog.FastFrameSeconds,
                $"LedgeClimb: climbing - t={t:0.00}s/{_end:0.00}s, {offset}, pos={_player.transform.position:F2}");
        }
    }

    /// <summary>
    ///     Expected outcome: true when the climb started (body kinematic, clip playing, <see cref="Active" /> set).
    /// </summary>
    internal bool Begin(Player player, ClimbPath path, AnimationClip clip, in LedgeGeometry ledge,
        float standBeyondEdge, float blendSeconds, in ReachTiming timing)
    {
        _player = player;
        _body = player.GetComponent<Rigidbody>();
        _animator = player.GetComponentInChildren<Animator>();
        if (_body == null || _animator == null)
        {
            ModLog.Warn(
                $"LedgeClimb: climb not started - body={(_body != null ? "found" : "<none>")}, " +
                $"animator={(_animator != null ? "found" : "<none>")}");
            return false;
        }

        _path = path;
        _end = path.EndTime(clip.length);
        _blend = blendSeconds;
        _start = player.transform.position;
        _inward = -ledge.WallNormal;
        _rise = ledge.TopPoint.y - _start.y;
        _wallDistance = Vector3.Dot(ledge.WallPoint - _start, _inward);
        _standDistance = _wallDistance + standBeyondEdge;
        _clipWeight = 0f;
        _inPlaceChecked = false;
        _palmsChecked = false;
        _midGripResidual = -1f;
        _palms = PalmIk.Create(_animator, ledge);

        player.transform.rotation = Quaternion.LookRotation(_inward);
        player.SetLookDir(_inward);
        _body.linearVelocity = Vector3.zero;
        _body.isKinematic = true;
        _hidItems = player.HideHandItems();
        _anim = ClimbAnimation.Play(_animator, clip);
        // D-018: the reach before the grip lasts as long as the way to this ledge needs; the clip's reach frames are
        // slowed to fill it
        _reachSeconds = path.ReachSeconds(_rise, _wallDistance, timing.SecondsPerMetre, timing.MaxSeconds);
        _reachSpeed = path.Facts.GripStart > 0f ? Mathf.Clamp01(path.Facts.GripStart / _reachSeconds) : 1f;
        _anim.SetSpeed(_reachSpeed);
        Active = player;
        enabled = true;
        // PROJECT_RULES 28: the mod drives the player during a climb, so the flight recorder keeps its story (dumped on
        // a failure)
        FlightRecorder.Track(player, "GrabAndClimbIt climber", ClimbFacts);
        ModLog.State("ledge climb", "idle", "climbing",
            $"ledge [{ledge}], rise={_rise:0.00}m, wall={_wallDistance:0.00}m, stand={_standDistance:0.00}m, palm " +
            $"IK={(_palms != null ? "on" : "<off>")}, clip={clip.name} {clip.length:0.00}s, " +
            $"reach={_reachSeconds:0.00}s (clip speed {_reachSpeed:0.00} until the grip), start above " +
            $"ground={LedgeProbe.HeightAboveGround(_start):0.00}m, items hidden={_hidItems}");
        {
            bool returnedAt69 = Active == player && _anim.IsValid;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClimbController.Begin:69", RuleLog.StatusSeconds,
                    $"ClimbController.Begin: returns {returnedAt69} (line 69)");
            }

            return returnedAt69;
        }
    }

    /// <summary>
    ///     TestLab only (side screenshots): holds the running climb at clip time <paramref name="time" /> s. Expected
    ///     outcome: the held time, or "not climbing".
    /// </summary>
    internal string FreezeAt(float time)
    {
        bool climbing = ReferenceEquals(Active, _player) && _anim != null;
        if (climbing)
        {
            _anim.Freeze(Mathf.Clamp(time, 0f, _end - FreezeBeforeEnd));
        }

        string result = climbing ? $"frozen at t={_anim.Time:0.00}s of {_end:0.00}s" : "not climbing";
        ModLog.Info($"LedgeClimb: test freeze - {result}");
        return result;
    }

    /// <summary>TestLab only: lets a frozen climb play on. Expected outcome: true when a climb was running.</summary>
    internal bool ResumeClimb()
    {
        bool climbing = ReferenceEquals(Active, _player) && _anim != null;
        if (climbing)
        {
            _anim.Resume();
        }

        ModLog.Info($"LedgeClimb: test resume - climbing={climbing}, t={(climbing ? _anim.Time : 0f):0.00}s");
        return climbing;
    }

    /// <summary>
    ///     Ends the climb. Completed: the player stands on the top; aborted: the player stays where it is. Expected
    ///     outcome: Active is null.
    /// </summary>
    internal bool Finish(bool completed, string why)
    {
        if (!ReferenceEquals(Active, _player))
        {
            bool returnedAt75 = Active == null;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClimbController.Finish:75", RuleLog.StatusSeconds,
                    $"ClimbController.Finish: returns {returnedAt75} (line 75)");
            }

            return returnedAt75;
        }

        _anim?.Dispose();
        _anim = null;
        Active = null;
        enabled = false;
        ReleasePlayer(completed);
        LastResult = ResultText(completed);
        ModLog.State("ledge climb", "climbing", completed ? "done" : "aborted",
            $"{why}, at {(_player != null ? _player.transform.position.ToString("F2") : "<no player>")}, items drawn " +
            $"again={_hidItems}, {LastResult}");
        {
            bool returnedAt88 = Active == null;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClimbController.Finish:88", RuleLog.StatusSeconds,
                    $"ClimbController.Finish: returns {returnedAt88} (line 88)");
            }

            return returnedAt88;
        }
    }

    /// <summary>
    ///     Gives the player back to the game: on the top when the climb completed, body dynamic again, hand items drawn
    ///     again.
    /// </summary>
    private void ReleasePlayer(bool completed)
    {
        if (_player == null)
        {
            ModLog.Verbose($"ClimbController.ReleasePlayer: no player to release - completed={completed}");
            return;
        }

        if (completed)
        {
            Place(_path.OffsetAt(_path.Length, _rise, _wallDistance, _standDistance, 0f));
        }

        _body.isKinematic = false;
        _body.linearVelocity = Vector3.zero;
        if (_hidItems)
        {
            ShowHandItems(_player, false, true);
        }

        ModLog.Verbose($"ClimbController.ReleasePlayer: released - completed={completed}, items drawn={_hidItems}");
    }

    /// <summary>
    ///     Expected outcome: the climb's outcome for TestLab, e.g. "done ontop=True palmsOk=True rise=2.00m
    ///     climbed=2.00m palm=1.2cm".
    /// </summary>
    private string ResultText(bool completed)
    {
        float climbed = _player != null ? _player.transform.position.y - _start.y : 0f;
        bool onTop = completed && Mathf.Abs(climbed - _rise) <= OnTopTolerance;
        bool palmsOk = _midGripResidual >= 0f && _midGripResidual <= PalmResidualMax;
        string palm = _midGripResidual >= 0f
            ? $"{_midGripResidual * RuleLog.CentimetresPerMetre:0.0}cm"
            : "<not measured>";
        string text = $"{(completed ? "done" : "aborted")} ontop={onTop} palmsOk={palmsOk} rise={_rise:0.00}m " +
                      $"climbed={climbed:0.00}m palm={palm}";
        ModLog.Verbose($"ClimbController.ResultText: returns {text}");
        return text;
    }

    /// <summary>
    ///     In the middle of the grip the palms should be on the edge: a residual above 5 cm means the edge was out of
    ///     the arms' reach.
    /// </summary>
    private void CheckPalmsOnce(float t, float residual)
    {
        GripWindow grip = GripWindow.GrabClimb;
        bool due = !_palmsChecked && t >= (grip.Start + grip.End) * 0.5f;
        if (due)
        {
            _palmsChecked = true;
            _midGripResidual = residual;
            ModLog.CheckRange("LedgeClimb: wrist to edge target after palm IK, mid-grip", residual, 0d, PalmResidualMax,
                "m");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ClimbController.CheckPalmsOnce", RuleLog.StatusSeconds,
                $"ClimbController.CheckPalmsOnce: t={t:0.00}s, " +
                $"residual={residual * RuleLog.CentimetresPerMetre:0.0}cm, " +
                $"checked={_palmsChecked}, due now={due}");
        }
    }

    private string ClimbFacts()
    {
        float clipTime = _anim != null ? _anim.Time : 0f;
        string facts = ReferenceEquals(Active, _player)
            ? $"climbing t={clipTime:0.00}s, rise={_rise:0.00}m, wall={_wallDistance:0.00}m, " +
              $"weight={_clipWeight:0.00}, " +
              $"kinematic={_body != null && _body.isKinematic}"
            : "not climbing";
        if (ModLog.IsDue("ClimbController.ClimbFacts", RuleLog.DetailSeconds))
        {
            ModLog.Every("ClimbController.ClimbFacts", RuleLog.DetailSeconds,
                $"ClimbController.ClimbFacts: returns {facts}");
        }

        return facts;
    }

    private void Place(ClimbOffset offset)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ClimbController.Place", RuleLog.StatusSeconds, $"ClimbController.Place(offset={offset})");
        }

        Vector3 position = _start + Vector3.up * offset.Up + _inward * offset.Forward;
        _body.position = position;
        _player.transform.position = position;
    }

    /// <summary>
    ///     The design relies on the clip playing in place (root motion consumed by Valheim). If the body travelled with
    ///     the clip as well, the hips would end up to 1.7 m above the player root: this check makes that visible in the
    ///     first run.
    /// </summary>
    private void CheckInPlaceOnce(float t)
    {
        if (_inPlaceChecked || t < _path.Length * InPlaceCheckAt)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClimbController.CheckInPlaceOnce:126", RuleLog.StatusSeconds,
                    $"ClimbController.CheckInPlaceOnce: returns (line 126) - inputs (t={t})");
            }

            return;
        }

        _inPlaceChecked = true;
        Transform hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
        if (hips == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClimbController.CheckInPlaceOnce:129", RuleLog.StatusSeconds,
                    $"ClimbController.CheckInPlaceOnce: returns (line 129) - inputs (t={t})");
            }

            return;
        }

        float above = _player.transform.InverseTransformPoint(hips.position).y;
        ModLog.CheckRange("LedgeClimb: hips above the player root at 60 % of the climb (in-place clip)", above,
            HipsMinAboveRoot, HipsMaxAboveRoot, "m");
    }
}
