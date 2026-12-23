// LedgePropertyTests.cs - Property tests (FsCheck): palm weight and standing check hold for any input

using System;
using FsCheck;
using GrabAndClimbIt.Features.LedgeClimb.Domain;

namespace GrabAndClimbIt.Tests.Unit;

/// <summary>
///     Property tests (FsCheck): the palms never pull more than fully and never jump, and the standing check starts
///     clear of any slope it stands on.
/// </summary>
[TestFixture]
public class LedgePropertyTests
{
    private const float Tolerance = 0.0005f;

    [Test]
    public void PalmWeight_IsBetweenNothingAndFull_AndChangesOnlyAsFastAsTheFade()
    {
        Props.Check(Prop.ForAll(Props.GameFloat(3f).ToArbitrary(), Props.GameFloat(3f).ToArbitrary(), (a, b) =>
        {
            GripWindow window = GripWindow.GrabClimb;
            float first = window.Weight(a);
            float second = window.Weight(b);
            bool range = first >= 0f && first <= 1f;
            return range && Math.Abs(first - second) <= Math.Abs(a - b) / window.Fade + Tolerance;
        }));
    }

    [Test]
    public void PalmWeight_IsFullWhileTheHandsHoldTheLedge()
    {
        Props.Check(Prop.ForAll(Gen.Choose(0, 1000).ToArbitrary(), part =>
        {
            GripWindow window = GripWindow.GrabClimb;
            float time = window.Start + (window.End - window.Start) * (part / 1000f);
            return window.Weight(time) >= 1f - Tolerance;
        }));
    }

    [Test]
    public void StandingCheck_StartsAboveTheSlopeEverywhereInItsRadius()
    {
        Props.Check(Prop.ForAll(Gen.Choose(0, 80).ToArbitrary(), Gen.Choose(1, 100).ToArbitrary(), (degrees, cm) =>
        {
            const float skin = 0.05f;
            float radius = cm / 100f;
            double slope = degrees * Math.PI / 180.0;
            float clearance = LedgeRules.StandClearance((float)Math.Cos(slope), radius, skin);
            double rise = radius * Math.Tan(slope);
            return clearance >= skin - Tolerance && clearance - rise >= skin - 0.01 * radius;
        }));
    }
}
