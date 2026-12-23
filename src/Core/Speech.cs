namespace Companion;

public sealed class Speech
{
    public Dictionary<string, string[]> Lines { get; set; } = new();
    public double Chance { get; set; } = .4;
    public double Duration { get; set; } = 3;
    public double End { get; private set; }
    public string Text { get; private set; } = "";
    double next;
    readonly Dictionary<string, int> previous = new();
    public void Dismiss() => End = 0;
    public bool Say(string key, double now, bool preview = false)
    {
        if (Chance <= 0 || !Lines.TryGetValue(key, out var lines) || lines.Length == 0) return false;
        if (!preview && (now < next || Random.Shared.NextDouble() >= Chance)) return false;
        int index = Random.Shared.Next(lines.Length);
        if (previous.TryGetValue(key, out int last) && last == index) index = (last + 1) % lines.Length;
        previous[key] = index;
        Text = lines[index]; End = now + Duration;
        next = End + 5 / Chance;
        return true;
    }
}
