// DomainTextTests.cs - unit tests of the texts the climb decision and state log lines are built from.

using GrabAndClimbIt.Features.LedgeClimb.Domain;

namespace GrabAndClimbIt.Tests.Unit;

/// <summary>
///     The texts the climb's DECISION / STATE log lines are built from (PROJECT_RULES 28: every value of a decision is
///     in its log line). A text that lost a field would hide why a climb was refused, so each one is pinned down
///     (Stryker: an emptied text survived every other test).
/// </summary>
[SetCulture("en-US")]
public class DomainTextTests
{
    [Test]
    public void LedgeShape_ToString_NamesEveryProbeValue()
    {
        string text = new LedgeShape(true, 0.4f, 1.8f, 0.95f, false).ToString();

        Assert.That(text, Is.EqualTo("wall=True, wallDist=0.40m, top=1.80m, topNormalY=0.95, headroom=False"));
    }

    [Test]
    public void ClimberState_ToString_NamesEveryClimberValue()
    {
        string text = new ClimberState(true, false, true, 0.75f, 1.25f).ToString();

        Assert.That(text, Is.EqualTo("onGround=True, encumbered=False, busy=True, forward=0.75, aboveGround=1.25m"));
    }

    [Test]
    public void LedgeLimits_ToString_NamesEveryLimit()
    {
        string text = new LedgeLimits(1.8f, 3.8f, new LedgeReach(3.0f, 2.3f, 1.2f), 0.8f, 0.7f, 0.5f).ToString();

        Assert.That(text,
            Is.EqualTo(
                "height=1.80..3.80m, groundReach<=3.00m, airReach=1.20..2.30m, wallDist<=0.80m, topNormalY>=0.70, " +
                "forward>=0.50"));
    }

    [Test]
    public void ClimbOffset_ToString_NamesUpAndForward()
    {
        string text = new ClimbOffset(1.25f, -0.5f).ToString();

        Assert.That(text, Is.EqualTo("up=1.250m, forward=-0.500m"));
    }
}
