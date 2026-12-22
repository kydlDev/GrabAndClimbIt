// ClimbEdgeTests.cs - exact limits, damaged files and log lines of the climb rules (per-file limit 85 %, 2026-12-22).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using GrabAndClimbIt.Core;
using GrabAndClimbIt.Features.LedgeClimb.Domain;

namespace GrabAndClimbIt.Tests.Unit;

/// <summary>
///     The cases the mutation test showed nobody checked: values exactly at a limit, a path file that is cut off or
///     holds a second samples array, and that the debug line of every text really is written.
/// </summary>
[SetCulture("en-US")]
public class ClimbEdgeTests
{
    private const string Facts =
        "\"footLiftStart\":0.3,\"footLiftEnd\":0.3,\"ledgeHeight\":2.2,\"wallDistance\":0.4,\"gripStart\":0.5," +
        "\"gripEnd\":1.5,";

    private const string Simple = "{" + Facts +
                                  "\"samples\":[[0,0,0,0],[0.5,0,0.1,0.05],[1,0,0.6,0.1],[1.5,0,1.2,0.3],[2,0,2,1]]}";

    private readonly List<string> _lines = new();
    private Func<bool> _oldDebugOn;
    private Action<string> _oldSink;

    [SetUp]
    public void Capture()
    {
        _oldSink = RuleLog.Sink;
        _oldDebugOn = RuleLog.DebugOn;
        _lines.Clear();
        RuleLog.Sink = _lines.Add;
        RuleLog.DebugOn = () => true;
        // the pacing of RuleLog is shared by the whole run: a line another test wrote a moment ago would be left out
        ((IDictionary)typeof(RuleLog).GetField("LastWritten", BindingFlags.NonPublic | BindingFlags.Static)
            .GetValue(null)).Clear();
    }

    [TearDown]
    public void Back()
    {
        RuleLog.Sink = _oldSink;
        RuleLog.DebugOn = _oldDebugOn;
    }

    [Test]
    public void ToString_WritesItsDebugLine_ForEveryStruct()
    {
        string[] texts =
        {
            new ClimberState(true, false, true, 0.75f, 1.25f).ToString(), new ClimbOffset(1.25f, -0.5f).ToString(),
            new ClimbPathFacts(0.3f, 0.3f, 2.2f, 0.4f, 0.5f, 1.5f).ToString(),
            new LedgeReach(3f, 2.3f, 1.2f).ToString(), new LedgeShape(true, 0.4f, 1.8f, 0.95f, false).ToString(),
            new ReachTiming(0.25f, 0.6f).ToString()
        };
        string[] names =
        {
            nameof(ClimberState), nameof(ClimbOffset), nameof(ClimbPathFacts), nameof(LedgeReach), nameof(LedgeShape),
            nameof(ReachTiming)
        };

        using (Assert.EnterMultipleScope())
        {
            for (int i = 0; i < names.Length; i++)
            {
                Assert.That(_lines, Has.Member(names[i] + ".ToString: returns " + texts[i]));
            }
        }
    }

    [Test]
    public void GripWithoutFade_HoldsToTheLastFrame()
    {
        Assert.That(new GripWindow(1f, 2f, 0f).Weight(2f), Is.EqualTo(1f));
    }

    [Test]
    public void OffsetAt_HalfWayThroughTheStandUp_HasHalfTheShiftToTheTop()
    {
        // 1.75 s is half way from the grip's end (1.5 s) to the clip's end (2 s): up from -0.7 to -0.8, forward from
        // 0.1 to -0.1; the clip root is at (1.6, 0.65) m then
        ClimbOffset o = ClimbPath.Parse(Simple, out _).OffsetAt(1.75f, 1.5f, 0.5f, 0.9f, 1f);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(o.Up, Is.EqualTo(1.6f - 0.75f).Within(1e-4f));
            Assert.That(o.Forward, Is.EqualTo(0.65f).Within(1e-4f));
        }
    }

    [Test]
    public void OffsetAt_BeforeTheStart_DoesNotMoveBackwards()
    {
        Assert.That(ClimbPath.Parse(Simple, out _).OffsetAt(-1f, 1.5f, 0.6f, 0.9f, 0f).Forward,
            Is.EqualTo(0f).Within(1e-5f));
    }

    [TestCase("[1,0,0.01,1]", Description = "rises exactly 1 cm")]
    [TestCase("[1,0,1,0.01]", Description = "travels exactly 1 cm forward")]
    public void Parse_TravelOfExactlyOneCentimetre_IsEnough(string last)
    {
        var path = ClimbPath.Parse("{" + Facts + "\"samples\":[[0,0,0,0]," + last + "]}", out string error);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(error, Is.Null);
            Assert.That(path, Is.Not.Null);
        }
    }

    [Test]
    public void Parse_SamplesAtTheVeryStart_AreFound()
    {
        var path = ClimbPath.Parse("\"samples\":[[0,0,0,0],[1,0,1,1]]," + Facts + "\"fps\":2}", out string error);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(error, Is.Null);
            Assert.That(path.SampleCount, Is.EqualTo(2));
        }
    }

    [Test]
    public void Parse_TwoSamplesArrays_ReadsTheFirst()
    {
        var path = ClimbPath.Parse(
            "{" + Facts + "\"samples\":[[0,0,0,0],[1,0,1,1]],\"old\":{\"samples\":[[0,0,0,0]]}}", out string error);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(error, Is.Null);
            Assert.That(path.SampleCount, Is.EqualTo(2));
        }
    }

    [Test]
    public void Parse_FileCutOffInsideASample_KeepsTheWholeSamples()
    {
        var path = ClimbPath.Parse("{" + Facts + "\"samples\":[[0,0,0,0],[1,0,1,1],[2,0", out string error);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(error, Is.Null);
            Assert.That(path.SampleCount, Is.EqualTo(2));
        }
    }

    [Test]
    public void Parse_LogsWhatItRead()
    {
        ClimbPath.Parse("{" + Facts + "\"samples\":[[0,0,0,0],[1,0,1,1]]}", out _);
        ClimbPath.Parse(null, out _);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_lines,
                Has.Member("ClimbPath.Parse: returns 2 samples, length=1s, rise=1m, forward=1m, error=<none>"));
            Assert.That(_lines, Has.Member("ClimbPath.Parse: returns <none>, error=no \"samples\" array"));
        }
    }

    [Test]
    public void Facts_LastNumberWithoutAnEnd_IsRead()
    {
        ClimbPathFacts facts = ClimbPathFacts.Read("\"footLiftStart\":0.25", out string missing);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(facts.FootLiftStart, Is.EqualTo(0.25f));
            Assert.That(missing, Does.Not.Contain("footLiftStart"));
        }
    }
}
