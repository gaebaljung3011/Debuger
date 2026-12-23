using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Companion;

using static System.Math;

partial class Desktop
{
    // 장식 전용 창은 픽셀이 보이는 곳에서도 입력을 받지 않는다.
    sealed class Layer : Window
    {
        readonly Action<DrawingContext> paint;
        nint id;
        int x, y, w, h;
        public Layer(Action<DrawingContext> paint)
        {
            this.paint = paint;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = ShowActivated = false;
            Topmost = true; IsHitTestVisible = false;
            Width = Height = 1;
            SourceInitialized += (_, _) =>
            {
                id = new WindowInteropHelper(this).Handle;
                SetWindowLong(id, -20, GetWindowLong(id, -20) | 0x080000A0);
            };
        }
        public void Draw(int left, int top, int width, int height)
        {
            bool fresh = !IsVisible;
            if (fresh) Show();
            if (fresh || x != left || y != top || w != width || h != height ||
               Abs(ActualWidth * VisualTreeHelper.GetDpi(this).DpiScaleX - width) > .6)
                SetWindowPos(id, new(-1), left, top, width, height, 0x10);
            x = left; y = top; w = width; h = height;
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext d)
        {
            if (w <= 0 || h <= 0) return;
            d.PushTransform(new ScaleTransform(ActualWidth / w, ActualHeight / h));
            d.PushTransform(new TranslateTransform(-x, -y));
            paint(d);
            d.Pop(); d.Pop();
        }
    }
    Layer? leftWeb, rightWeb, action;
    double opacity = .65, nextWeb;
    Point mouth, prey;
    static void Conceal(Layer? layer) { if (layer?.IsVisible == true) layer.Hide(); }
    void HideSilk() { HidePieces(); Conceal(action); Conceal(leftWeb); Conceal(rightWeb); }
    void DrawWeb(DrawingContext d, bool right)
    {
        var area = Area;
        d.PushTransform(new TranslateTransform(right ? area.Right - 156 : area.Left, area.Top));
        SilkArt.Web(d, right, pet.Time, opacity, !right && pet.ShowStored);
        d.Pop();
    }
    void DrawAction(DrawingContext d)
    {
        if (pet.UseSilk && (pet.Hanging || pet.Phase is HuntPhase.Shoot or HuntPhase.Attach or HuntPhase.Wrap or HuntPhase.Reel))
        {
            d.PushOpacity(opacity);
            SilkArt.Line(d, mouth, mouth + (prey - mouth) * pet.ThreadReach, pet.Time, pet.Phase is HuntPhase.Reel or HuntPhase.Attach);
            d.Pop();
        }
        if (pet.Hanging) return;
        if (pet.Phase == HuntPhase.Eat)
        {
            for (int i = 0; i < 5; i++)
            {
                var t = (pet.Progress * 2 + .2 * i) % 1;
                d.DrawEllipse(Brushes.Gold, null, new(prey.X + (i - 2) * 16 * t, prey.Y - 32 * Sin(t * PI)), 3 * (1 - t), 3 * (1 - t));
            }
            return;
        }
        double wrap = pet.UseSilk ? pet.Phase switch
        {
            HuntPhase.Wrap => pet.Progress,
            HuntPhase.Attach or HuntPhase.Reel or HuntPhase.Store => 1,
            _ => 0
        } : 0;
        if (pet.Phase == HuntPhase.Reel) d.PushTransform(new ScaleTransform(1 - .84 * pet.Progress, 1 - .84 * pet.Progress, prey.X, prey.Y));
        if (pet.Phase == HuntPhase.Escape) d.PushOpacity(1 - pet.Progress);
        if (wrap < 1) SilkArt.Bug(d, prey, pet.Kind, pet.Time);
        if (pet.Phase == HuntPhase.Escape) d.Pop();
        if (wrap > 0) SilkArt.Cocoon(d, prey, wrap);
        if (pet.Phase == HuntPhase.Reel) d.Pop();
    }
    void RenderSilk()
    {
        if (pet.Webs < 1) Conceal(leftWeb);
        if (pet.Webs < 2) Conceal(rightWeb);
        if (pet.Time >= nextWeb && pet.Webs > 0)
        {
            nextWeb = pet.Time + .1;
            var a = Area;
            (leftWeb ??= new(d => DrawWeb(d, false))).Draw(a.Left, a.Top, 156, 156);
            if (pet.Webs > 1) (rightWeb ??= new(d => DrawWeb(d, true))).Draw(a.Right - 156, a.Top, 156, 156);
        }
        if (!pet.Hanging && pet.Phase == HuntPhase.Idle) { HidePieces(); Conceal(action); return; }
        mouth = portrait.Mouth(size);
        prey = new(pet.BugX, pet.BugY);
        if (pet.Phase == HuntPhase.Reel)
        {
            var origin = new Point(pet.ReelOrigin.X, pet.ReelOrigin.Y);
            prey = mouth + (origin - mouth) * (1 - pet.ReelWeight);
        }
        if (pet.Hanging) { mouth = new(pet.Anchor, pet.Roof); prey = new(pet.X + size * .5, pet.Y + size * .18); }
        else if (!pet.UseSilk || pet.Phase is HuntPhase.Watch or HuntPhase.Store or HuntPhase.Eat) mouth = prey;
        // 회수 중 창을 옮기면 이전 프레임의 줄이 입 뒤로 밀려 보인다.
        // 표시 영역은 원래 고치까지 고정하고 실제 줄과 고치만 안에서 움직인다.
        bool fixedSpan = pet.UseSilk && pet.Phase is (HuntPhase.Shoot or HuntPhase.Wrap or HuntPhase.Attach or HuntPhase.Reel or HuntPhase.Eat);
        Point start = fixedSpan ? new Point(Round(pet.X) + size * .515, Round(pet.Y) + size * .66) : mouth;
        Point end = fixedSpan && pet.Phase is (HuntPhase.Reel or HuntPhase.Eat)
            ? new Point(pet.ReelOrigin.X, pet.ReelOrigin.Y) : prey;
        DrawSpan(start, end);
    }

    // 긴 대각선도 동일한 곡선을 그린다. 긴 축을 따라 창을 나눠 빈 픽셀 비용을 제한한다.
    readonly List<Layer> pieces = [];
    void HidePieces(int used = 0)
    {
        for (int i = used; i < pieces.Count; i++) Conceal(pieces[i]);
    }
    void DrawSpan(Point start, Point end)
    {
        double dx = end.X - start.X, dy = end.Y - start.Y;
        bool horizontal = Abs(dx) >= Abs(dy);
        double length = Max(Abs(dx), Abs(dy));
        int count = Max(1, (int)Ceiling(length / 480));
        for (int i = 0; i < count; i++)
        {
            Point a = start + (end - start) * ((double)i / count);
            Point b = start + (end - start) * ((double)(i + 1) / count);
            int x = (int)Floor(Min(a.X, b.X)), y = (int)Floor(Min(a.Y, b.Y));
            int right = (int)Floor(Max(a.X, b.X)), bottom = (int)Floor(Max(a.Y, b.Y));
            // 전체 양 끝에만 여백을 두어 인접 구간이 겹치지 않게 한다.
            if (!horizontal || (dx >= 0 ? i == 0 : i == count - 1)) x -= 36;
            if (!horizontal || (dx >= 0 ? i == count - 1 : i == 0)) right += 38;
            if (horizontal || (dy >= 0 ? i == 0 : i == count - 1)) y -= 36;
            if (horizontal || (dy >= 0 ? i == count - 1 : i == 0)) bottom += 38;
            if (i == count - 1) (action ??= new(DrawAction)).Draw(x, y, right - x, bottom - y);
            else
            {
                if (pieces.Count <= i) pieces.Add(new(DrawAction));
                pieces[i].Draw(x, y, right - x, bottom - y);
            }
        }
        HidePieces(count - 1);
    }

    void InitSilk()
    {
        IsVisibleChanged += (_, _) => { if (!IsVisible) HideSilk(); else nextWeb = 0; };
        Closed += (_, _) => { foreach (var layer in pieces) layer.Close(); action?.Close(); leftWeb?.Close(); rightWeb?.Close(); };
    }
}
