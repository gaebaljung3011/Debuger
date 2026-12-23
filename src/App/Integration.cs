using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Windows;
using System.Windows.Media;
using Companion;


partial class Desktop
{
    CancellationTokenSource? lifetime;
    bool connected { get => LivePet.Connected; set => LivePet.Connected = value; }
    Layer? bugs;
    readonly List<Issue> visible = [];
    double refresh;
    bool codeReview;
    bool? runtimeEnabled;
    CancellationTokenSource? reviewConnection;
    int updates;
    void InitConnection()
    {
        IsVisibleChanged += (_, _) => { if (!IsVisible) Conceal(bugs); };
        Closed += (_, _) => { lifetime?.Cancel(); bugs?.Close(); };
    }
    void SetDeveloper(bool value)
    {
        lifetime?.Cancel(); lifetime?.Dispose(); lifetime = null; connected = false; runtimeEnabled = null;
        pet.Mode(value);
        Conceal(bugs); visible.Clear();
        if (!value) return;
        var source = lifetime = new();
        _ = Listen(source.Token);
    }
    void Record(string message)
    {
        if (codeReview) File.AppendAllText("code-review.txt", message + Environment.NewLine);
    }
    async Task Listen(CancellationToken stop)
    {
        // 한 번에 하나의 로컬 확장 호스트만 허용한다. 최대 80바이트의 ASCII 행만 처리한다.
        while (!stop.IsCancellationRequested)
        {
            try
            {
                using var pipe = new NamedPipeServerStream(codeReview ? "Debugger.Companion.6.Review" : "Debugger.Companion.6", PipeDirection.InOut, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(stop);
                var buffer = new byte[4096];
                var line = new StringBuilder(80);
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
                if (codeReview) reviewConnection = timeout;
                while (!stop.IsCancellationRequested)
                {
                    timeout.CancelAfter(8000);
                    int count = await pipe.ReadAsync(buffer, timeout.Token);
                    if (count == 0) break;
                    stop.ThrowIfCancellationRequested();
                    for (int j = 0; j < count; j++)
                    {
                        byte b = buffer[j];
                        if (b != 10)
                        {
                            if (b < 32 || b > 126 || line.Length >= 80) throw new InvalidDataException();
                            line.Append((char)b); continue;
                        }
                        string text = line.ToString(); line.Clear();
                        if (!connected)
                        {
                            if (text != "hello6") throw new InvalidDataException();
                            await pipe.WriteAsync("M"u8.ToArray(), timeout.Token);
                            stop.ThrowIfCancellationRequested();
                            runtimeEnabled = null;
                            connected = true; Record("connected");
                        }
                        else if (text is "runtimeOn" or "runtimeOff") runtimeEnabled = text == "runtimeOn";
                        else if (text != "ping")
                        {
                            if (!Signal.Parse(text, out var signal)) throw new InvalidDataException();
                            LivePet.Receive(signal); updates++;
                            Record(signal.Status + " " + signal.Kind);
                        }
                    }
                    await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
                }
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or OperationCanceledException or UnauthorizedAccessException) { Record(ex.GetType().Name); }
            if (stop.IsCancellationRequested) return;
            reviewConnection = null;
            connected = false; LivePet.SignalLost(); Record("disconnected");
            await Task.Delay(400);
        }
    }
    void DrawBugs(DrawingContext d)
    {
        var area = Area;
        for (int i = 0; i < visible.Count; i++)
        {
            var issue = visible[i];
            var at = new Point(area.Left + 68 + 40 * (i % 5), area.Top + 68 + 40 * (i / 5));
            if (issue.Status == "checking") d.PushOpacity(.55);
            if (issue.Captured) SilkArt.Cocoon(d, at, 1);
            else
            {
                at.Y += 3 * Math.Sin(pet.Time * 5 + i);
                double scale = .74 + .26 * Math.Clamp((pet.Time - issue.Since) / 120, 0, 1);
                d.PushTransform(new ScaleTransform(scale, scale, at.X, at.Y));
                SilkArt.Bug(d, at, issue.Kind, pet.Time);
                d.Pop();
            }
            if (issue.Status == "checking") d.Pop();
        }
    }
    void RenderIssues()
    {
        if (!pet.Developer || !pet.UseSilk) { Conceal(bugs); return; }
        if (Now < refresh && pet.Phase != HuntPhase.Attach) return;
        refresh = Now + .1;
        visible.Clear();
        int limit = pet.LimitBugs - (pet.Focus != null ? 1 : 0);
        foreach (var issue in pet.Issues)
        {
            if (visible.Count >= limit) break;
            if (issue == pet.Focus || issue.Status == "suspended") continue;
            if (issue.Status == "resolved" && (!issue.Captured || issue.Consumed)) continue;
            issue.DisplaySlot = visible.Count;
            visible.Add(issue);
        }
        if (visible.Count == 0) Conceal(bugs);
        else (bugs ??= new(DrawBugs)).Draw(Area.Left + 44, Area.Top + 44, 208, 168);
    }
    void CheckCode()
    {
        codeReview = true; autoHide = false; pet.Rest = true;
        File.WriteAllText("code-review.txt", "start\n");
        SetDeveloper(true);
        bool captured = false;
        timer.Tick += (_, _) =>
        {
            if (!captured && pet.Issues.Any(i => i.Captured)) { captured = true; Record("captured"); reviewConnection?.Cancel(); }
            if (pet.CodeMeals > 0 || Now > 65)
            {
                Record($"meals={pet.CodeMeals} xp={pet.Experience} events={updates}");
                if (pet.CodeMeals != 1) Environment.ExitCode = 1;
                Close();
            }
        };
    }
}
