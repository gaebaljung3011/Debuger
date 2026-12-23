using Companion;
using Xunit;
public class PhysicsTests
{
    static void Tick(Pet p, double dt = 1d / 60) => p.Advance(dt, 0, 700, 0, 600, 96, 300, 200);
    [Fact]
    public void FallingSettles()
    {
        var p = new Pet { Rest = true };
        Tick(p); Assert.True(p.Vy > 0);
        bool bounced = false;
        for (int i = 0; i < 300; i++) { Tick(p); bounced |= p.Vy < 0; }
        Assert.True(bounced);
        Assert.Equal(600, p.Y);
        Assert.Equal(0, p.Vy);
    }
    [Fact]
    public void LaunchReflects()
    {
        var p = new Pet { X = 695, Y = 100 };
        p.Grab(); p.Release(800, -250);
        Tick(p);
        Assert.True(p.Vx < 0 && p.Vy < 0);
    }
    [Fact]
    public void SleepGapBounded()
    {
        var p = new Pet();
        Tick(p, 3600);
        Assert.InRange(p.Y, 0, 10);
    }
    [Fact]
    public void RatesAgree()
    {
        var a = new Pet(); var b = new Pet();
        for (int i = 0; i < 14; i++) { Tick(a, 1d / 30); Tick(b); Tick(b); }
        Assert.Equal(a.Y, b.Y, 5);
    }
    [Fact]
    public void HeldOverridesDecision()
    {
        var p = new Pet { X = 125, Y = 244 };
        p.Grab();
        for (int i = 0; i < 500; i++) Tick(p);
        Assert.Equal(125, p.X); Assert.Equal(244, p.Y);
        p.Release(20, 0); Tick(p); Assert.Equal(0, p.Vx);
    }
    [Fact]
    public void JumpAndReturn()
    {
        var p = new Pet { Y = 600 };
        Tick(p); p.Jump();
        for (int i = 0; i < 22; i++) Tick(p);
        Assert.True(p.Y < 550);
        for (int i = 0; i < 130; i++) Tick(p);
        Assert.True(p.Grounded);
    }
    [Fact]
    public void PauseFreezes()
    {
        var p = new Pet { Paused = true };
        Tick(p); Assert.Equal(0, p.Time);
    }
    [Fact]
    public void RandomBounds()
    {
        var p = new Pet();
        var r = new Random(47);
        for (int i = 0; i < 20000; i++)
        {
            if (i % 193 == 0) { p.Grab(); p.Release(r.Next(-4000, 4000), r.Next(-4000, 4000)); }
            Tick(p, r.NextDouble() * .12);
            Assert.InRange(p.X, 0, 700); Assert.InRange(p.Y, 0, 600);
        }
    }
}
