// GripWindowTests.cs - unit tests of GripWindow, the palm IK weight over clip time.

using GrabAndClimbIt.Features.LedgeClimb.Domain;

namespace GrabAndClimbIt.Tests.Unit;

/// <summary><see cref="GripWindow" />: the palm IK weight over clip time (D-014).</summary>
public class GripWindowTests
{
    private static readonly GripWindow Window = new(1f, 2f, 0.5f);

    [TestCase(1f, 1f, Description = "first grip frame")]
    [TestCase(1.5f, 1f)]
    [TestCase(2f, 1f, Description = "last grip frame")]
    [TestCase(0.75f, 0.5f, Description = "half way through the fade in")]
    [TestCase(2.25f, 0.5f, Description = "half way through the fade out")]
    [TestCase(0.5f, 0f, Description = "fade in has not started")]
    [TestCase(2.5f, 0f, Description = "fade out is over")]
    [TestCase(-1f, 0f)]
    [TestCase(9f, 0f)]
    public void Weight_FollowsTheWindowAndFades(float time, float expected)
    {
        Assert.That(Window.Weight(time), Is.EqualTo(expected).Within(1e-5f));
    }

    [Test]
    public void Weight_WithoutFade_SwitchesAtTheEdges()
    {
        var hard = new GripWindow(1f, 2f, 0f);

        Assert.Multiple(() =>
        {
            Assert.That(hard.Weight(0.999f), Is.EqualTo(0f));
            Assert.That(hard.Weight(1f), Is.EqualTo(1f));
            Assert.That(hard.Weight(2.001f), Is.EqualTo(0f));
        });
    }

    [Test]
    public void GrabClimb_MatchesTheBlenderGripFrames()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GripWindow.GrabClimb.Start, Is.EqualTo(5f / 30f).Within(1e-5f),
                "GRIP_FIRST = 5 in author_climb_blocking.py");
            Assert.That(GripWindow.GrabClimb.End, Is.EqualTo(38f / 30f).Within(1e-5f),
                "GRIP_LAST = 38 in author_climb_blocking.py");
        });
    }
}
