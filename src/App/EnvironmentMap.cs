using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using Companion;
using Forms = System.Windows.Forms;

partial class Desktop
{
    [StructLayout(LayoutKind.Sequential)]
    struct Box
    {
        public int Left, Top, Right, Bottom;
        public readonly Rectangle Rect => Rectangle.FromLTRB(Left, Top, Right, Bottom);
    }
    delegate bool Visitor(nint hwnd, nint state);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visitor visit, nint state);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint h, out Box rect);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(nint h, StringBuilder name, int count);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h, int attr, out Box rect, int length);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h, int attr, out int value, int length);

    readonly StringBuilder className = new(128);
    bool manualHidden, autoHide = true, platforms = true;
    double nextScan, nextVisibility;
    Rectangle Area => pet.World.Nearest(pet.X + size * .5, pet.Y + size * .5);
    Rectangle BoundsForMotion => pet.Path == Route.Free && !pet.Hanging ? pet.World.Corridor(pet.X, pet.Y, size) : Area;

    bool ReadWindow(nint h, out Rectangle rect)
    {
        rect = default;
        if (h == 0 || h == handle || !IsWindowVisible(h) || IsIconic(h)) return false;
        int flags = GetWindowLong(h, -20);
        if ((flags & 0x80) != 0 || ((flags & 0x80020) == 0x80020)) return false;
        if (DwmGetWindowAttribute(h, 14, out int hidden, 4) == 0 && hidden != 0) return false;
        if (DwmGetWindowAttribute(h, 9, out Box box, 16) != 0 && !GetWindowRect(h, out box)) return false;
        rect = box.Rect;
        if (rect.Width < 40 || rect.Height < 20) return false;
        GetClassName(h, className, className.Capacity);
        return className.ToString() is not ("Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "#32768");
    }
    bool AddWindow(nint h, nint state)
    {
        if (ReadWindow(h, out var r)) pet.World.Windows.Add(new(h, r));
        return true;
    }
    bool ShouldHide()
    {
        if (manualHidden) return true;
        if (!autoHide || pet.Held) return false;
        var screen = Forms.Screen.FromPoint(new((int)pet.X + size / 2, (int)pet.Y + size / 2));
        return ReadWindow(GetForegroundWindow(), out var r) && Landscape.Covers(r, screen.Bounds);
    }
    void UpdateVisibility()
    {
        bool hidden = ShouldHide();
        if (hidden && IsVisible) Hide();
        if (!hidden && !IsVisible) Show();
        var period = TimeSpan.FromMilliseconds(hidden ? 250 : FrameInterval());
        if (timer.Interval != period) timer.Interval = period;
    }
    void RefreshWorld(double now)
    {
        if (now >= nextScan || pet.Platform != 0)
        {
            nextScan = now + (Quiet ? .4 : .12);
            pet.World.Windows.Clear();
            if (platforms) EnumWindows(AddWindow, 0);
            pet.Follow(size);
        }
    }
    void ReadScreens()
    {
        var areas = Forms.Screen.AllScreens.Select(s => s.WorkingArea).Where(r => r.Width >= size && r.Height >= size).ToArray();
        if (areas.Length > 0) pet.World.Areas = areas;
    }
    void NextMonitor()
    {
        var areas = pet.World.Areas;
        var dest = areas[(Array.IndexOf(areas, Area) + 1) % areas.Length];
        pet.Grab(); pet.Release(0, 0);
        pet.X = dest.Left + (dest.Width - size) / 2;
        pet.Y = dest.Top + (dest.Height - size) / 2;
        Place();

    }
}
