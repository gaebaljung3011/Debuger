namespace Companion;

public readonly record struct Signal(Guid Id, string Status, Insect Kind)
{
    public static bool Parse(string line, out Signal result)
    {
        result = default;
        var fields = line.Split(' ');
        if (fields.Length != 3 || !Guid.TryParseExact(fields[0], "D", out var id) || id == Guid.Empty ||
           fields[1] is not ("active" or "checking" or "resolved" or "suspended" or "reopened") ||
           fields[2] is not ("0" or "1" or "2" or "3" or "5" or "6")) return false;
        result = new(id, fields[1], (Insect)(fields[2][0] - '0'));
        return true;
    }
}

public sealed class Issue(Guid id, Insect kind)
{
    public Guid Id { get; } = id;
    public Insect Kind { get; } = kind;
    public string Status = "active";
    public int DisplaySlot;
    public bool Captured, Consumed;
    public double Since;
}

public partial class Pet
{
    readonly Dictionary<Guid, Issue> issues = new();
    public IEnumerable<Issue> Issues => issues.Values;
    public Issue? Focus { get; private set; }
    public bool Developer { get; private set; }
    public int CodeMeals { get; private set; }
    public int Experience { get; private set; }
    public int Satiety { get; private set; } = 50;
    public int LimitBugs { get; set; } = 20;
    int seenIssues;
    public void Mode(bool developer)
    {
        CancelHunt();
        Developer = developer;
        seenIssues = 0;
        issues.Clear();
    }
    public void SignalLost()
    {
        foreach (var item in issues.Values)
            if (item.Status != "resolved") { item.Status = "suspended"; item.Since = Time; }
        if (Focus?.Status == "suspended") CancelHunt();
    }
    public void Receive(Signal s)
    {
        if (!Developer) return;
        if (!issues.TryGetValue(s.Id, out var issue))
        {
            if (s.Status is not ("active" or "reopened" or "checking") || issues.Count >= 50000) return;
            Stats.Errors++;
            issues[s.Id] = issue = new(s.Id, s.Kind);
            if (++seenIssues is 1 or 10 or 100) Voice.Say(seenIssues == 1 ? "first" : seenIssues == 10 ? "ten" : "hundred", Time);
        }
        if (issue.Kind != s.Kind) return;
        if (s.Status == "resolved" && issue.Status != "checking") return;
        if (s.Status == "reopened" && issue.Status == "resolved")
        {
            if (Focus == issue) CancelHunt();
            issue.Captured = false;
        }
        if (s.Status == "resolved") Stats.Resolved++;
        issue.Status = s.Status;
        issue.Since = Time;
        if (Focus != issue) return;
        if (s.Status == "suspended") CancelHunt();
        else if (s.Status == "resolved" && !issue.Captured)
        {
            originX = BugX; originY = BugY;
            Next(HuntPhase.Escape);
        }
        else if (s.Status != "resolved" && Phase is HuntPhase.Eat or HuntPhase.Attach or HuntPhase.Reel or HuntPhase.Escape) CancelHunt();
    }
    double nextPick, nextPrune;
    public void Prune()
    {
        if (Time < nextPrune) return;
        nextPrune = Time + 30;
        foreach (var pair in issues)
        {
            var row = pair.Value;
            if (row != Focus && Time - row.Since > 1300 &&
                (row.Status == "suspended" || row.Status == "resolved" && (!row.Captured || row.Consumed)))
                issues.Remove(pair.Key);
        }
    }
    void SelectIssue(double size)
    {
        if (Time < nextPick || !UseSilk || !Grounded) return;
        nextPick = Time + .2;
        Prune();
        Issue? choice = null;
        foreach (var issue in issues.Values)
        {
            if (issue.Status == "resolved" && issue.Captured && !issue.Consumed) { choice = issue; break; }
            if (issue.Status == "active" || issue.Status == "reopened")
            {
                if (!issue.Captured) choice ??= issue;
            }
        }
        if (choice != null && Feed(choice.Kind, size, false, true))
        {
            Focus = choice;
            if (choice.Status == "resolved") Retrieve(size, choice.DisplaySlot);
        }
    }
}
