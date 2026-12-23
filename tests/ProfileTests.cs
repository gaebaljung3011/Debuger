using Companion;
using Xunit;
public class ProfileTests
{
    readonly string root = Path.Combine(Path.GetTempPath(), "Debugger.ProfileTests", Guid.NewGuid().ToString("N"));
    [Fact]
    public void RoundTrip()
    {
        var storage = new SaveStore(root);
        var p = new Pet(); p.Profile.Name = "달님"; p.Profile.Accessory = "bow"; p.Profile.Skin = "moon-fluff"; p.Stroke();
        p.BuildWeb(); p.Badges.Unlocked.Add("테스트");
        Assert.True(storage.Save(p, new() { Size = 192, ClickThrough = true }));
        var copy = new Pet(); var opts = storage.Read(copy);
        Assert.Equal("달님", copy.Profile.Name); Assert.Equal("bow", copy.Profile.Accessory);
        Assert.Equal("moon-fluff", copy.Profile.Skin); Assert.Equal(192, opts.Size); Assert.True(opts.ClickThrough);
        Assert.Equal(1, copy.Stats.Interactions); Assert.Equal(p.Bond, copy.Bond);
        Assert.Equal(1, copy.Webs); Assert.Contains("테스트", copy.Badges.Unlocked);
        Assert.Equal(4, Directory.GetFiles(root, "*.json").Length);
    }
    [Fact]
    public void CorruptDataUsesBackup()
    {
        var storage = new SaveStore(root);
        var p = new Pet(); p.Profile.Name = "백업";
        storage.Save(p, new()); p.Profile.Name = "현재"; storage.Save(p, new());
        File.WriteAllText(Path.Combine(root, "pet.json"), "bad");
        var copy = new Pet(); storage.Read(copy);
        Assert.Equal("백업", copy.Profile.Name);
        Assert.Single(Directory.GetFiles(root, "*.damaged-*"));
    }
    [Fact]
    public void FutureVersionsAreNotOverwritten()
    {
        var storage = new SaveStore(root);
        Directory.CreateDirectory(root);
        var file = Path.Combine(root, "settings.json");
        File.WriteAllText(file, "{\"Version\":99}");
        storage.Read(new());
        Assert.False(storage.Save(new(), new())); Assert.Contains("99", File.ReadAllText(file));
    }
    [Fact]
    public void InvalidValuesClamped()
    {
        var p = new Pet();
        p.Restore(new() { Experience = -5, Name = null!, Stored = (Insect)99, Energy = -40 }, new() { Species = [] }, new());
        Assert.Equal(1, p.Level); Assert.Equal("까망이", p.Profile.Name); Assert.Null(p.Stored);
        Assert.Equal(0, p.Energy); Assert.Equal(6, p.Stats.Species.Length);
        var prefs = new Preferences { Size = -500, Fps = 800, Pace = 0 }; prefs.Normalize();
        Assert.Equal(96, prefs.Size); Assert.Equal(30, prefs.Fps); Assert.Equal(.5, prefs.Pace);
    }
    [Fact]
    public void GrowthAndSpecies()
    {
        var p = new Pet { Rest = true, AutoFeed = false };
        p.Restore(new() { Experience = 98 }, new(), new());
        p.World.Areas = [new(0, 0, 800, 600)];
        p.Feed(Insect.Gold, 96);
        for (int i = 0; i < 220; i++) p.Advance(1d / 30, 0, 704, 0, 504, 96, 100, 100);
        Assert.Equal(2, p.Level); Assert.Equal(1, p.Stats.Hunts); Assert.Equal(1, p.Stats.Species[4]);
        Assert.Contains("황금빛 행운", p.Badges.Unlocked);
    }
}
