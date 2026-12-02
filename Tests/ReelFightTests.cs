namespace FarmGame.Tests;

public class ReelFightTests
{
    private const float Frame = 1f / 60f;

    private static void Run(ReelFight fight, float seconds, bool holding)
    {
        for (float t = 0; t < seconds && !fight.IsOver; t += Frame)
            fight.Update(Frame, holding);
    }

    [Fact]
    public void HoldingForeverSnapsTheLine()
    {
        var fight = new ReelFight(new CalmFish(), difficulty: 1);
        Run(fight, 10f, holding: true);
        Assert.True(fight.IsSnapped);
        Assert.False(fight.IsCaught);
    }

    [Fact]
    public void NeverReelingLetsTheFishEscape()
    {
        var fight = new ReelFight(new CalmFish(), difficulty: 1);
        Run(fight, 10f, holding: false);
        Assert.True(fight.IsEscaped);
    }

    [Fact]
    public void PulsingTheReelCatchesAnEasyFish()
    {
        // Tahan saat tegangan rendah, lepas saat mendekati merah: cara bermain yang benar
        var fight = new ReelFight(new CalmFish(), difficulty: 1);
        for (int frame = 0; frame < 60 * 60 && !fight.IsOver; frame++)
            fight.Update(Frame, holdingReel: fight.Tension < 0.8f);

        Assert.True(fight.IsCaught);
    }

    [Fact]
    public void TensionAndDistanceStayInRange()
    {
        var fight = new ReelFight(new JumperFish(), difficulty: 5);
        for (int frame = 0; frame < 600 && !fight.IsOver; frame++)
        {
            fight.Update(Frame, holdingReel: frame % 90 < 45);
            Assert.InRange(fight.Tension, 0f, 1.3f);
            Assert.InRange(fight.Distance, 0f, 1f);
        }
    }
}

public class FishBehaviorTests
{
    [Theory]
    [InlineData("calm")]
    [InlineData("dart")]
    [InlineData("jumper")]
    [InlineData("diver")]
    public void EveryBehaviorPullsBetweenZeroAndOne(string name)
    {
        FishBehavior behavior = FishBehavior.FromName(name);
        for (float t = 0; t < 20f; t += 0.05f)
            Assert.InRange(behavior.PullAt(t), 0f, 1f);
    }

    [Fact]
    public void UnknownBehaviorIsADataError()
    {
        Assert.Throws<FarmGame.Data.GameDataException>(() => FishBehavior.FromName("flying"));
    }

    [Fact]
    public void OnlyJumpersJump()
    {
        bool jumped = false;
        for (float t = 0; t < 10f; t += 0.05f)
        {
            jumped |= new JumperFish().IsJumpingAt(t);
            Assert.False(new CalmFish().IsJumpingAt(t));
        }
        Assert.True(jumped);
    }
}

public class TweenTests
{
    [Fact]
    public void AnimatorReturnsToNormalPoseWhenDone()
    {
        var animator = new Animator();
        animator.Play(new PopTween());
        animator.Play(new WiggleTween());
        animator.Play(new HopTween());

        animator.Update(0.1f);
        Assert.True(animator.IsPlaying);

        for (int i = 0; i < 60; i++)
            animator.Update(1f / 60f);
        animator.Update(0f);

        Assert.False(animator.IsPlaying);
        Assert.Equal(1f, animator.Pose.ScaleX);
        Assert.Equal(0f, animator.Pose.OffsetY);
        Assert.Equal(0f, animator.Pose.AngleDegrees);
    }

    [Fact]
    public void ScaleNeverReachesZeroEvenWithHugeSquash()
    {
        var animator = new Animator();
        animator.Play(new SquashTween(amount: 2f));
        for (int i = 0; i < 20; i++)
        {
            animator.Update(1f / 60f);
            Assert.True(animator.Pose.ScaleY > 0f);
            Assert.True(animator.Pose.ScaleX > 0f);
        }
    }

    [Fact]
    public void HopGoesUpInTheMiddle()
    {
        var animator = new Animator();
        animator.Play(new HopTween(heightPixels: 4f, durationSeconds: 0.3f));
        animator.Update(0.15f);
        Assert.True(animator.Pose.OffsetY < -3.9f);   // negatif = naik
    }
}
