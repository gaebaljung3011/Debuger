using static System.Math;
namespace Companion;

public record Physics(double Gravity = 1550, double Bounce = .34, double Drag = .32, double JumpHeight = 1.95);
public partial class Pet
{
    public Physics Rules { get; set; } = new();
    public bool Held { get; private set; }
    public bool Grounded { get; private set; }
    double windup, spring, impulse, thrown, landing;
    public string State => Paused ? "일시정지" : Held ? "잡힘" : Activity.Length > 0 ? Activity : Path == Route.Across ? "천장 이동" : Path != Route.Free ? "벽 타기" : windup > 0 ? "도약 준비" : thrown > 0 ? "던져짐" :
        !Grounded ? (Vy < 0 ? "점프" : "낙하") : landing > 0 ? "착지" : Feeling;
    public void Grab()
    {
        CancelRoute();
        Held = true;
        Grounded = false;
        Vx = Vy = windup = thrown = target = landing = 0;
        Shock = .35;
    }
    public void Release(double vx, double vy)
    {
        Held = false;
        Vx = Abs(vx) < 110 ? 0 : Clamp(vx, -2400, 2400);
        Vy = Abs(vy) < 110 ? 0 : Clamp(vy, -2200, 2200);
        if (Abs(Vx) + Abs(Vy) > 300) { Shock = thrown = .55; Toss(); }
        decision = 1.3;
    }
    public void Jump()
    {
        InterruptCare();
        if (Hanging) { LetGo(); return; }
        if (Phase != HuntPhase.Idle) CancelHunt();
        if (Path != Route.Free) { CancelRoute(); return; }
        if (!Held && Grounded && windup == 0) windup = .15;
    }

    void Move(double dt, double left, double right, double top, double floor, double size)
    {
        if (Hanging) { Pendulum(dt, left, right, top, floor, size); return; }
        landing = Max(0, landing - dt);
        thrown = Max(0, thrown - dt);
        if (Path != Route.Free) { Crawl(dt, left, right, top, floor, size); return; }
        if (Held) { Grounded = false; Air = 1; return; }
        double bottom = floor;
        floor = FloorAt(bottom, top, size);
        Grounded = Y >= floor && Vy >= 0 && !Held;

        if (windup > 0 && (windup -= dt) <= 0)
        {
            Vy = -Sqrt(2 * Rules.Gravity * size * Rules.JumpHeight);
            Grounded = false;
        }
        if (Grounded && thrown == 0)
            Vx += ((Rest || Joy > 0 ? 0 : target * Pace) - Vx) * dt * 7;
        else Vx *= Exp(-Rules.Drag * dt);
        X += Vx * dt;
        if (X < left || X > right)
        {
            X = Clamp(X, left, right);
            Vx *= -.58;
            target = 0;
        }
        floor = FloorAt(bottom, top, size);
        if (Y < floor) Grounded = false;
        if (!Grounded)
        {
            Vy = Min(1850, Vy + Rules.Gravity * dt);
            Y += Vy * dt;
            if (Y < top) { Y = top; Vy = Abs(Vy) * .32; }
        }
        if (Y >= floor && Vy >= 0)
        {
            Y = floor;
            if (Vy > 90)
            {
                impulse = -Min(5, Vy * .007);
                landing = .31;
                Vx *= .81;
            }
            Vy = Vy > 360 ? -Vy * Rules.Bounce : 0;
            Grounded = Vy == 0;
            if (Grounded) { thrown = 0; FloorAt(bottom, top, size); }
            else support = default;
        }
        // 감쇠 스프링으로 몸통의 눌림과 복원을 연결한다.
        double goal = windup > 0 ? -.16 : Clamp(Vy * .00012, 0, .12);
        impulse += ((goal - spring) * 370 - impulse * 18) * dt;
        spring = Clamp(spring + impulse * dt, -.20, .14);
        Air += ((Grounded ? 0 : 1) - Air) * dt * 15;
    }
}





