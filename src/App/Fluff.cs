using System.Windows;
using System.Windows.Media;
using Companion;
using static System.Math;

record Skin(string Name, int Size, string Fur, string Edge, string Tongue);
interface IPetArt
{
    void Paint(DrawingContext dc, Pet pet);
    Point Mouth(Pet pet);
}

sealed class Fluff(Skin skin) : IPetArt
{
    static SolidColorBrush Ink(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }
    static Geometry Shape(string path)
    {
        var g = Geometry.Parse(path);
        g.Freeze();
        return g;
    }
    static Pen Round(Brush b, double width) => new(b, width)
    {
        StartLineCap = PenLineCap.Round,
        EndLineCap = PenLineCap.Round,
        LineJoin = PenLineJoin.Round
    };
    readonly Brush black = Ink("#0B0A0E"), white = Ink("#FFF9F8"), pink = Ink(skin.Tongue);
    readonly Brush fur = new RadialGradientBrush(Ink(skin.Fur).Color, Ink("#09090B").Color)
    {
        GradientOrigin = new(.38, .19),
        Center = new(.43, .38),
        RadiusX = .62,
        RadiusY = .65
    };
    readonly Pen?[] outerLeg = new Pen?[4], innerLeg = new Pen?[4];
    readonly Pen rim = Round(Ink("#93" + skin.Edge[1..]), 3.2);
    readonly Geometry tuft = Shape("M -22,-105 Q -39,-121 -30,-139 Q -29,-123 -14,-116 Q -31,-155 12,-163 Q -10,-145 -3,-116 Q 13,-156 44,-145 Q 18,-140 10,-113 Q 23,-129 31,-122 L 16,-103 Z");
    readonly Geometry mouth = Shape("M -18,29 Q 0,38 18,29 C 13,67 -15,68 -18,29 Z");
    readonly Geometry tongue = Shape("M -15,42 Q 0,36 10,52 Q -5,67 -15,42");
    readonly Brush lip = Ink("#B74A48");
    readonly Geometry coat = Coat();

    // 각 털끝을 진행 방향으로 살짝 휘어 좌우가 갈라지는 실루엣을 만든다.
    static Geometry Coat()
    {
        var g = new StreamGeometry();
        var rng = new Random(82);
        Point At(double a, double r = 0) => new((127 + r) * Sin(a), -(111 + r) * Cos(a));
        using (var c = g.Open())
        {
            c.BeginFigure(At(0), true, true);
            for (int i = 0; i < 52; i++)
            {
                double step = PI / 26, a = step * i, dir = Sin(a + .04) > 0 ? 1 : -1;
                double h = 3 + 12 * rng.NextDouble();
                var tip = At(a + step * (.5 + (.38 + .43 * rng.NextDouble()) * dir), h);
                c.QuadraticBezierTo(At(a + step * .25, dir > 0 ? h : 2), tip, true, true);
                c.QuadraticBezierTo(At(a + step * .75, dir < 0 ? h : 2), At(a + step), true, true);
            }
        }
        g.Freeze();
        return g;
    }

    static double BodyOffset(Pet p) => Sin(p.Stride * 2) * 4 * p.Speed - 106 * p.Stretch;

    public Point Mouth(Pet p)
    {
        // 본체를 그릴 때와 같은 순서로 입 중심을 화면 좌표에 투영한다.
        var pose = Matrix.Identity;
        pose.Rotate(p.Tilt);
        pose.Scale(1 - .58 * p.Stretch, 1 + p.Stretch);
        pose.Translate(180, 192 + BodyOffset(p));
        pose.RotateAt(p.Angle, 180, 180);
        return pose.Transform(new Point(5, 44));
    }

    static readonly Geometry Snooze = Shape("M -28,-3 Q 0,23 28,-3");
    static readonly Geometry Frown = Shape("M -17,50 Q 0,30 17,50");
    static readonly Geometry Pout = Shape("M -13,42 Q -9,51 1,45 Q 9,51 13,42");
    static readonly Geometry Heart = Shape("M 0,15 C -36,-8 -8,-27 0,-10 C 12,-28 35,-7 0,15 Z");
    static readonly Brush blush = Ink("#F698A1"), red = Ink("#FF615C"), shine = Ink("#C7F5FF");
    static void Mark(DrawingContext d, double x, double y, double scale)
    {
        d.PushTransform(new TranslateTransform(x, y));
        d.PushTransform(new ScaleTransform(scale, scale));
        d.DrawLine(Round(shine, 5), new(0, -11), new(0, 11));
        d.DrawLine(Round(shine, 5), new(-8, 0), new(8, 0));
        d.Pop(); d.Pop();
    }
    void Expression(DrawingContext d, Pet p)
    {
        if (p.Sleeping)
        {
            for (int i = 0; i < 2; i++)
            {
                double y = -80 - 36 * i + 6 * Sin(p.Time * 2 + i);
                double x = 109 + 18 * i;
                var pen = Round(shine, 6);
                d.DrawLine(pen, new(x, y), new(x + 19, y));
                d.DrawLine(pen, new(x + 19, y), new(x, y + 17));
                d.DrawLine(pen, new(x, y + 17), new(x + 19, y + 17));
            }
        }
        else if (p.Action == Behavior.Groom)
        {
            double wave = Sin(p.Time * 10);
            d.DrawLine(Round(shine, 30), new(-110, 66), new(-74 + 11 * wave, 17 + 26 * wave));
            d.DrawLine(Round(black, 24), new(-110, 66), new(-74 + 11 * wave, 17 + 26 * wave));
            Mark(d, 123, -85, 1 + .3 * wave);
            Mark(d, 150, -63, .6 - .2 * wave);
        }
        else if (p.Action == Behavior.Angry)
        {
            for (int i = 0; i < 4; i++)
            {
                d.PushTransform(new RotateTransform(i * 90 + 15, 103, -93));
                d.DrawGeometry(null, Round(red, 7), Temper);
                d.Pop();
            }
        }
        else if (p.Joy > 0 && p.Phase == HuntPhase.Idle)
        {
            d.PushTransform(new TranslateTransform(112, -106 + 6 * Sin(6 * p.Time)));
            d.DrawGeometry(blush, Round(white, 2), Heart);
            d.Pop();
        }
    }
    static readonly Geometry Temper = Shape("M 99,-115 Q 100,-96 82,-97");
    public void Paint(DrawingContext d, Pet p)
    {
        d.PushTransform(new TranslateTransform(180, 192));
        double dy = BodyOffset(p);
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 4; i++)
            {
                double a = p.Stride + i * PI + (side < 0 ? PI : 0);
                double lift = Max(0, Sin(a)) * 24 * p.Speed;
                double flap = Sin(17 * p.Time + i * 1.9 + side) * p.Air;
                double x = side * (i switch { 0 => 146, 1 => 135, 2 => 99, _ => 66 }) - Cos(a) * Min(23, 23 * p.Speed) * (p.Path == Route.Free ? Sign(p.Vx) : 1) + flap * 15;
                x = Clamp(x, -165, 165);
                double y = (i switch { 0 => 57, 1 => 106, 2 => 137, _ => 124 }) - lift + flap * 29 - p.Air * 12;
                y = Min(151, y);
                var leg = new StreamGeometry();
                using (var c = leg.Open())
                {
                    c.BeginFigure(new(side * (88 - 16 * i), (i == 3 ? 79 : 36 + i * 28) + dy), false, false);
                    c.BezierTo(new(side * (i == 3 ? 63 : 123 - i * 12), (i == 3 ? 84 : 22 + i * 26) + dy), new(x + side * 1, y - (i == 0 ? 30 : 42)), new(x, y), true, false);
                }
                d.DrawGeometry(null, outerLeg[i] ??= Round(rim.Brush, 24 + i), leg);
                d.DrawGeometry(null, innerLeg[i] ??= Round(black, 21 + i), leg);
            }
        d.PushTransform(new TranslateTransform(0, dy));
        d.PushTransform(new ScaleTransform(1 - .58 * p.Stretch, 1 + p.Stretch));
        d.PushTransform(new RotateTransform(p.Tilt));
        d.DrawGeometry(black, rim, tuft);
        d.DrawGeometry(fur, rim, coat);
        d.DrawGeometry(black, null, tuft);
        d.DrawGeometry(fur, null, coat);
        for (int s = -1; s <= 1; s += 2)
        {
            d.PushTransform(new TranslateTransform(5 + s * 50, -12));
            d.PushTransform(new ScaleTransform(1, p.Sleeping ? 1 : p.Eyes));
            if (p.Sleeping) d.DrawGeometry(null, Round(white, 9), Snooze);
            else if (p.Action == Behavior.Sulk)
            {
                d.DrawEllipse(white, null, new(0, 3), 40, 23);
                d.DrawEllipse(black, null, new(18, 6), 11, 14);
                d.DrawLine(Round(black, 12), new(-40, -12), new(40, -12));
            }
            else if (p.Joy > 0 || p.Action == Behavior.Groom)
                d.DrawGeometry(null, Round(white, 12), Smile);
            else
            {
                d.DrawEllipse(white, null, new(), 46, 46);
                var pupil = p.Action == Behavior.Angry ? new Point(-s * 12, 9) : new Point(p.LookX * 32 - s * 2, p.LookY * 29);
                d.DrawEllipse(black, null, pupil, p.Shock > 0 ? 9 : 12, 14);
            }
            if (p.Action == Behavior.Angry)
            {
                d.DrawLine(Round(black, 22), new(s * 43, -45), new(-s * 42, -15));
                d.DrawLine(Round(white, 6), new(s * 40, -57), new(-s * 34, -30));
            }
            d.Pop(); d.Pop();
            if ((p.Joy > 0 || p.Action == Behavior.Sulk) && !p.Sleeping)
                d.DrawEllipse(blush, null, new(87 * s, 30), 14, 6);
        }
        Expression(d, p);
        if (p.Profile.Accessory == "bow")
        {
            d.DrawGeometry(blush, Round(white, 2), Bow);
            d.DrawEllipse(red, Round(white, 2), new(-70, -86), 9, 9);
        }
        else if (p.Profile.Accessory == "crown") d.DrawGeometry(Brushes.Gold, Round(white, 3), Crown);
        d.PushTransform(new TranslateTransform(5, 0));
        if (p.Phase == HuntPhase.Eat)
        {
            d.DrawEllipse(lip, null, new(0, 47), 22 - 6 * p.Chew, 6 + 15 * p.Chew);
            d.DrawEllipse(pink, null, new(0, 50 + 8 * p.Chew), 11, 3 + 5 * p.Chew);
        }
        else if (p.Sleeping) d.DrawEllipse(lip, null, new(0, 44), 8, 9 + 3 * Sin(p.Time * 2));
        else if (p.Action == Behavior.Angry) d.DrawGeometry(null, Round(pink, 7), Frown);
        else if (p.Action == Behavior.Sulk) d.DrawGeometry(null, Round(pink, 6), Pout);
        else if (p.Shock > 0)
        {
            d.DrawEllipse(lip, null, new(0, 46), 12, 15);
            for (int i = 0; i < 3; i++)
                d.DrawLine(Round(Ink("#848AA1"), 13), new(96 + i * 12, -115 + i * 14), new(102 + i * 19, -138 + i * 20));
            for (int i = 0; i < 3; i++)
                d.DrawLine(Round(white, 9), new(96 + i * 12, -115 + i * 14), new(102 + i * 19, -138 + i * 20));
        }
        else
        {
            d.DrawGeometry(lip, null, mouth);
            d.DrawGeometry(pink, null, tongue);
        }
        for (int i = 0; i < 5; i++) d.Pop();
    }
    static readonly Geometry Bow = Shape("M -70,-86 L -101,-106 Q -112,-90 -100,-66 L -70,-86 L -41,-104 Q -30,-84 -40,-66 Z");
    static readonly Geometry Crown = Shape("M -44,-95 L -54,-136 -22,-117 0,-151 23,-117 53,-136 43,-95 Z");
    static readonly Geometry Smile = Shape("M -29,5 Q 0,-32 29,5");
}

sealed class Portrait(IPetArt art, Pet pet) : FrameworkElement
{
    public Point Mouth(int size)
    {
        var point = art.Mouth(pet);
        return new(Round(pet.X) + size * point.X / 360, Round(pet.Y) + size * point.Y / 360);
    }
    protected override void OnRender(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(ActualWidth / 360, ActualHeight / 360));
        dc.PushTransform(new RotateTransform(pet.Angle, 180, 180));
        art.Paint(dc, pet);
        if (pet.ShowBounds) dc.DrawRectangle(null, new Pen(Brushes.Aqua, 4), new Rect(2, 2, 356, 356));
        dc.Pop();
        dc.Pop();
    }
}
