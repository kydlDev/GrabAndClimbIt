// ClimbPathTests.cs - unit tests of ClimbPath: parsing the path file and fitting it to a ledge.

using System.IO;
using GrabAndClimbIt.Features.LedgeClimb.Domain;

namespace GrabAndClimbIt.Tests.Unit;

/// <summary>
///     <see cref="ClimbPath" />: parsing GrabClimbPath.json and fitting the clip's root travel to a real ledge (D-013,
///     D-015).
/// </summary>
public class ClimbPathTests
{
    // 5 samples over 2 s: the clip root rises 2 m and moves 1 m toward the wall. Clip facts: feet 0.3 m above the root
    // at both ends, ledge 2.2 m and wall 0.4 m from the start root, palms on the ledge from 0.5 s to 1.5 s.
    private const string Facts =
        "\"footLiftStart\":0.3,\"footLiftEnd\":0.3,\"ledgeHeight\":2.2,\"wallDistance\":0.4,\"gripStart\":0.5,\"gripE" +
        "nd\":1.5,";

    private const string Simple = "{\"clip\":\"GrabClimb\",\"fps\":2," + Facts +
                                  "\"samples\":[[0,0,0,0],[0.5,0,0.1,0.05],[1,0,0.6,0.1],[1.5,0,1.2,0.3],[2,0,2,1]]}";

    [Test]
    public void Parse_ValidJson_ReadsSamplesAndFacts()
    {
        var path = ClimbPath.Parse(Simple, out string error);

        Assert.Multiple(() =>
        {
            Assert.That(error, Is.Null);
            Assert.That(path.SampleCount, Is.EqualTo(5));
            Assert.That(path.Length, Is.EqualTo(2f));
            Assert.That(path.ClipRise, Is.EqualTo(2f));
            Assert.That(path.ClipForward, Is.EqualTo(1f));
            Assert.That(path.Facts.FootLiftStart, Is.EqualTo(0.3f));
            Assert.That(path.Facts.LedgeHeight, Is.EqualTo(2.2f));
            Assert.That(path.Facts.WallDistance, Is.EqualTo(0.4f));
            Assert.That(path.Facts.GripStart, Is.EqualTo(0.5f));
            Assert.That(path.Facts.GripEnd, Is.EqualTo(1.5f));
        });
    }

    [Test]
    public void OffsetAt_StartWithTheClipFadedOut_StaysWhereThePlayerStands()
    {
        ClimbOffset o = Fitted().OffsetAt(0f, 1.5f, 0.6f, 0.9f, 0f);

        Assert.Multiple(() =>
        {
            Assert.That(o.Up, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(o.Forward, Is.EqualTo(0f).Within(1e-5f));
        });
    }

    [Test]
    public void OffsetAt_StartWithTheClipFull_LowersTheRootByTheFootLift()
    {
        ClimbOffset o = Fitted().OffsetAt(0f, 1.5f, 0.6f, 0.9f, 1f);

        Assert.That(o.Up, Is.EqualTo(-0.3f).Within(1e-5f),
            "the pose lifts the feet 0.3 m: the root goes down so they stay on the ground");
    }

    [TestCase(1.5f, Description = "lower ledge than the clip's")]
    [TestCase(2.2f, Description = "the clip's own ledge")]
    [TestCase(2.6f, Description = "higher ledge than the clip's")]
    public void OffsetAt_DuringTheGrip_KeepsTheClipsDistanceToTheLedge(float rise)
    {
        ClimbOffset o = Fitted().OffsetAt(1f, rise, 0.7f, 1f, 1f);

        Assert.Multiple(() =>
        {
            Assert.That(o.Up, Is.EqualTo(0.6f + (rise - 2.2f)).Within(1e-5f),
                "clip root up at 1 s + (ledge - clip ledge)");
            Assert.That(o.Forward, Is.EqualTo(0.1f + (0.7f - 0.4f)).Within(1e-5f),
                "clip root forward at 1 s + (wall - clip wall)");
        });
    }

    [Test]
    public void OffsetAt_HalfWayThroughTheReach_HasHalfTheShiftToTheGrip()
    {
        // ledge 2.6 m (clip: 2.2), wall 0.7 m (clip: 0.4): the grip shift is (0.4, 0.3) m; at 0.25 s, half of the reach
        // (grip from 0.5 s), the shift has gone half way from (-0.3 foot lift, 0) to it: (0.05, 0.15) m
        ClimbOffset o = Fitted().OffsetAt(0.25f, 2.6f, 0.7f, 1f, 1f);

        Assert.Multiple(() =>
        {
            Assert.That(o.Up, Is.EqualTo(0.05f + 0.05f).Within(1e-5f), "clip root up at 0.25 s + half the up shift");
            Assert.That(o.Forward, Is.EqualTo(0.025f + 0.15f).Within(1e-5f),
                "clip root forward at 0.25 s + half the forward shift");
        });
    }

    [Test]
    public void OffsetAt_LowLedge_NeverSinksTheFeetIntoTheGround()
    {
        // ledge 1.0 m vs the clip's 2.2 m: keeping the clip's hang would put the root at 0.6 + (1.0 - 2.2) = -0.6 m
        ClimbOffset o = Fitted().OffsetAt(1f, 1.0f, 0.4f, 0.75f, 1f);

        Assert.That(o.Up, Is.EqualTo(-0.3f).Within(1e-5f),
            "floor: root at -weight * foot lift, so the lifted feet stay on the ground");
    }

    [TestCase(1.0f, 0.75f)]
    [TestCase(1.5f, 0.9f)]
    [TestCase(2.2f, 0.75f)]
    public void OffsetAt_EndWithTheClipFadedOut_StandsOnTheTop(float rise, float stand)
    {
        ClimbOffset o = Fitted().OffsetAt(2f, rise, 0.5f, stand, 0f);

        Assert.Multiple(() =>
        {
            Assert.That(o.Up, Is.EqualTo(rise).Within(1e-5f));
            Assert.That(o.Forward, Is.EqualTo(stand).Within(1e-5f));
        });
    }

    [Test]
    public void OffsetAt_EndWithTheClipFull_LowersTheRootByTheFootLift()
    {
        ClimbOffset o = Fitted().OffsetAt(2f, 1.5f, 0.5f, 0.9f, 1f);

        Assert.That(o.Up, Is.EqualTo(1.5f - 0.3f).Within(1e-5f),
            "the pose lifts the feet 0.3 m above the root: the root sits that much below the top");
    }

    [TestCase(-1f, 0f)]
    [TestCase(9f, 1.5f)]
    public void OffsetAt_OutsideTheClip_Clamps(float time, float expectedUp)
    {
        Assert.That(Fitted().OffsetAt(time, 1.5f, 0.5f, 0.9f, 0f).Up, Is.EqualTo(expectedUp).Within(1e-5f));
    }

    [TestCase(null, "no \"samples\" array")]
    [TestCase("{\"samples\":[[0,0,0,0]]}", "1 sample(s), expected at least 2")]
    [TestCase("{\"samples\":[[0,0,0,0],[0,0,1,1]]}", "sample 1 time 0s is not after 0s")]
    [TestCase("{\"samples\":[[0,0,0,0],[1,0,1]]}", "sample 1 has 3 values, expected 4 (t, x, y, z)")]
    [TestCase("{\"samples\":[[0,0,0,0],[1,0,x,1]]}", "sample 1 cell 2 is not a number: 'x'")]
    [TestCase("{" + Facts + "\"samples\":[[0,0,0,0],[1,0,0.001,1]]}", "travel too small: rise 0.001m, forward 1m")]
    [TestCase("{\"footLiftStart\":0.3,\"samples\":[[0,0,0,0],[1,0,1,1]]}",
        "clip facts missing: footLiftEnd, ledgeHeight, wallDistance, gripStart, gripEnd")]
    public void Parse_BadJson_ReturnsNullWithReason(string json, string expected)
    {
        var path = ClimbPath.Parse(json, out string error);

        Assert.Multiple(() =>
        {
            Assert.That(path, Is.Null);
            Assert.That(error, Is.EqualTo(expected));
        });
    }

    [TestCase(0.9f, 0.3f, Description = "first half: the start lift")]
    [TestCase(1.0f, 0.5f, Description = "from half the clip on: the end lift")]
    [TestCase(1.1f, 0.5f, Description = "second half: the end lift")]
    public void OffsetAt_FadedOutInsideTheGrip_RaisesTheRootByTheLiftOfThatHalf(float time, float expectedLift)
    {
        // different lifts at the two ends, so the fade compensation shows which one is used (the climb fades in at the
        // start, out at the end)
        string json = Simple.Replace("\"footLiftEnd\":0.3", "\"footLiftEnd\":0.5");
        var path = ClimbPath.Parse(json, out _);

        float faded = path.OffsetAt(time, 2.2f, 0.4f, 0.75f, 0f).Up;
        float full = path.OffsetAt(time, 2.2f, 0.4f, 0.75f, 1f).Up;

        Assert.That(faded - full, Is.EqualTo(expectedLift).Within(1e-5f));
    }

    [Test]
    public void ReachSeconds_LedgeAtTheClipsHeightAndDistance_KeepsTheClipsReach()
    {
        // the root travels only the start lift (0.3 m) up: 0.5 s + 0.3 * 0.25
        float seconds = Fitted().ReachSeconds(2.2f, 0.4f, 0.25f, 0.6f);

        Assert.That(seconds, Is.EqualTo(0.575f).Within(1e-4f));
    }

    [Test]
    public void ReachSeconds_HigherLedge_ReachesLonger()
    {
        ClimbPath path = Fitted();

        Assert.That(path.ReachSeconds(2.6f, 0.4f, 0.25f, 2f), Is.GreaterThan(path.ReachSeconds(2.2f, 0.4f, 0.25f, 2f)));
    }

    [Test]
    public void ReachSeconds_FarWall_CountsTheWayToTheWall()
    {
        // up 0.3 m, toward the wall 0.4 m: 0.5 m of travel
        float seconds = Fitted().ReachSeconds(2.2f, 0.8f, 0.2f, 2f);

        Assert.That(seconds, Is.EqualTo(0.6f).Within(1e-4f));
    }

    [TestCase(0.55f, 0.55f, Description = "capped at the maximum")]
    [TestCase(0.1f, 0.5f, Description = "a maximum below the clip's own reach keeps the clip's reach")]
    public void ReachSeconds_LongWay_IsCapped(float max, float expected)
    {
        float seconds = Fitted().ReachSeconds(5f, 0.4f, 1f, max);

        Assert.That(seconds, Is.EqualTo(expected).Within(1e-4f));
    }

    [Test]
    public void EndTime_ClipShorterThanRoundedPath_EndsWithTheClip()
    {
        // TestLab climb3: the path's last time is written rounded (1.967) and the playable stops at the clip's 1.9667
        // s, so the climb never ended
        ClimbPath path = Fitted();

        float end = path.EndTime(path.Length - 0.0003f);

        Assert.That(end, Is.EqualTo(path.Length - 0.0003f).Within(1e-6f));
    }

    [TestCase(0f)]
    [TestCase(-1f)]
    [TestCase(99f)]
    public void EndTime_ClipNotShorter_EndsWithThePath(float clipLength)
    {
        ClimbPath path = Fitted();

        float end = path.EndTime(clipLength);

        Assert.That(end, Is.EqualTo(path.Length).Within(1e-6f));
    }

    [Test]
    public void Parse_ShippedPath_HasTheClipsShapeAndFacts()
    {
        string file = Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..", "..",
            "GrabAndClimbIt-Unity", "Assets", "GrabAndClimbIt", "Animations", "GrabClimbPath.json");
        Assume.That(File.Exists(file), $"shipped path not found at {file}");

        var path = ClimbPath.Parse(File.ReadAllText(file), out string error);

        Assert.Multiple(() =>
        {
            Assert.That(error, Is.Null);
            Assert.That(path.Length, Is.EqualTo(59f / 30f).Within(0.01f),
                "59 frames at 30 fps (stand-up stretched after TestLab climb2)");
            Assert.That(path.ClipRise, Is.InRange(1.4f, 1.9f));
            Assert.That(path.ClipForward, Is.InRange(0.3f, 0.8f));
            Assert.That(path.Facts.LedgeHeight, Is.EqualTo(2.0f).Within(0.05f),
                "clip authored for a 2.0 m ledge (Blender LEDGE_TOP_M)");
            Assert.That(path.Facts.WallDistance, Is.EqualTo(0.3f).Within(0.05f), "Blender LEDGE_FACE_Y = -0.30");
            Assert.That(path.Facts.FootLiftStart, Is.InRange(0.2f, 0.5f), "the clip starts mid-jump");
            Assert.That(path.Facts.GripStart, Is.EqualTo(GripWindow.GrabClimb.Start).Within(1e-4f),
                "same grip window as the palm IK");
            Assert.That(path.Facts.GripEnd, Is.EqualTo(GripWindow.GrabClimb.End).Within(1e-4f));
        });
    }

    private static ClimbPath Fitted()
    {
        return ClimbPath.Parse(Simple, out _);
    }
}
