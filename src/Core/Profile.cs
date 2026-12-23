using System.Text.Json;
using static System.Math;
namespace Companion;

public abstract class Versioned
{
    public int Version { get; set; } = 1;
}
public sealed class Preferences : Versioned
{
    public int Size { get; set; } = 96;
    public int Fps { get; set; } = 30;
    public double Pace { get; set; } = 1;
    public double Activity { get; set; } = 1;
    public double Speech { get; set; } = .4;
    public int Duration { get; set; } = 3;
    public bool Silk { get; set; } = true;
    public double Opacity { get; set; } = .65;
    public int WebLimit { get; set; } = 2;
    public bool AutoFeed { get; set; } = true;
    public int Interval { get; set; } = 55;
    public int Limit { get; set; } = 20;
    public bool Developer { get; set; }
    public bool Fullscreen { get; set; } = true;
    public bool Platforms { get; set; } = true;
    public bool ClickThrough { get; set; }
    public bool Sound { get; set; }
    public double Volume { get; set; } = .35;
    public void Normalize()
    {
        if (Size is not (48 or 64 or 96 or 128 or 192)) Size = 96;
        if (Fps != 60) Fps = 30;
        Pace = Clamp(Pace, .5, 2); Activity = Clamp(Activity, .5, 2);
        Speech = Clamp(Speech, 0, 1); Duration = Clamp(Duration, 2, 5);
        Opacity = Clamp(Opacity, .1, 1); WebLimit = Clamp(WebLimit, 1, 2);
        Interval = Clamp(Interval, 10, 300); Limit = Clamp(Limit, 1, 20);
        Volume = Clamp(Volume, 0, 1);
    }
}
public sealed class Life : Versioned
{
    public string Name { get; set; } = "까망이";
    public DateTimeOffset Created { get; set; } = DateTimeOffset.Now;
    public DateTimeOffset LastRun { get; set; } = DateTimeOffset.Now;
    public string Skin { get; set; } = "black-fluff";
    public string Accessory { get; set; } = "none";
    public int Experience { get; set; }
    public int Level => 1 + Experience / 100;
    public int Satiety { get; set; } = 50;
    public double Energy { get; set; } = 85;
    public double Happiness { get; set; } = 72;
    public double Bond { get; set; } = 25;
    public double Cleanliness { get; set; } = 90;
    public int Webs { get; set; }
    public Insect? Stored { get; set; }
}
public sealed class Statistics : Versioned
{
    public int Hunts { get; set; }
    public int Errors { get; set; }
    public int Resolved { get; set; }
    public int Interactions { get; set; }
    public int Meals { get; set; }
    public int CodeMeals { get; set; }
    public int Moths { get; set; }
    public int[] Species { get; set; } = new int[6];
}
public sealed class Awards : Versioned
{
    public HashSet<string> Unlocked { get; set; } = [];
}
public partial class Pet
{
    public double Pace { get; set; } = 1;
    public double ActivityRate { get; set; } = 1;
    public Life Profile { get; private set; } = new();
    public Statistics Stats { get; private set; } = new();
    public Awards Badges { get; private set; } = new();
    public int Level => 1 + Experience / 100;
    public void Restore(Life life, Statistics stats, Awards awards)
    {
        Profile = life; Stats = stats; Badges = awards;
        if (string.IsNullOrWhiteSpace(life.Name) || life.Name.Length > 16) life.Name = "까망이";
        if (life.Skin != "moon-fluff") life.Skin = "black-fluff";
        if (life.Accessory is not ("bow" or "crown")) life.Accessory = "none";
        Experience = Clamp(life.Experience, 0, 1000000000);
        Satiety = Clamp(life.Satiety, 0, 100);
        Energy = Meter(life.Energy); Bond = Meter(life.Bond);
        Happiness = Meter(life.Happiness); Cleanliness = Meter(life.Cleanliness);
        Stored = life.Stored is Insect k && Enum.IsDefined(k) ? k : null;
        webCount = Clamp(life.Webs, Stored.HasValue ? 1 : 0, WebLimit);
        if (stats.Species?.Length != 6) stats.Species = new int[6];
        Meals = Max(0, stats.Meals); CodeMeals = Max(0, stats.CodeMeals);
        Badges.Unlocked ??= [];
    }
    public void Snapshot()
    {
        Profile.LastRun = DateTimeOffset.Now;
        Profile.Experience = Experience; Profile.Satiety = Satiety;
        Profile.Energy = Energy; Profile.Bond = Bond;
        Profile.Happiness = Happiness; Profile.Cleanliness = Cleanliness;
        Profile.Webs = webCount; Profile.Stored = Stored;
        Stats.Meals = Meals; Stats.CodeMeals = CodeMeals;
    }
    void RecordHunt()
    {
        Stats.Hunts++;
        if (Kind == Insect.Moth) Stats.Moths++;
        else Stats.Species[(int)Kind]++;
        Badges.Unlocked.Add("첫 사냥");
        if (Kind == Insect.Gold) Badges.Unlocked.Add("황금빛 행운");
        if (Stats.Hunts >= 10) Badges.Unlocked.Add("노련한 사냥꾼");
    }
    void RecordInteraction()
    {
        Stats.Interactions++;
        if (Bond >= 60) Badges.Unlocked.Add("단짝 친구");
    }
}

public sealed class SaveStore(string directory)
{
    public bool ReadOnly { get; private set; }
    public string Notice { get; private set; } = "";
    static readonly JsonSerializerOptions json = new() { WriteIndented = true };
    T Load<T>(string file) where T : Versioned, new()
    {
        string path = Path.Combine(directory, file);
        foreach (string candidate in new[] { path, path + ".bak" })
        {
            if (!File.Exists(candidate)) continue;
            try
            {
                if (new FileInfo(candidate).Length > 1024 * 1024) throw new JsonException();
                var obj = JsonSerializer.Deserialize<T>(File.ReadAllBytes(candidate), json) ?? throw new JsonException();
                if (obj.Version != 1) { ReadOnly = true; Notice = "저장 버전이 달라 쓰기를 중지했습니다."; return new(); }
                return obj;
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                Notice = "손상된 저장 파일을 발견해 백업 또는 기본값을 사용합니다.";
                if (candidate == path)
                {
                    try { File.Copy(path, path + ".damaged-" + Guid.NewGuid().ToString("N")); }
                    catch (Exception err) when (err is IOException or UnauthorizedAccessException) { ReadOnly = true; }
                }
            }
        }
        return new();
    }
    public Preferences Read(Pet pet)
    {
        var options = Load<Preferences>("settings.json"); options.Normalize();
        pet.Restore(Load<Life>("pet.json"), Load<Statistics>("statistics.json"), Load<Awards>("achievements.json"));
        return options;
    }
    void Write<T>(string file, T item)
    {
        string path = Path.Combine(directory, file), temp = path + ".tmp";
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, item, json);
            stream.Flush(true);
        }
        if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
        else File.Move(temp, path);
    }
    public bool Save(Pet pet, Preferences options)
    {
        if (ReadOnly) return false;
        try
        {
            Directory.CreateDirectory(directory);
            pet.Snapshot();
            Write("statistics.json", pet.Stats); Write("achievements.json", pet.Badges);
            Write("pet.json", pet.Profile); Write("settings.json", options);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { Notice = "저장할 수 없습니다. 폴더 권한과 여유 공간을 확인해 주세요."; return false; }
    }
}
