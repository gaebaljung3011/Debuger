using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using Companion;

partial class Desktop
{
    readonly SaveStore store = new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Debugger.Companion"));
    Preferences prefs = new();
    Pet? original;
    Pet LivePet => original ?? pet;
    int originalSize;
    double originalRate;
    double nextWrite = 30;

    MediaPlayer? player;
    int lastCount;
    static readonly bool ReviewMode = Environment.GetCommandLineArgs().Any(a => a is "--review" or "--care-review" or "--surface-review" or "--hunt-review" or "--code-review" or "--panel-review" or "--soak-review");
    static Skin ReadSkin(string id) => JsonSerializer.Deserialize<Skin>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "assets/spiders", id, "skin.json")))!;
    void ApplyLook()
    {
        skin = ReadSkin(pet.Profile.Skin);
        portrait = new Portrait(new Fluff(skin), pet);
        Content = portrait;
        Title = "Debugger · " + pet.Profile.Name;
        tray.Text = Title;
    }
    void ApplyOptions()
    {
        prefs.Normalize();
        if (size != prefs.Size) ResizePet(prefs.Size);
        pet.Pace = prefs.Pace; pet.ActivityRate = prefs.Activity;
        pet.Voice.Chance = prefs.Speech; pet.Voice.Duration = prefs.Duration;
        if (prefs.Speech == 0) pet.Voice.Dismiss();
        pet.SetWebLimit(prefs.WebLimit);
        if (pet.UseSilk != prefs.Silk) pet.EnableSilk(prefs.Silk);
        opacity = prefs.Opacity;
        pet.AutoFeed = prefs.AutoFeed;
        if (pet.Interval != prefs.Interval) pet.SetInterval(prefs.Interval);
        pet.LimitBugs = prefs.Limit;
        autoHide = prefs.Fullscreen; platforms = prefs.Platforms;
        if (pet.Developer != prefs.Developer) SetDeveloper(prefs.Developer);
        int style = GetWindowLong(handle, -20);
        SetWindowLong(handle, -20, prefs.ClickThrough ? style | 32 : style & ~32);
        ApplyLook();
    }
    void Sync()
    {
        if (original != null) return;
        prefs.Size = size; prefs.Pace = pet.Pace; prefs.Activity = pet.ActivityRate;
        prefs.Speech = pet.Voice.Chance; prefs.Duration = (int)pet.Voice.Duration;
        prefs.WebLimit = pet.WebLimit; prefs.Silk = pet.UseSilk; prefs.Opacity = opacity;
        prefs.AutoFeed = pet.AutoFeed; prefs.Interval = (int)pet.Interval; prefs.Limit = pet.LimitBugs;
        prefs.Fullscreen = autoHide; prefs.Platforms = platforms; prefs.Developer = pet.Developer;
    }
    void Persist()
    {
        if (ReviewMode) return;
        Sync();
        store.Save(LivePet, prefs);
    }
    void SessionTick()
    {
        if (Now >= nextWrite) { nextWrite = Now + 30; Persist(); }
        int count = pet.Meals + pet.CodeMeals + pet.Stats.Interactions;
        if (count > lastCount && prefs.Sound) Chirp();
        lastCount = count;
    }
    void Chirp()
    {
        if (player == null)
        {
            player = new();
            player.Open(new Uri(Path.Combine(AppContext.BaseDirectory, "assets/sounds/chirp.wav")));
        }
        player.Volume = prefs.Volume;
        player.Position = TimeSpan.Zero; player.Play();
    }

    // 촬영 중 실제 펫은 정지한다. 진단 수신은 계속 실제 펫으로 보낸다.
    void Film(bool on)
    {
        if (on == (original != null)) return;
        if (on)
        {
            Sync(); original = pet; originalSize = size; originalRate = rate;
            pet = new Pet { X = original.X, Y = original.Y, Rules = original.Rules, AutoFeed = false, Rest = true };
            pet.World.Areas = original.World.Areas;
            pet.Profile.Name = original.Profile.Name;
            pet.Profile.Skin = original.Profile.Skin; pet.Profile.Accessory = original.Profile.Accessory;
            pet.Voice.Lines = original.Voice.Lines;
        }
        else
        {
            pet = original!; original = null; size = originalSize; rate = originalRate;
            platforms = prefs.Platforms; autoHide = prefs.Fullscreen; opacity = prefs.Opacity;

            ReadScreens(); Limit(); Place();
        }
        visible.Clear(); nextWeb = refresh = nextScan = 0;
        lastCount = pet.Meals + pet.CodeMeals + pet.Stats.Interactions;
        HideSilk(); Conceal(bugs); Conceal(bubble); ApplyLook();
    }
    void Simulate(int count)
    {
        if (original == null) return;
        pet.Mode(true); pet.CancelRoute();
        for (int i = 0; i < count; i++) pet.Receive(new(Guid.NewGuid(), "active", (Insect)(i % 4)));
    }
    void SolveMocks()
    {
        if (original == null) return;
        foreach (var item in pet.Issues.ToArray())
        {
            if (item.Status != "active") continue;
            pet.Receive(new(item.Id, "checking", item.Kind));
            pet.Receive(new(item.Id, "resolved", item.Kind));
        }
    }

    const string runKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string runName = "Debugger.Companion";
    static string StartupCommand => "\"" + Environment.ProcessPath + "\"";
    static bool StartsWithWindows()
    {
        using var key = Registry.CurrentUser.OpenSubKey(runKey);
        return key?.GetValue(runName) as string == StartupCommand;
    }
    static void SetStartup(bool on)
    {
        if (ReviewMode || on == StartsWithWindows()) return;
        using var key = Registry.CurrentUser.CreateSubKey(runKey);
        if (on) key.SetValue(runName, StartupCommand);
        else if (key.GetValue(runName) as string == StartupCommand) key.DeleteValue(runName, false);
    }
}
