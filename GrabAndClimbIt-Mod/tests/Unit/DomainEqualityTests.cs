// DomainEqualityTests.cs - value equality and texts of the climb's Domain structs, with debug logging on and off.

using System;
using System.Collections.Generic;
using GrabAndClimbIt.Features.LedgeClimb.Domain;

namespace GrabAndClimbIt.Tests.Unit;

/// <summary>
///     The Domain structs compare by value (S3898): two structs with the same numbers are equal, one changed number
///     makes them differ, and equal structs share a hash code. Each test runs with the debug log on, so the log lines
///     of every member run too (they must never throw or change a result).
/// </summary>
[SetCulture("en-US")]
public class DomainEqualityTests
{
    private readonly List<string> _lines = new();
    private Func<bool> _oldDebugOn;
    private Action<string> _oldSink;

    [SetUp]
    public void DebugLogOn()
    {
        _oldSink = RuleLog.Sink;
        _oldDebugOn = RuleLog.DebugOn;
        _lines.Clear();
        RuleLog.Sink = _lines.Add;
        RuleLog.DebugOn = () => true;
    }

    [TearDown]
    public void DebugLogBack()
    {
        RuleLog.Sink = _oldSink;
        RuleLog.DebugOn = _oldDebugOn;
    }

    [Test]
    public void ReachTiming_ComparesByValue()
    {
        ReachTiming a = new(0.25f, 0.6f);
        ReachTiming same = new(0.25f, 0.6f);
        ReachTiming other = new(0.25f, 0.7f);

        Assert.Multiple(() =>
        {
            Assert.That(a == same && !(a != same), Is.True, "same values");
            Assert.That(a != other && !(a == other), Is.True, "one value changed");
            AssertValueEquality(a, same, other);
        });
    }

    [Test]
    public void LedgeReach_ComparesByValue()
    {
        LedgeReach a = new(3.0f, 2.5f, 1.2f);
        LedgeReach same = new(3.0f, 2.5f, 1.2f);
        LedgeReach other = new(3.0f, 2.5f, 1.3f);

        Assert.Multiple(() =>
        {
            Assert.That(a == same && !(a != same), Is.True, "same values");
            Assert.That(a != other && !(a == other), Is.True, "one value changed");
            AssertValueEquality(a, same, other);
        });
    }

    [Test]
    public void ClimbOffset_ComparesByValue()
    {
        ClimbOffset a = new(1.25f, -0.5f);
        ClimbOffset same = new(1.25f, -0.5f);
        ClimbOffset other = new(1.25f, -0.4f);

        Assert.Multiple(() =>
        {
            Assert.That(a == same && !(a != same), Is.True, "same values");
            Assert.That(a != other && !(a == other), Is.True, "one value changed");
            AssertValueEquality(a, same, other);
        });
    }

    [Test]
    public void ClimberState_ComparesByValue()
    {
        ClimberState a = new(true, false, false, 0.75f, 1.25f);
        ClimberState same = new(true, false, false, 0.75f, 1.25f);
        ClimberState other = new(true, false, true, 0.75f, 1.25f);

        Assert.Multiple(() =>
        {
            Assert.That(a == same && !(a != same), Is.True, "same values");
            Assert.That(a != other && !(a == other), Is.True, "one value changed");
            AssertValueEquality(a, same, other);
        });
    }

    [Test]
    public void LedgeShape_ComparesByValue()
    {
        LedgeShape a = new(true, 0.4f, 1.8f, 0.95f, true);
        LedgeShape same = new(true, 0.4f, 1.8f, 0.95f, true);
        LedgeShape other = new(true, 0.4f, 1.9f, 0.95f, true);

        Assert.Multiple(() =>
        {
            Assert.That(a == same && !(a != same), Is.True, "same values");
            Assert.That(a != other && !(a == other), Is.True, "one value changed");
            AssertValueEquality(a, same, other);
        });
    }

    [Test]
    public void LedgeLimits_ComparesByValue()
    {
        LedgeReach reach = new(3.0f, 2.5f, 1.2f);
        LedgeLimits a = new(1.8f, 3.8f, reach, 0.8f, 0.7f, 0.5f);
        LedgeLimits same = new(1.8f, 3.8f, reach, 0.8f, 0.7f, 0.5f);
        LedgeLimits other = new(1.8f, 3.8f, new LedgeReach(3.0f, 2.4f, 1.2f), 0.8f, 0.7f, 0.5f);

        Assert.Multiple(() =>
        {
            Assert.That(a == same && !(a != same), Is.True, "same values");
            Assert.That(a != other && !(a == other), Is.True, "the reach changed");
            AssertValueEquality(a, same, other);
        });
    }

    [Test]
    public void ClimbPathFacts_ComparesByValue()
    {
        ClimbPathFacts a = new(0.1f, 1.9f, 1.8f, 0.45f, 0.2f, 0.9f);
        ClimbPathFacts same = new(0.1f, 1.9f, 1.8f, 0.45f, 0.2f, 0.9f);
        ClimbPathFacts other = new(0.1f, 1.9f, 1.8f, 0.45f, 0.2f, 1.0f);

        Assert.Multiple(() =>
        {
            Assert.That(a == same && !(a != same), Is.True, "same values");
            Assert.That(a != other && !(a == other), Is.True, "one value changed");
            AssertValueEquality(a, same, other);
        });
    }

    [Test]
    public void ReachTiming_ToString_NamesBothValues()
    {
        Assert.That(new ReachTiming(0.25f, 0.6f).ToString(), Is.EqualTo("reach=0.25s/m, max=0.60s"));
    }

    [Test]
    public void LedgeReach_ToString_NamesEveryReach()
    {
        Assert.That(new LedgeReach(3.0f, 2.5f, 1.2f).ToString(), Is.EqualTo("ground<=3.00m, air=1.20..2.50m"));
    }

    [Test]
    public void ClimbPathFacts_ToString_NamesEveryFact()
    {
        string text = new ClimbPathFacts(0.1f, 1.9f, 1.8f, 0.45f, 0.2f, 0.9f).ToString();

        Assert.That(text,
            Is.EqualTo("footLift=0.100/1.900m, ledge=1.800m, wall=0.450m, grip=0.200..0.900s"));
    }

    [Test]
    public void DebugLog_IsWrittenWhileOn()
    {
        _ = new ReachTiming(0.3f, 0.5f) == new ReachTiming(0.3f, 0.5f);

        Assert.That(_lines, Is.Not.Empty, "the log lines of the members run while the debug log is on");
    }

    /// Equals(T), Equals(object) and GetHashCode agree: equal values are equal in every form, a changed value is not,
    /// and no value equals null or another type.
    private static void AssertValueEquality<T>(T a, T same, T other) where T : struct, IEquatable<T>
    {
        Assert.That(a.Equals(same), Is.True, $"{typeof(T).Name}.Equals(same)");
        Assert.That(a.Equals((object)same), Is.True, $"{typeof(T).Name}.Equals((object)same)");
        Assert.That(a.GetHashCode(), Is.EqualTo(same.GetHashCode()), $"{typeof(T).Name} hash of equal values");
        Assert.That(a.GetHashCode(), Is.Not.EqualTo(other.GetHashCode()), $"{typeof(T).Name} hash of a changed value");
        Assert.That(a.Equals(other), Is.False, $"{typeof(T).Name}.Equals(other)");
        Assert.That(a.Equals((object)other), Is.False, $"{typeof(T).Name}.Equals((object)other)");
        Assert.That(a.Equals(null), Is.False, $"{typeof(T).Name}.Equals(null)");
        Assert.That(a.Equals("text"), Is.False, $"{typeof(T).Name}.Equals(another type)");
    }
}
