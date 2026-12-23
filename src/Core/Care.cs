using static System.Math;
namespace Companion;

public enum Behavior { Free, Chase, SeekBed, Sleep, Groom, Angry, Sulk }
public partial class Pet
{
    public Behavior Action { get; private set; }
    public double Happiness { get; private set; } = 72;
    public double Energy { get; private set; } = 85;
    public double Bond { get; private set; } = 25;
    public double Cleanliness { get; private set; } = 90;
    public bool Sleeping => Action == Behavior.Sleep || Napping;
    public bool CanCare => !Paused && !Held && !Hanging && Path == Route.Free && Grounded && Phase == HuntPhase.Idle && windup <= 0;
    public bool Connected { get; set; }
    public Speech Voice { get; } = new();
    public string Feeling => Action switch
    {
        Behavior.Chase => "커서 쫓기",
        Behavior.SeekBed => "잠자리 찾기",
        Behavior.Sleep => "쿨쿨",
        Behavior.Groom => "몸단장",
        Behavior.Angry => "화남",
        Behavior.Sulk => "삐짐",
        _ => Joy > 0 ? "행복" : Shock > 0 ? "깜짝" : Energy < 25 ? "졸려" : Satiety < 25 ? "배고파" : Abs(Vx) > 15 ? "걷기" : "두리번"
    };
    double until, nextHunger = 60, nextComment = 90, lastThrow = -100, nextCare, nextPat, nextJump;
    int throws;
    Behavior previous;
    double bed;
    static double Meter(double value) => Clamp(value, 0, 100);

    void Begin(Behavior behavior, double seconds)
    {
        Action = behavior;
        until = Time + seconds;
        target = 0; decision = 1.4;
        if (behavior != Behavior.Free) { Joy = Shock = 0; previous = behavior; }
        nextCare = until + 6;
    }
    void InterruptCare()
    {
        if (Action != Behavior.Free) Begin(Behavior.Free, 0);
    }
    public void Stroke()
    {
        if (Paused || Held) return;
        InterruptCare();
        if (Napping) PushSwing();
        throws = 0;
        Shock = 0; Joy = 1.8;
        if (Time < nextPat) return;
        nextPat = Time + 1.5;
        Happiness = Meter(Happiness + 8);
        Bond = Meter(Bond + 2);
        RecordInteraction();
        Voice.Say("pat", Time);
    }
    public void Care(Behavior behavior)
    {
        if (!CanCare) return;
        switch (behavior)
        {
            case Behavior.Free: InterruptCare(); break;
            case Behavior.Sleep: Begin(behavior, 20); Voice.Say("sleep", Time); break;
            case Behavior.Groom: Begin(behavior, 4); Voice.Say("groom", Time); break;
            case Behavior.Chase:
                if (Rest) return;
                Begin(behavior, 7); Voice.Say("play", Time); break;
            case Behavior.Angry: Begin(behavior, 2); break;
            case Behavior.Sulk: Begin(behavior, 4); break;
        }
    }
    void Toss()
    {
        throws = Time - lastThrow < 10 ? throws + 1 : 1;
        lastThrow = Time;
        RecordInteraction();
        Cleanliness = Meter(Cleanliness - 3);
        if (throws < 2) return;
        Happiness = Meter(Happiness - 9);
        Bond = Meter(Bond - 1);
        Begin(Behavior.Angry, 2.1);
        Voice.Say("throw", Time);
    }
    void FinishMeal()
    {
        Happiness = Meter(Happiness + 6);
        Cleanliness = Meter(Cleanliness - 3);
        if (Focus == null) Satiety = Min(100, Satiety + 4);
        Voice.Say(Focus == null ? "meal" : "fixed", Time);
    }

    // 시뮬레이션 시간만 사용한다. 앱이 꺼졌거나 일시정지된 시간은 반영하지 않는다.
    void Live(double dt, double left, double right, double size, double cursor)
    {
        if (Time >= nextHunger)
        {
            nextHunger = Time + 60;
            Satiety = Max(0, Satiety - 4);
        }
        Energy = Meter(Energy + dt * (Sleeping ? 4 : Action == Behavior.Chase ? -1.5 : -.105 - Speed * .10));
        Cleanliness = Meter(Cleanliness + dt * (Action == Behavior.Groom ? 14 : -.065));
        Happiness = Meter(Happiness + dt * (Action == Behavior.Chase ? 2 : Sleeping ? .08 : Satiety < 25 ? -.14 : -.045));
        if (Time >= nextComment)
        {
            nextComment = Time + 90 + random.Next(60);

            if (!Sleeping && Satiety < 25) Voice.Say("hungry", Time);
            else if (!Sleeping && Developer && Connected && !issues.Values.Any(i => i.Status is "active" or "checking" or "reopened"))
                Voice.Say("quiet", Time);
        }
        if (Hanging || Held || Path != Route.Free || Phase != HuntPhase.Idle) return;
        if (Action == Behavior.Angry && Time >= until) Begin(Behavior.Sulk, 4);
        if (!Grounded)
        {
            if (Action is Behavior.Sleep or Behavior.Groom) InterruptCare();
            return;
        }
        if (Action == Behavior.SeekBed && (Abs(X - bed) < size * .24 || Time >= until || Rest))
        {
            Begin(Behavior.Sleep, 19); Voice.Say("sleep", Time);
        }
        if (Action != Behavior.Free && Time >= until)
        {
            if (Action == Behavior.Chase) Bond = Meter(Bond + 1);
            InterruptCare();
        }
        if (Action != Behavior.Free)
        {
            double dx = cursor - X - size * .5;
            target = Action switch
            {
                Behavior.Chase when !Rest => Clamp(dx * 3, -size * 2.7, size * 2.7),
                Behavior.Sulk when Time < until - 2 && Abs(dx) < size * 6 => (dx < 0 ? 1 : -1) * size * 2,
                Behavior.SeekBed => Clamp((bed - X) * 3, -size * 2, size * 2),
                _ => 0
            };
            return;
        }
        if (decision > 0 || Joy > 0 || windup > 0 || landing > 0) return;
        decision = (1.3 + random.NextDouble() * 3) / ActivityRate;
        glance = random.NextDouble() * 2 - 1;
        curiosity = .75;
        if (Time >= nextCare)
        {
            if (Energy < 18)
            {
                bed = X - left < right - X ? left : right;
                Begin(Rest ? Behavior.Sleep : Behavior.SeekBed, Rest ? 19 : 9);
                return;
            }
            if (Cleanliness < 32 || Cleanliness < 60 && previous != Behavior.Groom && random.NextDouble() < .2)
            {
                Care(Behavior.Groom); return;
            }
            if (!Rest && Energy > 30 && previous != Behavior.Chase && Happiness < 60 &&
                random.NextDouble() < (65 - Happiness + Bond * .25) / 100)
            {
                Care(Behavior.Chase); return;
            }
            if (!Rest && Happiness > 82 && Time >= nextJump && random.NextDouble() < .18)
            {
                nextJump = Time + 22; Jump(); return;
            }
        }
        target = Rest || target != 0 ? 0 : (random.Next(2) == 0 ? -1 : 1) * size * (.47 + random.NextDouble() * .67);
        if (target == 0 && previous == Behavior.Chase) previous = Behavior.Free;
    }
}



