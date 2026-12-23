using Companion;
using Xunit;

public class HuntTests
{
    static Pet Start()
    {
        var p = new Pet { X = 520, Y = 604, Rest = true };
        p.World.Areas = [new(0, 0, 1100, 700)];
        return p;
    }
    static void Run(Pet p, int frames)
    {
        for (int i = 0; i < frames; i++) p.Advance(1d / 60, 0, 1004, 0, 604, 96, 0, 0);
    }
    [Theory]
    [InlineData(Insect.Fly)]
    [InlineData(Insect.Ant)]
    [InlineData(Insect.Mosquito)]
    [InlineData(Insect.Beetle)]
    [InlineData(Insect.Gold)]
    public void OneMeal(Insect kind)
    {
        var p = Start(); Assert.True(p.Feed(kind, 96)); Assert.False(p.Feed(kind, 96));
        Run(p, 115); Assert.Equal(HuntPhase.Shoot, p.Phase);
        Run(p, 30); Assert.Equal(HuntPhase.Wrap, p.Phase);
        Run(p, 75); Assert.Equal(HuntPhase.Reel, p.Phase);
        Run(p, 65); Assert.Equal(HuntPhase.Eat, p.Phase);
        Run(p, 90); Assert.Equal(1, p.Meals); Assert.Equal(HuntPhase.Idle, p.Phase);
    }
    [Fact]
    public void SaveAndRetrieveOnce()
    {
        var p = Start(); p.SaveNext = true; p.Feed(Insect.Ant, 96); Run(p, 340);
        Assert.Equal(1, p.Webs); Assert.Equal(Insect.Ant, p.Stored); Assert.Equal(0, p.Meals);
        Assert.True(p.Feed(default, 96, true)); Run(p, 35); p.CancelHunt();
        Assert.True(p.ShowStored);
        Assert.True(p.Feed(default, 96, true)); Run(p, 200);
        Assert.False(p.Feed(default, 96, true)); Assert.Equal(1, p.Meals);
    }
    [Fact]
    public void DisabledSilk()
    {
        var p = Start(); p.BuildWeb(); p.Hang(0, 96); p.EnableSilk(false);
        p.BuildWeb(); Assert.Equal(0, p.Webs); Assert.False(p.Hanging);
        p.Feed(Insect.Gold, 96); Run(p, 120); Assert.Equal(HuntPhase.Reel, p.Phase);
        Run(p, 140); Assert.Equal(1, p.Meals);
    }
    [Fact]
    public void CaptureInterrupted()
    {
        var p = Start(); p.Feed(Insect.Gold, 96); Run(p, 155); p.Grab();
        Run(p, 400); Assert.Equal(HuntPhase.Idle, p.Phase); Assert.Equal(0, p.Meals);
        p.Release(0, 0); Assert.True(p.Feed(Insect.Ant, 96));
    }
    [Fact]
    public void AutoAndPause()
    {
        var p = Start(); Run(p, 1100); Assert.Equal(HuntPhase.Watch, p.Phase);
        p.Paused = true; double t = p.Progress; Run(p, 200); Assert.Equal(t, p.Progress);
        p.Paused = false; p.AutoFeed = false; Run(p, 4200); Assert.Equal(1, p.Meals);
    }
    [Fact]
    public void WebLimits()
    {
        var p = Start(); p.BuildWeb(); p.BuildWeb(); p.BuildWeb(); Assert.Equal(2, p.Webs);
        p.SetWebLimit(1); Assert.Equal(1, p.Webs); p.ClearWebs(); Assert.Equal(0, p.Webs);
    }
    [Fact]
    public void PendulumAndDrop()
    {
        var p = Start(); p.Hang(0, 96); Run(p, 130); double x = p.X;
        Run(p, 20); Assert.NotEqual(x, p.X); Assert.True(p.Y < 300);
        p.ReelBy(210); Run(p, 100); Assert.True(p.Y > 300);
        p.LetGo(); Run(p, 160); Assert.True(p.Grounded);
    }
    [Fact]
    public void NapAndInterrupt()
    {
        var p = Start(); p.Hang(0, 96, true); Run(p, 160); Assert.True(p.Eyes < .1);
        p.PushSwing(); Assert.False(p.Napping); p.Climb(1); Assert.False(p.Hanging);
        Assert.Equal(Route.Approach, p.Path);
    }
    [Fact]
    public void EdgeSwing()
    {
        var p = Start(); p.X = 0; p.Hang(0, 96); p.PushSwing();
        for (int i = 0; i < 600; i++) { Run(p, 1); Assert.InRange(p.X, 0, 1004); Assert.InRange(p.Y, 0, 604); }
    }
    [Fact]
    public void KeepStoredWhileDisabled()
    {
        var p = Start(); p.SaveNext = true; p.Feed(Insect.Fly, 96); Run(p, 330);
        p.EnableSilk(false); Assert.Equal(0, p.Webs); Assert.False(p.Feed(default, 96, true));
        p.EnableSilk(true); Assert.Equal(1, p.Webs); Assert.True(p.ShowStored);
        p.ClearWebs(); Assert.Null(p.Stored);
    }
    [Fact]
    public void ChooseInterval()
    {
        var p = Start(); p.SetInterval(15); Run(p, 890); Assert.Equal(HuntPhase.Idle, p.Phase);
        Run(p, 20); Assert.Equal(HuntPhase.Watch, p.Phase);
    }
}
