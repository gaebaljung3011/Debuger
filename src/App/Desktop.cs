using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.IO;
using System.Text.Json;
using Forms = System.Windows.Forms;
using Companion;

partial class Desktop : Window
{
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, int flags);
    Pet pet = new();
    Portrait portrait;
    readonly Forms.NotifyIcon tray;
    IntPtr handle;
    int size;
    Skin skin = JsonSerializer.Deserialize<Skin>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "assets/spiders/black-fluff/skin.json")))!;

    [STAThread]
    static void Main()
    {
        bool reviewing = ReviewMode;
        using var mutex = new Mutex(true, @"Local\Debugger.BlackFluff" + (reviewing ? ".Review" : ""), out bool first);
        if (first) new Application().Run(new Desktop());
    }

    Desktop()
    {
        if (!ReviewMode) prefs = store.Read(pet);
        Title = "Debugger · " + skin.Name;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowActivated = ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        Content = portrait = new Portrait(new Fluff(skin), pet);
        Width = Height = size = skin.Size;
        var menu = new Forms.ContextMenuStrip();

        tray = new() { Text = Title, Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!), ContextMenuStrip = menu, Visible = true };
        SetupMenu(menu);
        Closing += (_, _) => { Persist(); panel?.Close(); player?.Close(); };
        Closed += (_, _) => { var icon = tray.Icon; tray.Dispose(); icon?.Dispose(); menu.Dispose(); };
        SourceInitialized += (_, _) =>
        {
            handle = new WindowInteropHelper(this).Handle;
            SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x08000080);
        };
        Loaded += (_, _) =>
        {
            if (timer.IsEnabled) return;
            var b = Forms.Screen.PrimaryScreen!.WorkingArea;
            pet.X = b.Left + b.Width * .6; pet.Y = b.Bottom - size;
            Place();
            Start();
            if (!ReviewMode) { ApplyOptions(); lastCount = pet.Meals + pet.CodeMeals + pet.Stats.Interactions; }
        };
    }
    void Place() => SetWindowPos(handle, new(-1), (int)Math.Round(pet.X), (int)Math.Round(pet.Y), size, size, 0x10);
    partial void Start();
}
