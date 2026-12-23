using Companion;
using Xunit;

public class EnduranceTests
{
    [Fact]
    public void SimulateOneDayAcrossOffsetScreens()
    {
        var p = new Pet();
        p.World.Areas = [new(-3840, -540, 3840, 2160), new(0, 0, 2560, 1440)];
        for (int hour = 0; hour < 24; hour++)
        {
            int size = hour % 2 == 0 ? 192 : 48;
            var screen = p.World.Areas[hour % 2];
            p.Grab(); p.X = screen.Left + 500; p.Y = screen.Top + 300; p.Release(200, -50);
            for (int tick = 0; tick < 36000; tick++)
            {
                p.Advance(.1, screen.Left, screen.Right - size, screen.Top, screen.Bottom - size, size, screen.Left + 600, 500);
                Assert.True(double.IsFinite(p.X + p.Y + p.Vx + p.Vy + p.Angle));
                Assert.True(p.Satiety is >= 0 and <= 100 && p.Energy is >= 0 and <= 100);
            }
        }
        Assert.InRange(p.Time, 86399.99, 86400.01);
        Assert.True(p.Meals > 0);
        Assert.Equal(p.Stats.Hunts, p.Stats.Species.Sum());
    }
}
