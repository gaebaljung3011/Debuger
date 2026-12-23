using System.Drawing;
using static System.Math;
namespace Companion;

public readonly record struct Ledge(nint Id, Rectangle Bounds, bool Walkable = true);
public enum Route { Free, Approach, Up, Across, Down }

public sealed class Landscape
{
    public Rectangle[] Areas { get; set; } = [];
    // 위에서 아래 순서. 앞 창에 가려진 부분에는 착지하지 않는다.
    public List<Ledge> Windows { get; } = [];
    public Rectangle Nearest(double x, double y)
    {
        Rectangle best = default;
        double min = double.MaxValue;
        foreach (var r in Areas)
        {
            double dx = x - Clamp(x, r.Left, r.Right), dy = y - Clamp(y, r.Top, r.Bottom);
            if (dx * dx + dy * dy < min) { min = dx * dx + dy * dy; best = r; }
        }
        return best;
    }
    public Rectangle Corridor(double x, double y, int size)
    {
        var r = Nearest(x + size * .5, y + size * .5);
        int l = r.Left, t = r.Top, b = r.Bottom, h = r.Right;
        foreach (var a in Areas)
        {
            if (y >= Max(a.Top, r.Top) && y + size <= Min(a.Bottom, r.Bottom))
            {
                if (a.Right == r.Left) l = a.Left;
                if (a.Left == r.Right) h = a.Right;
            }
            if (x >= Max(a.Left, r.Left) && x + size <= Min(a.Right, r.Right))
            {
                if (a.Bottom == r.Top) t = a.Top;
                if (a.Top == r.Bottom) b = a.Bottom;
            }
        }
        return Rectangle.FromLTRB(l, t, h, b);
    }
    public static bool Covers(Rectangle window, Rectangle monitor) =>
        window.Left <= monitor.Left + 1 && window.Top <= monitor.Top + 1 &&
        window.Right >= monitor.Right - 1 && window.Bottom >= monitor.Bottom - 1;
    public bool Supports(Ledge w, double center)
    {
        if (!w.Walkable || center < w.Bounds.Left || center >= w.Bounds.Right) return false;
        foreach (var front in Windows)
        {
            if (front.Id == w.Id) return true;
            if (front.Bounds.Contains((int)Floor(center), w.Bounds.Top)) return false;
        }
        return false;
    }
}

public partial class Pet
{
    public Landscape World { get; } = new();
    Ledge support;
    public nint Platform => support.Id;
    public Route Path { get; private set; }
    public double Angle { get; private set; }
    int side;

    public void CancelRoute()
    {
        InterruptCare();
        LetGo();
        if (Phase != HuntPhase.Idle) CancelHunt();
        Path = Route.Free;
        support = default;
        target = 0;
    }
    public void Climb(int direction)
    {
        if (Held || Paused) return;
        CancelRoute();
        side = direction < 0 ? -1 : 1;
        Path = Route.Approach;
        Vx = Vy = windup = thrown = 0;
    }
    public void Follow(int size)
    {
        if (Platform == 0 || Paused || Held) return;
        foreach (var w in World.Windows)
        {
            if (w.Id != Platform) continue;
            double x = X + w.Bounds.Left - support.Bounds.Left;
            if (!World.Supports(w, x + size * .5)) break;
            X = x; Y = w.Bounds.Top - size; support = w;
            return;
        }
        support = default;
    }
    double FloorAt(double floor, double top, double size)
    {
        support = default;
        foreach (var w in World.Windows)
        {
            double y = w.Bounds.Top - size;
            if (y >= top && y >= Y - .001 && y < floor && World.Supports(w, X + size * .5))
            {
                floor = y;
                support = w;
            }
        }
        if (Y < floor - .001 || Vy < 0) support = default;
        return floor;
    }
    void Crawl(double dt, double left, double right, double top, double floor, double size)
    {
        double distance = dt * Pace * Max(120, size * 1.7);
        double edge = side < 0 ? left : right;
        Air = Max(0, Air - dt * 7);
        Grounded = false;
        if (Path == Route.Approach)
        {
            X += Clamp(edge - X, -distance, distance);
            if (Y < floor)
            {
                Vy = Min(1850, Vy + Rules.Gravity * dt);
                Y = Min(floor, Y + Vy * dt);
            }
            if (Abs(edge - X) < .01) { Path = Route.Up; Vy = 0; }
        }
        else if (Path == Route.Up)
        {
            X = edge;
            Y = Max(top, Y - distance);
            if (Y == top) Path = Route.Across;
        }
        else if (Path == Route.Across)
        {
            Y = top;
            X = Clamp(X - side * distance, left, right);
            if (X == (side < 0 ? right : left)) Path = Route.Down;
        }
        else
        {
            X = side < 0 ? right : left;
            Y = Min(floor, Y + distance);
            if (Y == floor) { CancelRoute(); decision = 1; }
        }
    }
}




