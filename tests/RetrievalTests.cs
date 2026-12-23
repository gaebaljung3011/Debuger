using Companion;
using Xunit;

public class RetrievalTests
{
    [Theory]
    [InlineData(false, 30)]
    [InlineData(false, 60)]
    [InlineData(true, 30)]
    [InlineData(true, 60)]
    public void ThreadReachesDistantCocoonBeforeMotion(bool developer, int fps)
    {
        var p = new Pet { X = 3100, Y = 1904, Rest = true, AutoFeed = false };
        p.World.Areas = [new(0, 0, 3840, 2000)];
        void Tick() => p.Advance(1d / fps, 0, 3744, 0, 1904, 96, 0, 0);
        var id = Guid.NewGuid();
        if (developer)
        {
            p.Mode(true);
            p.Receive(new(id, "active", Insect.Ant));
        }
        else
        {
            p.SaveNext = true;
            Assert.True(p.Feed(Insect.Ant, 96));
        }
        for (int i = 0; i < 6 * fps; i++) Tick();
        if (developer)
        {
            var issue = p.Issues.Single();
            Assert.True(issue.Captured);
            issue.DisplaySlot = 7;
            p.Receive(new(id, "checking", Insect.Ant));
            p.Receive(new(id, "resolved", Insect.Ant));
            for (int i = 0; i < fps && p.Phase == HuntPhase.Idle; i++) Tick();
        }
        else Assert.True(p.Feed(default, 96, true));
        Assert.Equal(HuntPhase.Attach, p.Phase);
        Assert.Equal(developer ? 148 : 68, p.BugX);
        Assert.Equal(developer ? 108 : 68, p.BugY);
        double x = p.BugX, y = p.BugY;
        bool extending = false, attached = false, moving = false;
        for (int i = 0; i < fps; i++)
        {
            Tick();
            if (p.Phase == HuntPhase.Attach)
            {
                Assert.Equal(x, p.BugX);
                Assert.Equal(y, p.BugY);
                if (p.ThreadReach < 1) extending = true;
                else attached = true;
            }
            else
            {
                Assert.True(attached);
                Assert.Equal(HuntPhase.Reel, p.Phase);
                Assert.Equal(1, p.ThreadReach);
                if (p.BugX > x) moving = true;
            }
        }
        Assert.True(extending && attached && moving);
        for (int i = 0; i < 3 * fps; i++) Tick();
        Assert.Equal(1, p.CodeMeals + p.Meals);
    }
}
