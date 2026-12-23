using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using System.Text.Json;
using System.IO;
using Companion;
using Forms = System.Windows.Forms;
using Point = System.Drawing.Point;

partial class Desktop
{
    readonly DispatcherTimer timer = new();
    readonly Stopwatch clock = new();
    readonly Queue<(Point pt, double time)> samples = new();
    Point press;
    double offsetX, offsetY, lastFrame, rate = 1, fps;
    bool dragging;
    readonly int[] sizes = [48, 64, 96, 128, 192];
    double Now => clock.Elapsed.TotalSeconds;

    void Limit()
    {
        var b = BoundsForMotion;
        pet.X = Math.Clamp(pet.X, b.Left, b.Right - size);
        pet.Y = Math.Clamp(pet.Y, b.Top, b.Bottom - size);
    }
    void ResizePet(int value)
    {
        pet.X += (size - value) * .5;
        pet.Y += size - value;
        size = value;
        Limit();
        Place();
    }
    void Reset()
    {
        pet.Grab(); pet.Release(0, 0);
        pet.X = Area.Left + (Area.Width - size) * .5;
        pet.Y = Area.Top + (Area.Height - size) * .5;
        pet.Paused = false;
        Place();
    }
    void Sample()
    {
        var m = Forms.Cursor.Position;
        double now = Now;
        while (samples.Count > 0 && now - samples.Peek().time > .105) samples.Dequeue();
        samples.Enqueue((m, now));
        if (Math.Abs(m.X - press.X) + Math.Abs(m.Y - press.Y) > 4) dragging = true;
        if (!dragging) return;
        pet.X = m.X - offsetX;
        pet.Y = m.Y - offsetY;
        Limit();
        Place();
    }
    void FinishDrag(bool cancel)
    {
        if (!pet.Held) return;
        Sample();
        var first = samples.Peek();
        var m = Forms.Cursor.Position;
        double t = Math.Max(.025, Now - first.time);
        if (cancel || !dragging) pet.Release(0, 0);
        else pet.Release((m.X - first.pt.X) / t, (m.Y - first.pt.Y) / t);
        if (dragging && !cancel && pet.Vx == 0 && pet.Vy == 0)
        {
            if (pet.X <= Area.Left + 2 && BoundsForMotion.Left == Area.Left) pet.Climb(-1);
            else if (pet.X + size >= Area.Right - 2 && BoundsForMotion.Right == Area.Right) pet.Climb(1);
        }
        if (!dragging && !cancel) pet.Stroke();
        ReleaseMouseCapture();
    }
    void SetupMenu(Forms.ContextMenuStrip menu)
    {
        InitSpeech();
        InitSilk();
        InitConnection();
        menu.Items.Add("상세 설정", null, (_, _) => OpenPanel(1));
        menu.Items.Add("돌봄 · 놀이", null, (_, _) => OpenPanel(3));
        var pause = menu.Items.Add("일시정지", null, (_, _) => pet.Paused = !pet.Paused);
        var hide = menu.Items.Add("숨기기", null, (_, _) => { manualHidden = !manualHidden; UpdateVisibility(); });
        menu.Opening += (_, _) =>
        {
            pause.Text = pet.Paused ? "계속하기" : "일시정지";
            hide.Text = manualHidden ? "보이기" : "숨기기";
        };
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("종료", null, (_, _) => Close());
        MouseRightButtonUp += (_, _) => menu.Show(Forms.Cursor.Position);
        tray.DoubleClick += (_, _) => { manualHidden = false; UpdateVisibility(); pet.Paused = false; };
        tray.MouseUp += (_, e) => { if (e.Button == Forms.MouseButtons.Left) { manualHidden = false; UpdateVisibility(); } };
    }
    partial void Start()
    {
        if (timer.IsEnabled) return;
        pet.Rules = JsonSerializer.Deserialize<Physics>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "assets/physics.json")))!;
        MouseLeftButtonDown += (_, _) =>
        {
            if (pet.Paused || !CaptureMouse()) return;
            press = Forms.Cursor.Position;
            offsetX = press.X - pet.X; offsetY = press.Y - pet.Y;
            dragging = false;
            samples.Clear();
            pet.Grab();
            Sample();
        };
        MouseMove += (_, _) => { if (pet.Held) Sample(); else Rub(); };
        MouseLeftButtonUp += (_, _) => FinishDrag(false);
        LostMouseCapture += (_, _) => FinishDrag(true);
        ReadScreens();
        bool review = Environment.GetCommandLineArgs().Contains("--review");
        timer.Interval = TimeSpan.FromMilliseconds(30);
        timer.Tick += (_, _) =>
        {
            double now = Now, dt = now - lastFrame;
            lastFrame = now;
            if (now >= nextVisibility)
            {
                nextVisibility = now + .25;
                ReadScreens();
                if (!review) UpdateVisibility();
            }
            SessionTick();
            if (!IsVisible) return;
            RefreshWorld(now);
            if (dt > 0) fps += (1 / dt - fps) * .12;
            Limit();
            var b = BoundsForMotion;
            var m = Forms.Cursor.Position;
            if (m != lastPointer) { lastPointer = m; pointerMoved = now; }
            pet.Advance(dt * rate, b.Left, b.Right - size, b.Top, b.Bottom - size, size, m.X, m.Y);
            Limit();
            if (!BoundsMatch()) Place();
            if (!pet.Paused) portrait.InvalidateVisual();
            RenderSilk();
            RenderIssues();
            RenderSpeech();
            if (review) ReviewFrame();
        };
        Closed += (_, _) => timer.Stop();
        clock.Start();
        timer.Start();
        if (Environment.GetCommandLineArgs().Contains("--care-review")) ReviewCare();
        if (Environment.GetCommandLineArgs().Contains("--code-review")) CheckCode();
        else if (Environment.GetCommandLineArgs().Contains("--developer")) prefs.Developer = true;
        if (Environment.GetCommandLineArgs().Contains("--hunt-review")) CheckHunt();
        if (Environment.GetCommandLineArgs().Contains("--surface-review")) CheckSurfaces();
        if (Environment.GetCommandLineArgs().Contains("--panel-review")) PanelReview();
        if (Environment.GetCommandLineArgs().Contains("--soak-review")) SoakReview();
    }
    bool BoundsMatch()
    {
        var origin = PointToScreen(new System.Windows.Point());
        return origin.X == Math.Round(pet.X) && origin.Y == Math.Round(pet.Y) &&
            Math.Abs(ActualWidth * System.Windows.Media.VisualTreeHelper.GetDpi(this).DpiScaleX - size) < .6;
    }
}
