using static System.Math;
namespace Companion;

public partial class Pet
{
    readonly Random random = new();
    double decision = 2, target, blink = 1.6, glance, curiosity, lean;
    public double Vx, Vy;
    public bool Paused, Rest;


    public void Advance(double elapsed, double left, double right, double top, double floor, double size, double mx, double my)
    {
        if (Paused) return;
        // 긴 프레임 뒤에 밀린 시간을 한꺼번에 적용하지 않는다.
        for (double remaining = Min(elapsed, .1); remaining > 1e-9; remaining -= 1d / 120)
        {
            double dt = Min(remaining, 1d / 120);
            Time += dt;
            Joy = Max(0, Joy - dt); Shock = Max(0, Shock - dt);
            decision -= dt;
            Live(dt, left, right, size, mx);
            if ((blink -= dt) < -.16) blink = random.NextDouble() < .13 ? .14 : 2 + 4 * random.NextDouble();
            Eyes = blink >= 0 ? 1 : Max(.055, Abs(blink + .08) / .08);
            Hunt(dt, size);
            if (Sleeping) Eyes = .055;
            else if (Energy < 25 && Phase == HuntPhase.Idle && !Held) Eyes *= .72 + .20 * Sin(Time * 2);
            curiosity -= dt;
            double dx = mx - X - size * .5, dy = my - Y - size * .5;
            if (Phase != HuntPhase.Idle) { dx = BugX - X - size * .5; dy = BugY - Y - size * .5; }
            double rad = Angle * PI / 180;
            (dx, dy) = (dx * Cos(rad) + dy * Sin(rad), dy * Cos(rad) - dx * Sin(rad));
            double distance = Max(size * .75, Sqrt(dx * dx + dy * dy));
            bool scan = Action == Behavior.Free && Phase == HuntPhase.Idle && curiosity > 0 && distance > size * 3;
            LookX += ((scan ? glance : dx / distance) - LookX) * dt * 11;
            LookY += ((scan ? -.38 : dy / distance) - LookY) * dt * 11;
            if (Action == Behavior.Sulk) LookX += (.85 - LookX) * dt * 14;
            Move(dt, left, right, top, floor, size);
            double desired = Path switch { Route.Up => -side * 90, Route.Across => 180, Route.Down => side * 90, _ => 0 };
            Angle += IEEERemainder(desired - Angle, 360) * Min(1, dt * 12);
            Angle = IEEERemainder(Angle, 360);
            Speed = Path != Route.Free ? 1 : Clamp(Abs(Vx) / size, 0, 1) * (1 - Air);
            Stride += dt * (Path != Route.Free ? 22 : Abs(Vx) / size * 19);
            lean += ((LookX * 5 + Clamp(Vx / size, -2, 2) * 4 + Sin(Time * 2) * 1.7) - lean) * dt * 6;
            Tilt = (Sleeping ? 8 : Action == Behavior.Groom ? 11 * Sin(Time * 7) : Action == Behavior.Angry ? 4 * Sin(Time * 23) : Action == Behavior.Sulk ? -10 : lean) + Chew * 5 - (Hanging ? theta * 40 : 0);
            Stretch = -.085 * Chew + spring + (Sleeping ? -.14 + .035 * Sin(Time * 1.9) : Action == Behavior.Sulk ? -.10 : Action == Behavior.Angry ? .045 * Sin(Time * 14) : .028 * Sin(Time * 3.1)) + (Joy > 0 ? .054 * Sin(Time * 16) : 0);
        }
    }
}



