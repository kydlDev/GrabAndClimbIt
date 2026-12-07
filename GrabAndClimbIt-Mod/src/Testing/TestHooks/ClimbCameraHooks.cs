// ClimbCameraHooks.cs - TestLab hooks for a second camera that follows the climber for screenshots.
// kydl:test-only - a second camera that follows the climber for GameProbe screenshots

using GrabAndClimbIt.Core;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Testing.TestHooks;

/// <summary>
///     Pictures of the climb from the sides and from behind (user 2026-12-07: crossing legs, glitching hands). A second
///     camera drawn over the game camera (pattern from GunPowdered's freeCam) that FOLLOWS the player: the climb moves
///     the player up to 4 m, a fixed camera loses him. The orbit is fixed to the way the player faced when the camera
///     was made (azimuth 0 = behind, 90 = his right, 180 = front, 270 = his left), so the view does not swing when the
///     body turns to the wall.
/// </summary>
internal static class ClimbCameraHooks
{
    private const string CamName = "GrabAndClimbIt_TestCam";

    /// <summary>Expected outcome: "camera at P (azimuth A, elevation E, D m)"; "no player or main camera".</summary>
    [TestHook("GrabAndClimbIt.freeCam")]
    private static string FreeCam(double azimuth, double elevation = 10, double metres = 3.2)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ClimbCameraHooks.FreeCam(azimuth={azimuth}, elevation={elevation}, metres={metres})");
        }

        Player p = Player.m_localPlayer;
        Camera main = Camera.main;
        if (p == null || main == null)
        {
            return "no player or main camera";
        }

        GameObject go = GameObject.Find(CamName) ?? new GameObject(CamName);
        Camera cam = go.GetComponent<Camera>() ?? go.AddComponent<Camera>();
        cam.CopyFrom(main);
        cam.depth = main.depth + 1f;
        ClimbCamFollow follow = go.GetComponent<ClimbCamFollow>() ?? go.AddComponent<ClimbCamFollow>();
        follow.Set(p, (float)azimuth, (float)elevation, (float)metres);
        follow.Place();
        string r = "camera at " + go.transform.position.ToString("F1") + " (azimuth " + azimuth + ", elevation " +
                   elevation + ", " + metres + " m)";
        ModLog.Info("ClimbCameraHooks: " + r);
        return r;
    }

    /// <summary>Removes the test camera. Expected outcome: "camera removed" / "no camera".</summary>
    [TestHook("GrabAndClimbIt.freeCamOff")]
    private static string FreeCamOff()
    {
        var go = GameObject.Find(CamName);
        if (go == null)
        {
            return "no camera";
        }

        Object.Destroy(go);
#pragma warning disable S4055 // D-030: log and TestLab hook text, not player text
        ModLog.Info("ClimbCameraHooks: camera removed");
        return "camera removed";
#pragma warning restore S4055
    }
}

/// <summary>
///     Keeps the test camera on its orbit around the player's chest every frame (after the climb moved him).
/// </summary>
internal sealed class ClimbCamFollow : MonoBehaviour
{
    private float _azimuth;
    private Vector3 _behind;
    private float _elevation;
    private float _metres;
    private Player _player;
    private Vector3 _right;

    private void LateUpdate()
    {
        Place();
    }

    internal void Set(Player player, float azimuth, float elevation, float metres)
    {
        _player = player;
        _behind = -Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
        _right = Vector3.Cross(Vector3.up, -_behind);
        _azimuth = azimuth;
        _elevation = elevation;
        _metres = metres;
    }

    internal void Place()
    {
        if (_player == null)
        {
            return;
        }

        Vector3 centre = _player.transform.position + Vector3.up * 1.3f;
        Vector3 dir = Quaternion.AngleAxis(-_azimuth, Vector3.up) *
                      (Quaternion.AngleAxis(_elevation, _right) * _behind);
        transform.position = centre + dir * _metres;
        transform.LookAt(centre);
    }
}
