using Companion;
using Xunit;
public class CareTests
{
    static Pet Create()
    {
        var p = new Pet { X = 200, Y = 504, Rest = true, AutoFeed = false };
        p.World.Areas = [new(0, 0, 800, 600)];
        Run(p, .5);
        return p;
    }
    static void Run(Pet p, double seconds, int fps = 30)
    {
        for (int i = 0; i < (int)(seconds * fps); i++) p.Advance(1d / fps, 0, 704, 0, 504, 96, 700, 510);
    }
    [Fact]
    public void PauseFreezesAllNeeds()
    {
        var p = Create(); p.Care(Behavior.Sleep); p.Paused = true;
        var before = (p.Energy, p.Happiness, p.Satiety, p.Cleanliness, p.Bond);
        Run(p, 100);
        Assert.Equal(before, (p.Energy, p.Happiness, p.Satiety, p.Cleanliness, p.Bond));
        Assert.True(p.Sleeping);
    }
    [Fact]
    public void StrokeIsRateLimited()
    {
        var p = Create(); double bond = p.Bond;
        p.Stroke(); p.Stroke(); Assert.Equal(bond + 2, p.Bond);
        Run(p, 2); p.Stroke(); Assert.Equal(bond + 4, p.Bond);
    }
    [Fact]
    public void SleepingRestoresAndGrabWakes()
    {
        var p = Create(); Run(p, 60); double energy = p.Energy;
        p.Care(Behavior.Sleep); Run(p, 2);
        Assert.True(p.Energy > energy); Assert.True(p.Sleeping);
        p.Grab(); Assert.False(p.Sleeping); Assert.True(p.Held);
    }
    [Fact]
    public void GroomEndsAndCleans()
    {
        var p = Create(); Run(p, 90); double before = p.Cleanliness;
        p.Care(Behavior.Groom); Run(p, 5);
        Assert.True(p.Cleanliness > before); Assert.Equal(Behavior.Free, p.Action);
    }
    [Fact]
    public void RepeatedThrowTriggersAvoidance()
    {
        var p = Create(); p.Rest = false;
        for (int i = 0; i < 2; i++) { p.Grab(); p.Release(400, 0); }
        Assert.Equal(Behavior.Angry, p.Action); Assert.True(p.Happiness < 70);
        Run(p, 2.5); Assert.Equal(Behavior.Sulk, p.Action); Assert.True(p.Vx < 0);
        p.Stroke(); Assert.Equal(Behavior.Free, p.Action); Assert.True(p.Joy > 0);
    }
    [Fact]
    public void ChaseMovesAndEnds()
    {
        var p = Create(); p.Rest = false; p.Care(Behavior.Chase);
        Run(p, 1); Assert.True(p.X > 250); Run(p, 6.5);
        Assert.Equal(Behavior.Free, p.Action); Assert.True(p.Bond > 25);
    }
    [Fact]
    public void CareCannotCancelHunt()
    {
        var p = Create(); p.Care(Behavior.Sleep);
        Assert.True(p.Feed(Insect.Ant, 96)); Assert.False(p.Sleeping);
        p.Care(Behavior.Groom); Assert.Equal(Behavior.Free, p.Action);
        Run(p, 7); Assert.Equal(1, p.Meals); Assert.Equal(54, p.Satiety);
    }
    [Fact]
    public void FatigueLeadsToRestAndRecovery()
    {
        var p = Create(); bool sleep = false, groom = false, woke = false;
        for (int n = 0; n < 1500; n++)
        {
            Run(p, 1, 10);
            sleep |= p.Sleeping; groom |= p.Action == Behavior.Groom;
            woke |= sleep && !p.Sleeping && p.Energy > 50;
            foreach (var v in new[] { p.Satiety, p.Happiness, p.Cleanliness, p.Energy, p.Bond }) Assert.InRange(v, 0, 100);
        }
        Assert.True(sleep && groom && woke); Assert.Equal(0, p.Satiety);
        p.Stroke(); p.Feed(Insect.Ant, 96); Run(p, 8); Assert.True(p.Satiety > 0);
    }
    [Fact]
    public void HungerAcceleratesFeeding()
    {
        var p = Create(); Run(p, 435); p.Stroke(); p.SetInterval(15); p.AutoFeed = true;
        Run(p, 10); Assert.NotEqual(HuntPhase.Idle, p.Phase);
    }
    [Fact]
    public void SpeechCooldownAndDiversity()
    {
        var v = new Speech { Chance = 1, Duration = 3 }; v.Lines["pat"] = ["가", "나"];
        Assert.True(v.Say("pat", 0)); var first = v.Text;
        Assert.False(v.Say("pat", 3)); Assert.True(v.Say("pat", 10));
        Assert.NotEqual(first, v.Text);
        v.Chance = 0; Assert.False(v.Say("pat", 40, true));
    }
    [Fact]
    public void DuplicateIssuesDoNotRepeatGreeting()
    {
        var p = Create(); p.Mode(true); p.Voice.Chance = 1; p.Voice.Lines["first"] = ["밥이다!"];
        var signal = new Signal(Guid.NewGuid(), "active", Insect.Ant);
        p.Receive(signal); Assert.Equal("밥이다!", p.Voice.Text);
        Run(p, 10); p.Receive(signal); Assert.True(p.Voice.End < p.Time);
        Assert.Equal(0, p.CodeMeals);
    }
}
