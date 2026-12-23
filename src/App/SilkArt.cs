using System.Windows;
using System.Windows.Media;
using Companion;
using static System.Math;

static class SilkArt
{
    static readonly Brush dark = Brushes.MidnightBlue;
    static readonly Pen edge = new(dark, 1.6);
    static readonly Pen thread = new(Brushes.AliceBlue, 1.35);
    static readonly Pen shade = new(new SolidColorBrush(Color.FromArgb(112, 40, 53, 96)), 3);
    static readonly Pen strand = new(Brushes.LightSlateGray, .95);
    static void Arc(DrawingContext d, Point a, Point mid, Point b)
    {
        var g = new StreamGeometry();
        using (var c = g.Open()) { c.BeginFigure(a, false, false); c.QuadraticBezierTo(mid, b, true, false); }
        d.DrawGeometry(null, shade, g);
        d.DrawGeometry(null, thread, g);
    }
    public static void Line(DrawingContext d, Point a, Point b, double time, bool pulling = false)
    {
        Vector delta = b - a;
        double length = delta.Length;
        if (length < 3) return;
        // 당기는 줄의 끝은 입보다 먹이 쪽에 둔다. 짧아져도 곡선이 양 끝을 넘어가지 않는다.
        if (pulling) a += delta * (Min(2, length * .25) / length);
        Point mid = a + (b - a) * .5;
        if (!pulling)
        {
            mid.X += Sin(time * 6) * Min(3, Abs(delta.X) * .2);
            mid.Y += Min(15, Min(Abs(delta.X) * .09, Abs(delta.Y) * .2));
        }
        Arc(d, a, mid, b);
    }
    public static void Web(DrawingContext d, bool right, double time, double opacity, bool stored)
    {
        if (right) d.PushTransform(new MatrixTransform(-1, 0, 0, 1, 156, 0));
        d.PushOpacity(opacity);
        Point At(int n, double radius)
        {
            double angle = n * PI / 12;
            double r = radius * (1 + .04 * Cos(2 * n) + .012 * Sin(2 * time + n));
            return new(2 + Cos(angle) * r, 2 + Sin(angle) * r);
        }
        for (int i = 0; i <= 6; i++)
        {
            d.DrawLine(shade, new(2, 2), At(i, 144)); d.DrawLine(thread, new(2, 2), At(i, 144));
            if (i == 0) continue;
            for (int j = 1; j <= 5; j++)
            {
                var a = At(i - 1, 27 * j); var b = At(i, 27 * j);
                Arc(d, a, new((a.X + b.X) * .46, (a.Y + b.Y) * .46), b);
                if (j == 4 && i % 2 == 1) d.DrawEllipse(Brushes.White, strand, b, 2.4, 2.4);
            }
        }
        d.Pop();
        if (stored) Cocoon(d, new(68, 68), 1);
        if (right) d.Pop();
    }
    public static void Cocoon(DrawingContext d, Point center, double k)
    {
        d.PushTransform(new TranslateTransform(center.X, center.Y));
        d.PushTransform(new RotateTransform(-22));
        d.PushOpacity(k);
        d.DrawEllipse(Brushes.AliceBlue, edge, new(), 11, 16);
        for (int i = -2; i <= 2; i++)
        {
            int x = 10 - Abs(i);
            d.DrawLine(strand, new(-x, i * 4 - 4), new(x, i * 4 + 3));
            d.DrawLine(strand, new(-x, i * 4 + 3), new(x, i * 4 - 4));
        }
        d.DrawEllipse(Brushes.White, null, new(-4, -7), 2.8, 4);
        d.Pop(); d.Pop(); d.Pop();
    }
    public static void Bug(DrawingContext d, Point center, Insect kind, double time)
    {
        d.PushTransform(new TranslateTransform(center.X, center.Y));
        d.PushTransform(new RotateTransform(9 * Sin(time * 7)));
        bool gold = kind == Insect.Gold;
        Brush color = kind switch
        {
            Insect.Ant => Brushes.Coral,
            Insect.Beetle => Brushes.LimeGreen,
            Insect.Mosquito => Brushes.HotPink,
            Insect.Gold => Brushes.Gold,
            Insect.Other => Brushes.Plum,
            Insect.Moth => Brushes.PeachPuff,
            _ => Brushes.MediumTurquoise
        };
        if (gold)
        {
            for (int i = 0; i < 5; i++)
            {
                double a = i * 2 * PI / 5 + time;
                var p = new Point(18 * Cos(a), 18 * Sin(a));
                d.DrawLine(new(Brushes.Gold, 2), new(p.X - 3, p.Y), new(p.X + 3, p.Y));
                d.DrawLine(new(Brushes.Gold, 2), new(p.X, p.Y - 3), new(p.X, p.Y + 3));
            }
        }
        for (int s = -1; s <= 1; s += 2)
        {
            for (int j = 0; j < 3; j++) d.DrawLine(edge, new(s * 3, j * 4), new(s * (10 + Sin(time * 17 + j)), j * 5 + 2));
            if (kind == Insect.Moth)
            {
                d.PushTransform(new RotateTransform(s * (16 + 12 * Sin(time * 27))));
                d.DrawEllipse(Brushes.MediumPurple, edge, new(s * 10, 5), 6, 7);
                d.DrawEllipse(Brushes.Lavender, edge, new(s * 11, -4), 8, 9);
                d.DrawEllipse(Brushes.DarkSlateBlue, null, new(s * 13, -5), 3.2, 3.2);
                d.DrawEllipse(Brushes.Gold, null, new(s * 13, -5), 1.6, 1.6);
                d.Pop();
            }
            if (kind is Insect.Fly or Insect.Mosquito or Insect.Gold)
            {
                d.PushTransform(new RotateTransform(s * (48 + 30 * Sin(time * 35))));
                d.DrawEllipse(Brushes.LightCyan, edge, new(0, -10), 4.6, 8.4);
                d.Pop();
            }
            d.DrawLine(edge, new(s * 2, -5), new(s * 7, -12));
        }
        if (kind == Insect.Ant) d.DrawEllipse(color, edge, new(0, 10), 5, 5);
        d.DrawEllipse(color, edge, new(0, 4), kind switch { Insect.Ant or Insect.Mosquito => 4, Insect.Beetle => 9, _ => 7 }, kind == Insect.Mosquito ? 11 : 8);
        if (kind == Insect.Beetle) d.DrawLine(edge, new(0, 1), new(0, 12));
        else d.DrawLine(edge, new(-4, 5), new(4, 5));
        if (kind == Insect.Mosquito) d.DrawLine(edge, new(1, -4), new(14, -8));
        d.DrawEllipse(dark, null, new(0, -4), 8, 6);
        foreach (int s in new[] { -1, 1 })
        {
            d.DrawEllipse(Brushes.White, null, new(3.4 * s, -5), 3, 3.5);
            d.DrawEllipse(Brushes.Black, null, new(3.4 * s - 1, -4.5), 1.5, 2);
        }
        d.Pop(); d.Pop();
    }
}
