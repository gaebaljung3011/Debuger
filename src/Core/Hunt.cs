using static System.Math;
namespace Companion;

public enum Insect { Fly, Ant, Mosquito, Beetle, Gold, Other, Moth }
public enum HuntPhase { Idle, Watch, Shoot, Wrap, Store, Attach, Reel, Eat, Escape }

public partial class Pet
{
    public bool AutoFeed { get; set; } = true;
    public double Interval { get; private set; } = 55;
    public void SetInterval(double seconds)
    {
        Interval = Clamp(seconds, 10, 300);
        timerToBug = Interval;
    }
    public bool UseSilk { get; private set; } = true;
    public bool SaveNext { get; set; }
    int webCount;
    public int Webs => UseSilk ? webCount : 0;
    public int WebLimit { get; private set; } = 2;
    public Insect? Stored { get; private set; }
    public HuntPhase Phase { get; private set; }
    public Insect Kind { get; private set; }
    public double BugX, BugY, Progress;
    public int Meals { get; private set; }
    public bool Hanging { get; private set; }
    public bool Napping { get; private set; }
    public double Anchor, Roof;
    public double Chew => Phase == HuntPhase.Eat ? .5 - .5 * Cos(Progress * 8 * PI) : 0;
    double timerToBug = 18, originX, originY, heading, stageTime;
    double length, goal, theta, omega;
    bool returning;
    public string Activity => Napping ? "거미줄 낮잠" : Hanging ? "매달리기" : Phase switch
    {
        HuntPhase.Escape => "해결! 날아가는 중",
        HuntPhase.Watch => "사냥 준비",
        HuntPhase.Shoot or HuntPhase.Attach => "거미줄 발사",
        HuntPhase.Wrap => "고치 만들기",
        HuntPhase.Store => "보관하기",
        HuntPhase.Reel => "끌어당기기",
        HuntPhase.Eat => "냠냠",
        _ => ""
    };
    public void BuildWeb()
    {
        if (UseSilk) webCount = Min(WebLimit, Webs + 1);
    }
    public void SetWebLimit(int value)
    {
        WebLimit = Clamp(value, 1, 2);
        webCount = Min(webCount, WebLimit);
    }
    public void ClearWebs()
    {
        webCount = 0; Stored = null; SaveNext = false;
        if (Phase != HuntPhase.Idle) CancelHunt();
        LetGo();
    }
    public void EnableSilk(bool enabled)
    {
        UseSilk = enabled;
        if (!enabled) { LetGo(); SaveNext = false; CancelHunt(); }
    }
    public void CancelHunt()
    {
        Focus = null;
        Phase = HuntPhase.Idle; Progress = stageTime = 0;
        returning = false;
        timerToBug = Interval;
    }
    public void LetGo()
    {
        if (!Hanging) return;
        Vx = length * omega * Cos(theta);
        Vy = -length * omega * Sin(theta);
        Hanging = Napping = false;
    }
    public void Hang(double top, double size, bool nap = false)
    {
        if (!UseSilk || Held || Paused) return;
        CancelRoute(); CancelHunt();
        Hanging = true; Napping = nap;
        Anchor = X + size * .5; Roof = top;
        length = Max(size * .5, Y + size * .5 - top);
        goal = size * (nap ? 1.1 : 2.3);
        theta = 0; omega = 0;
        Vx = Vy = windup = thrown = 0;
        Grounded = false;
    }
    public void ReelBy(double amount) => goal = Max(30, goal + amount);
    public void PushSwing() { if (Hanging) { Napping = false; omega = omega > 0 ? -1.1 : 1.1; } }
    void Pendulum(double dt, double left, double right, double top, double floor, double size)
    {
        Roof = top;
        Anchor = Clamp(Anchor, left + size * .5, right + size * .5);
        double maxLength = Max(size * .5, floor - top + size * .5);
        goal = Clamp(goal, size * .5, maxLength);
        length += Clamp(goal - length, -dt * Max(320, size * 4), dt * Max(320, size * 4));
        length = Clamp(length, size * .5, maxLength);
        if (!Napping && Abs(length - goal) < 1 && Abs(theta) + Abs(omega) < .002) omega = .9;
        omega += (-Rules.Gravity / length * Sin(theta) - (Napping ? 2 : .19) * omega) * dt;
        theta += omega * dt;
        double x = Anchor + length * Sin(theta) - size * .5;
        X = Clamp(x, left, right);
        if (X != x) { theta = Asin(Clamp((X + size * .5 - Anchor) / length, -1, 1)); omega *= -.58; }
        Y = Clamp(top + length * Cos(theta) - size * .5, top, floor);
        Air = Napping ? 0 : .17;
    }
    public bool Feed(Insect kind, double size, bool fromWeb = false, bool diagnostic = false)
    {
        if (Held || Paused || Hanging || Path != Route.Free || Phase != HuntPhase.Idle) return false;
        if (Developer != diagnostic) return false;
        if (fromWeb && (!UseSilk || Stored == null)) return false;
        InterruptCare();
        Kind = fromWeb ? Stored!.Value : kind;
        returning = fromWeb;
        var r = World.Nearest(X + size * .5, Y + size * .5);
        heading = X < r.Left + r.Width * .5 ? 1 : -1;
        originX = X + size * (.5 + 2.1 * heading);
        originY = Y + size * .15;
        BugX = originX; BugY = originY;
        target = 0;
        if (fromWeb) Retrieve(size, 0);
        else Next(HuntPhase.Watch);
        return true;
    }
    public (double X, double Y) ReelOrigin { get; private set; }
    public double ReelWeight => Progress * Progress * (3 - 2 * Progress);
    public double ThreadReach => Phase switch
    {
        HuntPhase.Shoot => Progress,
        HuntPhase.Attach => Min(1, Progress / .75),
        _ => 1
    };
    int nestSlot;
    void Retrieve(double size, int slot)
    {
        returning = true;
        nestSlot = slot;
        var area = World.Nearest(X + size * .5, Y + size * .5);
        BugX = area.Left + 68 + slot % 5 * 40;
        BugY = area.Top + 68 + slot / 5 * 40;
        Next(HuntPhase.Attach);
    }
    void Next(HuntPhase step)
    {
        if (step == HuntPhase.Reel) ReelOrigin = (BugX, BugY);
        Phase = step;
        stageTime = Progress = 0;
    }
    void Hunt(double dt, double size)
    {
        if (Hanging || Held || Path != Route.Free) return;
        if (Phase == HuntPhase.Idle)
        {
            if (Action != Behavior.Free || windup > 0) return;
            if (Developer) { SelectIssue(size); return; }
            if (AutoFeed && Grounded && World.Areas.Length > 0 && (timerToBug -= dt * (Satiety < 25 ? 1.75 : 1)) <= 0)
                Feed(random.Next(50) == 0 ? Insect.Gold : (Insect)random.Next(4), size);
            return;
        }
        target = 0;
        var r = World.Nearest(X + size * .5, Y + size * .5);
        double mx = X + size * .515, my = Y + size * .66;
        stageTime += dt;
        double t = stageTime;
        double span = Phase switch
        {
            HuntPhase.Watch => 1.8,
            HuntPhase.Shoot => .32,
            HuntPhase.Attach => .64,
            HuntPhase.Wrap => 1.15,
            HuntPhase.Eat => 1.15,
            HuntPhase.Store => 1.4,
            _ => returning ? 1.4 : .9
        };
        Progress = Min(1, t / span);
        double k = ReelWeight;
        int slot = returning ? nestSlot : 0;
        double nestX = r.Left + 68 + slot % 5 * 40, nestY = r.Top + 68 + slot / 5 * 40;
        switch (Phase)
        {
            case HuntPhase.Escape:
                BugY = originY - size * k; BugX = originX + size * k * heading;
                if (Progress >= 1) CancelHunt();
                break;
            case HuntPhase.Watch:
                (double dx, double dy) = Kind switch
                {
                    Insect.Ant => (-.52 * t, .71 + .025 * Sin(25 * t)),
                    Insect.Beetle => (-.25 * t, .62 + .06 * Sin(9 * t)),
                    Insect.Mosquito => (.4 * Sin(7 * t), -.28 + .48 * Sin(5 * t)),
                    Insect.Gold => (.5 * Cos(4 * t), -.2 + .5 * Sin(4 * t)),
                    _ => (.34 * Sin(5 * t), .3 * Cos(7 * t))
                };
                BugX = originX + heading * size * dx; BugY = originY + size * dy;
                if (r.Width >= 48 && r.Height >= 48)
                {
                    BugX = Clamp(BugX, r.Left + 24, r.Right - 24);
                    BugY = Clamp(BugY, r.Top + 24, r.Bottom - 24);
                }
                if (Progress >= 1)
                {
                    originX = BugX; originY = BugY;
                    if (!UseSilk) RecordHunt();
                    Next(UseSilk ? HuntPhase.Shoot : HuntPhase.Reel);
                }
                break;
            case HuntPhase.Shoot:
                if (Progress >= 1) Next(HuntPhase.Wrap);
                break;
            case HuntPhase.Wrap:
                if (Progress >= 1)
                {
                    RecordHunt();
                    if (Focus != null) { Focus.Captured = true; Next(HuntPhase.Store); }
                    else if (SaveNext && Stored == null) { if (Webs == 0) BuildWeb(); Next(HuntPhase.Store); }
                    else Next(HuntPhase.Reel);
                }
                break;
            case HuntPhase.Store:
                BugX = originX + (nestX - originX) * k; BugY = originY + (nestY - originY) * k;
                if (Progress >= 1) { if (Focus == null) { Stored = Kind; SaveNext = false; } CancelHunt(); }
                break;
            case HuntPhase.Attach:
                // 줄이 닿은 뒤에도 잠시 고치를 고정해 장력이 걸리는 순간을 보여 준다.
                BugX = nestX; BugY = nestY;
                if (Progress >= 1) Next(HuntPhase.Reel);
                break;
            case HuntPhase.Reel:
                BugX = mx + (ReelOrigin.X - mx) * (1 - k);
                BugY = my + (ReelOrigin.Y - my) * (1 - k);
                if (Progress >= 1) { if (returning && Focus == null) Stored = null; returning = false; Next(HuntPhase.Eat); }
                break;
            case HuntPhase.Eat:
                BugX = mx; BugY = my;
                if (Progress >= 1)
                {
                    if (Focus is { Status: "resolved", Captured: true, Consumed: false })
                    {
                        Badges.Unlocked.Add("첫 디버깅"); Focus.Consumed = true; CodeMeals++; Experience += 10; Satiety = Min(100, Satiety + 5);
                    }
                    else if (Focus == null) { Meals++; Experience += 2; }
                    if (Level >= 2) Badges.Unlocked.Add("한 뼘 자랐어요");
                    FinishMeal();
                    Joy = 1.35; CancelHunt();
                }
                break;
        }
    }
    public bool ShowStored => !Developer && Stored != null && !returning;
}
