using System.IO;
using GrabAndClimbIt.Features.LedgeClimb.Domain;

namespace GrabAndClimbIt.Tests.Unit;

/// <summary><see cref="ClimbPath"/>: parsing GrabClimbPath.json and scaling the clip's travel to a real ledge (D-013).</summary>
public class ClimbPathTests
{
    // 3 samples: rises 2 m and moves 1 m forward over 2 s, with a dip below the start in between (like the real clip's hang).
    private const string Simple = "{\"clip\":\"GrabClimb\",\"fps\":1,\"samples\":[[0,0,0,0],[1,0,-0.2,0.5],[2,0,2,1]]}";

    [Test]
    public void Parse_ValidJson_ReadsLengthAndTravel()
    {
        ClimbPath path = ClimbPath.Parse(Simple, out string error);

        Assert.That(error, Is.Null);
        Assert.That(path.SampleCount, Is.EqualTo(3));
        Assert.That(path.Length, Is.EqualTo(2f));
        Assert.That(path.ClipRise, Is.EqualTo(2f));
        Assert.That(path.ClipForward, Is.EqualTo(1f));
    }

    [Test]
    public void OffsetAt_End_LandsExactlyOnTheLedge()
    {
        ClimbPath path = ClimbPath.Parse(Simple, out _);

        ClimbOffset o = path.OffsetAt(2f, rise: 1.5f, distance: 0.6f);

        Assert.That(o.Up, Is.EqualTo(1.5f).Within(1e-5f));
        Assert.That(o.Forward, Is.EqualTo(0.6f).Within(1e-5f));
    }

    [Test]
    public void OffsetAt_Between_InterpolatesAndScales()
    {
        ClimbPath path = ClimbPath.Parse(Simple, out _);

        ClimbOffset o = path.OffsetAt(0.5f, rise: 4f, distance: 2f);

        Assert.That(o.Up, Is.EqualTo(-0.2f).Within(1e-5f), "half of the -0.2 m dip, scaled x2");
        Assert.That(o.Forward, Is.EqualTo(0.5f).Within(1e-5f), "half of 0.5 m, scaled x2");
    }

    [TestCase(-1f, 0f)]
    [TestCase(9f, 2f)]
    public void OffsetAt_OutsideTheClip_Clamps(float time, float expectedUp)
    {
        ClimbPath path = ClimbPath.Parse(Simple, out _);

        Assert.That(path.OffsetAt(time, 2f, 1f).Up, Is.EqualTo(expectedUp).Within(1e-5f));
    }

    [TestCase(null, "no \"samples\" array")]
    [TestCase("{\"samples\":[[0,0,0,0]]}", "1 sample(s), expected at least 2")]
    [TestCase("{\"samples\":[[0,0,0,0],[0,0,1,1]]}", "sample 1 time 0s is not after 0s")]
    [TestCase("{\"samples\":[[0,0,0,0],[1,0,1]]}", "sample 1 has 3 values, expected 4 (t, x, y, z)")]
    [TestCase("{\"samples\":[[0,0,0,0],[1,0,x,1]]}", "sample 1 cell 2 is not a number: 'x'")]
    [TestCase("{\"samples\":[[0,0,0,0],[1,0,0.001,1]]}", "travel too small: rise 0.001m, forward 1m")]
    public void Parse_BadJson_ReturnsNullWithReason(string json, string expected)
    {
        ClimbPath path = ClimbPath.Parse(json, out string error);

        Assert.That(path, Is.Null);
        Assert.That(error, Is.EqualTo(expected));
    }

    [Test]
    public void Parse_ShippedPath_EndsUpAndForward()
    {
        string file = Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..", "..",
            "GrabAndClimbIt-Unity", "Assets", "GrabAndClimbIt", "Animations", "GrabClimbPath.json");
        Assume.That(File.Exists(file), $"shipped path not found at {file}");

        ClimbPath path = ClimbPath.Parse(File.ReadAllText(file), out string error);

        Assert.That(error, Is.Null);
        Assert.That(path.Length, Is.EqualTo(52f / 30f).Within(0.01f), "52 frames at 30 fps");
        Assert.That(path.ClipRise, Is.InRange(1.4f, 1.9f), "clip authored for a 2.0 m ledge, starting mid-jump");
        Assert.That(path.ClipForward, Is.InRange(0.3f, 0.8f));
    }
}
