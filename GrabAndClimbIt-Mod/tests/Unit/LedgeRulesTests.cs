using GrabAndClimbIt.Features.LedgeClimb.Domain;
using KydlCore.Core;

namespace GrabAndClimbIt.Tests.Unit;

/// <summary>Every branch of <see cref="LedgeRules"/>, in priority order (D-004, D-006, D-008, D-018: 1.8..3.8 m, jump reach / hand reach).</summary>
public class LedgeRulesTests
{
    private static readonly LedgeLimits Limits = new LedgeLimits(minHeight: 1.8f, maxHeight: 3.8f, maxGroundReach: 3.0f, maxAirReach: 2.5f,
        minAirReach: 1.2f, maxWallDistance: 0.8f, minTopNormalY: 0.7f, minForwardInput: 0.5f);
    private static readonly LedgeShape GoodLedge = new LedgeShape(wallHit: true, wallDistance: 0.4f, topHeight: 2.4f, topNormalY: 1f, headroomFree: true);
    private static readonly ClimberState Ready = new ClimberState(onGround: true, encumbered: false, busy: false, forwardInput: 1f);

    private static ClimberState InTheAir(float aboveGround, bool touching = false) =>
        new ClimberState(onGround: touching, encumbered: false, busy: false, forwardInput: 1f, heightAboveGround: aboveGround);

    private static LedgeShape Top(float aboveFeet) => new LedgeShape(true, 0.4f, aboveFeet, 1f, true);

    [Test]
    public void Decide_GoodLedge_AcceptsWithTopHeight()
    {
        OperationResponse<float> r = LedgeRules.Decide(GoodLedge, Ready, Limits);

        Assert.Multiple(() =>
        {
            Assert.That(r.Status, Is.EqualTo(ResponseStatus.Success));
            Assert.That(r.Value, Is.EqualTo(2.4f));
            Assert.That(r.Reason, Is.EqualTo(LedgeRules.Accepted));
        });
    }

    [TestCase(1.8f, Description = "lowest top in range (D-018)")]
    [TestCase(3.0f, Description = "highest top a jump from the ground reaches")]
    public void Decide_FromTheGround_TopAtTheLimits_Accepts(float top)
    {
        Assert.That(LedgeRules.Decide(Top(top), Ready, Limits).Status, Is.EqualTo(ResponseStatus.Success));
    }

    [Test]
    public void Decide_Busy_RejectsBeforeEverythingElse()
    {
        var climber = new ClimberState(onGround: false, encumbered: true, busy: true, forwardInput: 0f);

        Assert.That(LedgeRules.Decide(default(LedgeShape), climber, Limits).Reason, Is.EqualTo(LedgeRules.Busy));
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
        var shape = new LedgeShape(true, 0.81f, 2.4f, 1f, true);

        Assert.That(LedgeRules.Decide(shape, Ready, Limits).Reason, Is.EqualTo(LedgeRules.WallTooFar));
    }

    [Test]
    public void Decide_TopBelowRange_LeavesItToTheVanillaJump()
    {
        Assert.That(LedgeRules.Decide(Top(1.79f), Ready, Limits).Reason, Is.EqualTo(LedgeRules.TooLow));
    }

    [Test]
    public void Decide_InTheAir_TopBelowRangeAboveTheGround_Rejects()
    {
        // 1.0 m above the feet, but the feet are 0.7 m up: 1.7 m above the ground is below the range
        Assert.That(LedgeRules.Decide(Top(1.0f), InTheAir(0.7f), Limits).Reason, Is.EqualTo(LedgeRules.TooLow));
    }

    [Test]
    public void Decide_FromTheGround_WallGoesOnAboveTheProbe_AsksForAJumpAtTheWall()
    {
        Assert.That(LedgeRules.Decide(Top(float.PositiveInfinity), Ready, Limits).Reason, Is.EqualTo(LedgeRules.AboveJumpReach));
    }

    [Test]
    public void Decide_InTheAir_WallGoesOnAboveTheProbe_IsAboveTheHands()
    {
        Assert.That(LedgeRules.Decide(Top(float.PositiveInfinity), InTheAir(1.0f), Limits).Reason, Is.EqualTo(LedgeRules.AboveHandReach));
    }

    [Test]
    public void Decide_FromTheGround_TopFoundAbove38m_Rejects()
    {
        // a top the probe did find (within a jump's reach from a step) that is still higher than 3.8 m above the ground below
        Assert.That(LedgeRules.Decide(Top(2.0f), InTheAir(1.9f, touching: true), Limits).Reason, Is.EqualTo(LedgeRules.TooHigh));
    }

    [Test]
    public void Decide_InTheAir_TopMoreThan38mAboveTheGround_Rejects()
    {
        // within the hands' reach (2.2 m), but 1.7 + 2.2 = 3.9 m above the ground
        Assert.That(LedgeRules.Decide(Top(2.2f), InTheAir(1.7f), Limits).Reason, Is.EqualTo(LedgeRules.TooHigh));
    }

    [Test]
    public void Decide_FromTheGround_TopAboveAJumpsReach_AsksForAJumpAtTheWall()
    {
        Assert.That(LedgeRules.Decide(Top(3.01f), Ready, Limits).Reason, Is.EqualTo(LedgeRules.AboveJumpReach));
    }

    [TestCase(1.3f, 2.5f, Description = "3.8 m ledge from 1.3 m up: the double jump grabs the top of the range")]
    [TestCase(1.0f, 1.2f, Description = "lowest top the hands grab in the air")]
    public void Decide_InTheAir_TopWithinTheHands_Accepts(float aboveGround, float top)
    {
        Assert.That(LedgeRules.Decide(Top(top), InTheAir(aboveGround), Limits).Status, Is.EqualTo(ResponseStatus.Success));
    }

    [Test]
    public void Decide_TouchingAWallInTheAir_UsesTheJumpReach()
    {
        // the game counts a mid-air touch of a steep object as ground (the wall-contact double jump): 2.6 m above the feet is within a jump
        Assert.That(LedgeRules.Decide(Top(2.6f), InTheAir(1.0f, touching: true), Limits).Status, Is.EqualTo(ResponseStatus.Success));
    }

    [Test]
    public void Decide_InTheAir_TopAboveTheHands_Rejects()
    {
        Assert.That(LedgeRules.Decide(Top(2.51f), InTheAir(1.0f), Limits).Reason, Is.EqualTo(LedgeRules.AboveHandReach));
    }

    [Test]
    public void Decide_InTheAir_TopBelowTheHands_IsLandedOn()
    {
        Assert.That(LedgeRules.Decide(Top(1.19f), InTheAir(1.0f), Limits).Reason, Is.EqualTo(LedgeRules.BelowHands));
    }

    [Test]
    public void Decide_SteepTop_Rejects()
    {
        var shape = new LedgeShape(true, 0.4f, 2.4f, 0.69f, true);

        Assert.That(LedgeRules.Decide(shape, Ready, Limits).Reason, Is.EqualTo(LedgeRules.TopTooSteep));
    }

    [Test]
    public void Decide_NoHeadroom_Rejects()
    {
        var shape = new LedgeShape(true, 0.4f, 2.4f, 1f, false);

        Assert.That(LedgeRules.Decide(shape, Ready, Limits).Reason, Is.EqualTo(LedgeRules.NoHeadroom));
    }

    [TestCase(1f, 0.05f, Description = "flat top: the skin only")]
    [TestCase(0.8f, 0.275f, Description = "37 degrees (the user's rock): skin + 0.3 * 0.75")]
    [TestCase(0.7071068f, 0.35f, Description = "45 degrees: skin + radius")]
    [TestCase(0f, 0.35f, Description = "no upward normal: skin + radius")]
    public void StandClearance_RisesWithTheSlope(float normalY, float expected)
    {
        Assert.That(LedgeRules.StandClearance(normalY, 0.3f, 0.05f), Is.EqualTo(expected).Within(1e-4f));
    }
}
