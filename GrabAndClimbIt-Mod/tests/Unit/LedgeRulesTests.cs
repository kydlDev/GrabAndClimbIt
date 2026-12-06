using GrabAndClimbIt.Features.LedgeClimb.Domain;
using KydlCore.Core;

namespace GrabAndClimbIt.Tests.Unit;

/// <summary>Every branch of <see cref="LedgeRules"/>, in priority order (D-004, D-005, D-006, D-008).</summary>
public class LedgeRulesTests
{
    private static readonly LedgeLimits Limits = new LedgeLimits(minHeight: 1.0f, maxHeight: 2.2f, maxWallDistance: 0.8f, minTopNormalY: 0.7f, minForwardInput: 0.5f);
    private static readonly LedgeShape GoodLedge = new LedgeShape(wallHit: true, wallDistance: 0.4f, topHeight: 1.8f, topNormalY: 1f, headroomFree: true);
    private static readonly ClimberState Ready = new ClimberState(onGround: true, encumbered: false, busy: false, forwardInput: 1f);

    [Test]
    public void Decide_GoodLedge_AcceptsWithTopHeight()
    {
        OperationResponse<float> r = LedgeRules.Decide(GoodLedge, Ready, Limits);

        Assert.Multiple(() =>
        {
            Assert.That(r.Status, Is.EqualTo(ResponseStatus.Success));
            Assert.That(r.Value, Is.EqualTo(1.8f));
            Assert.That(r.Reason, Is.EqualTo(LedgeRules.Accepted));
        });
    }

    [TestCase(1.0f, Description = "lowest top in range")]
    [TestCase(2.2f, Description = "highest top in range (D-005)")]
    public void Decide_TopAtTheLimits_Accepts(float top)
    {
        var shape = new LedgeShape(true, 0.4f, top, 1f, true);

        Assert.That(LedgeRules.Decide(shape, Ready, Limits).Status, Is.EqualTo(ResponseStatus.Success));
    }

    [Test]
    public void Decide_Busy_RejectsBeforeEverythingElse()
    {
        var climber = new ClimberState(onGround: false, encumbered: true, busy: true, forwardInput: 0f);

        Assert.That(LedgeRules.Decide(default(LedgeShape), climber, Limits).Reason, Is.EqualTo(LedgeRules.Busy));
    }

    [Test]
    public void Decide_InTheAir_Rejects()
    {
        var climber = new ClimberState(onGround: false, encumbered: false, busy: false, forwardInput: 1f);

        Assert.That(LedgeRules.Decide(GoodLedge, climber, Limits).Reason, Is.EqualTo(LedgeRules.NotOnGround));
    }

    [TestCase(0f)]
    [TestCase(0.49f)]
    public void Decide_NotWalkingForward_Rejects(float forward)
    {
        var climber = new ClimberState(true, false, false, forward);

        Assert.That(LedgeRules.Decide(GoodLedge, climber, Limits).Reason, Is.EqualTo(LedgeRules.NoForwardInput));
    }

    [Test]
    public void Decide_Encumbered_Rejects()
    {
        var climber = new ClimberState(onGround: true, encumbered: true, busy: false, forwardInput: 1f);

        Assert.That(LedgeRules.Decide(GoodLedge, climber, Limits).Reason, Is.EqualTo(LedgeRules.Encumbered));
    }

    [Test]
    public void Decide_NoWall_Rejects()
    {
        var shape = new LedgeShape(false, 0f, 0f, 0f, false);

        Assert.That(LedgeRules.Decide(shape, Ready, Limits).Reason, Is.EqualTo(LedgeRules.NoWall));
    }

    [Test]
    public void Decide_WallTooFar_Rejects()
    {
        var shape = new LedgeShape(true, 0.81f, 1.8f, 1f, true);

        Assert.That(LedgeRules.Decide(shape, Ready, Limits).Reason, Is.EqualTo(LedgeRules.WallTooFar));
    }

    [Test]
    public void Decide_TopBelowRange_LeavesItToTheVanillaJump()
    {
        var shape = new LedgeShape(true, 0.4f, 0.99f, 1f, true);

        Assert.That(LedgeRules.Decide(shape, Ready, Limits).Reason, Is.EqualTo(LedgeRules.TooLow));
    }

    [TestCase(2.21f)]
    [TestCase(float.PositiveInfinity)]
    public void Decide_TopAboveReach_Rejects(float top)
    {
        var shape = new LedgeShape(true, 0.4f, top, 1f, true);

        Assert.That(LedgeRules.Decide(shape, Ready, Limits).Reason, Is.EqualTo(LedgeRules.TooHigh));
    }

    [Test]
    public void Decide_SteepTop_Rejects()
    {
        var shape = new LedgeShape(true, 0.4f, 1.8f, 0.69f, true);

        Assert.That(LedgeRules.Decide(shape, Ready, Limits).Reason, Is.EqualTo(LedgeRules.TopTooSteep));
    }

    [Test]
    public void Decide_NoHeadroom_Rejects()
    {
        var shape = new LedgeShape(true, 0.4f, 1.8f, 1f, false);

        Assert.That(LedgeRules.Decide(shape, Ready, Limits).Reason, Is.EqualTo(LedgeRules.NoHeadroom));
    }
}
