using Companion;
using Xunit;
public class MotionTests
{
    [Fact]
    public void LooksAndBlinks()
    {
        var p = new Pet();
        bool blinked = false;
        for (int i = 0; i < 55; i++)
        {
            p.Advance(1d / 30, 0, 500, 0, 0, 96, 250, 48);
            blinked |= p.Eyes < .3;
        }
        Assert.True(blinked);
        Assert.True(p.LookX > .9);
    }
}

