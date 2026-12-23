using System.Drawing;
using Companion;
using Xunit;
public class SurfaceTests
{
    static Pet NewPet()
    {
        var p = new Pet { X = 200, Y = 10, Rest = true };
        p.World.Windows.Add(new(7, new Rectangle(100, 300, 400, 200)));
        return p;
    }
    static void Step(Pet p, int frames = 100)
    {
        for (int i = 0; i < frames; i++) { p.Follow(96); p.Advance(1d / 60, 0, 704, 0, 504, 96, 100, 100); }
    }
    [Fact]
    public void RideAndFall()
    {
        var p = NewPet(); Step(p);
        Assert.Equal(7, p.Platform);
        Assert.Equal(204, p.Y);
        p.World.Windows[0] = new(7, new Rectangle(160, 250, 400, 200));
        Step(p, 1);
        Assert.Equal(260, p.X); Assert.Equal(154, p.Y);
        p.World.Windows.Clear(); Step(p);
        Assert.Equal(504, p.Y); Assert.Equal(0, p.Platform);
    }
    [Fact]
    public void CoveredLedgeIgnored()
    {
        var p = NewPet();
        p.World.Windows.Insert(0, new(8, new Rectangle(20, 0, 500, 500)));
        Step(p); Assert.Equal(504, p.Y);
    }
    [Fact]
    public void JumpThroughAndReturn()
    {
        var p = NewPet(); p.Y = 330; p.Vy = -800;
        Step(p, 26); Assert.True(p.Y < 204);
        Step(p); Assert.Equal(7, p.Platform);
        p.Jump(); Step(p, 20); Assert.True(p.Y < 204);
        Assert.Equal(0, p.Platform);
    }
    [Fact]
    public void WalkOff()
    {
        var p = NewPet(); Step(p); p.X = 490; Step(p);
        Assert.Equal(504, p.Y);
    }
    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void CeilingRoute(int side)
    {
        var p = NewPet(); p.Y = 504; p.Climb(side);
        bool across = false, down = false;
        for (int i = 0; i < 1100; i++)
        {
            Step(p, 1); across |= p.Path == Route.Across; down |= p.Path == Route.Down;
            Assert.InRange(p.Y, 0, 504); Assert.InRange(p.X, 0, 704);
        }
        Assert.True(across && down);
        Assert.Equal(Route.Free, p.Path);
        Assert.Equal(504, p.Y);
    }
    [Fact]
    public void GrabStopsRoute()
    {
        var p = NewPet(); p.Climb(1); Step(p); p.Grab();
        Assert.Equal(Route.Free, p.Path);
        double y = p.Y; Step(p); Assert.Equal(y, p.Y);
    }
    [Fact]
    public void NegativeAndOffsetScreens()
    {
        Landscape l = new() { Areas = [new(-1000, 200, 1000, 700), new(0, 0, 800, 900)] };
        Assert.Equal(-1000, l.Corridor(10, 500, 96).Left);
        Assert.Equal(0, l.Corridor(10, 20, 96).Left);
        Assert.Equal(-1000, l.Nearest(-400, 550).Left);
        Assert.Equal(800, l.Corridor(-90, 500, 96).Right);
    }
    [Fact]
    public void StackedScreens()
    {
        Landscape l = new() { Areas = [new(0, 0, 800, 900), new(0, -600, 800, 600)] };
        Assert.Equal(-600, l.Corridor(10, 10, 96).Top);
    }
    [Fact]
    public void MaximizedIsNotFullscreen()
    {
        Rectangle screen = new(-1920, 0, 1920, 1080);
        Assert.False(Landscape.Covers(new(-1920, 0, 1920, 1040), screen));
        Assert.True(Landscape.Covers(screen, screen));
    }
    [Fact]
    public void HoldingAtWindowTopNeverAttaches()
    {
        var p = NewPet(); p.Grab(); p.Y = 204; Step(p, 1);
        p.World.Windows[0] = new(7, new Rectangle(300, 300, 400, 200));
        Step(p, 1); Assert.Equal(200, p.X); Assert.Equal(0, p.Platform);
    }
    [Fact]
    public void TaskbarChange()
    {
        var p = new Pet { X = 100, Y = 504, Rest = true };
        p.Advance(.02, 0, 704, 0, 464, 96, 0, 0);
        Assert.Equal(464, p.Y);
        Step(p); Assert.Equal(504, p.Y);
    }
    [Fact]
    public void MonitorRemoval()
    {
        Landscape l = new() { Areas = [new(0, 0, 1920, 1040)] };
        var r = l.Corridor(-1200, 400, 96);
        Assert.Equal(0, Math.Clamp(-1200, r.Left, r.Right - 96));
    }
}
