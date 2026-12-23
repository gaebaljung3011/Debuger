using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.IO;
using Companion;

partial class Desktop
{
    static void SaveLayer(Visual v, string file, int width, int height, double dpi)
    {
        var bitmap = new RenderTargetBitmap(width, height, dpi, dpi, PixelFormats.Pbgra32);
        bitmap.Render(v);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(file);
        encoder.Save(stream);
    }
    // 실행 중의 자세와 사냥 좌표를 배경 위에 다시 그린다. 바탕화면은 촬영하지 않는다.
    void HuntPreview()
    {
        var visual = new DrawingVisual();
        using (var d = visual.RenderOpen())
        {
            d.DrawRectangle(new LinearGradientBrush(Color.FromRgb(42, 53, 82), Color.FromRgb(21, 24, 43), 90), null, new(0, 0, 760, 260));
            SilkArt.Web(d, false, pet.Time, .77, false);
            d.PushTransform(new TranslateTransform(604, 0));
            SilkArt.Web(d, true, pet.Time, .77, true);
            d.Pop();
            double center = (pet.X + size * .5 + prey.X) / 2;
            d.PushTransform(new TranslateTransform(380, 132));
            d.PushTransform(new ScaleTransform(1.55, 1.55));
            d.PushTransform(new TranslateTransform(-center, -pet.Y - size * .5));
            DrawAction(d);
            d.PushTransform(new TranslateTransform(pet.X, pet.Y));
            d.PushTransform(new ScaleTransform(size / 360d, size / 360d));
            new Fluff(skin).Paint(d, pet);
            for (int i = 0; i < 5; i++) d.Pop();
            for (int i = 0; i < 5; i++) SilkArt.Bug(d, new(260 + i * 60, 230), (Insect)i, pet.Time);
        }
        SaveLayer(visual, "hunt-preview.png", 760, 260, 96);
    }
    // 좌상단 고치 회수 중 입 반대쪽의 불투명 픽셀을 검사한다.
    bool CheckMouthEnd(string file)
    {
        var visual = new DrawingVisual();
        using (var d = visual.RenderOpen())
        {
            d.PushTransform(new TranslateTransform(64 - mouth.X, 64 - mouth.Y));
            DrawAction(d);
            d.Pop();
        }
        SaveLayer(visual, file, 128, 128, 96);
        var bitmap = new RenderTargetBitmap(128, 128, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        byte[] pixels = new byte[128 * 128 * 4];
        bitmap.CopyPixels(pixels, 128 * 4, 0);
        bool forward = false;
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                if (pixels[(y * 128 + x) * 4 + 3] == 0) continue;
                if (x > 65 || y > 65) return false;
                if (x < 60 && y < 60) forward = true;
            }
        return forward;
    }
    async void CheckHunt()
    {
        List<string> log = [];
        void Check(string test, bool ok)
        {
            log.Add($"{test}={ok}");
            if (!ok) Environment.ExitCode = 1;
        }
        bool Pass(Layer layer, double x, double y) =>
            WindowFromPoint(new((int)x, (int)y)) != new WindowInteropHelper(layer).Handle;
        async Task Until(Func<bool> done)
        {
            double end = Now + 9;
            while (!done() && Now < end) await Task.Delay(24);
            if (!done()) throw new TimeoutException(pet.State);
        }
        void Snapshot(string path, Layer layer)
        {
            double dpi = VisualTreeHelper.GetDpi(layer).PixelsPerInchX;
            SaveLayer(layer, path, (int)Math.Round(layer.ActualWidth * dpi / 96), (int)Math.Round(layer.ActualHeight * dpi / 96), dpi);
        }
        try
        {
            autoHide = false; pet.Rest = true; pet.AutoFeed = false;
            pet.BuildWeb(); pet.BuildWeb();
            pet.SaveNext = true; pet.Feed(Insect.Gold, size);
            await Until(() => pet.Phase == HuntPhase.Watch && pet.Progress > .4);
            Check("insect-through", Pass(action!, prey.X, prey.Y));
            Snapshot("gold.png", action!);
            await Until(() => pet.Phase == HuntPhase.Wrap && pet.Progress > .8);
            Snapshot("wrap.png", action!);
            HuntPreview();
            await Until(() => pet.Stored != null);
            await Task.Delay(250);
            Check("stored", pet.Meals == 0 && pet.ShowStored);
            Check("corner-through", Pass(leftWeb!, Area.Left + 68, Area.Top + 68));
            Snapshot("corner.png", leftWeb!);
            pet.Feed(default, size, true);
            await Until(() => pet.Phase == HuntPhase.Attach && pet.ThreadReach > .3);
            var fixedPrey = prey;
            Check("cast-first", pet.ThreadReach < 1 && fixedPrey.X == Area.Left + 68);
            Check("long-thread", (prey - mouth).Length <= 620 || pieces.Any(p => p.IsVisible));
            await Until(() => pet.Phase == HuntPhase.Attach && pet.ThreadReach == 1);
            Check("contact-before-pull", prey == fixedPrey);
            Snapshot("contact.png", action!);
            var firstLayer = pieces.FirstOrDefault(p => p.IsVisible) ?? action!;
            var startPosition = firstLayer.PointToScreen(new Point());
            await Until(() => pet.Phase == HuntPhase.Reel && pet.Progress > .15);
            Check("connected-pull", prey != fixedPrey && pet.ThreadReach == 1);
            Check("mouth-end", CheckMouthEnd("mouth-end.png"));
            await Until(() => pet.Phase == HuntPhase.Reel && pet.Progress > .85);
            Check("fixed-layer", firstLayer.IsVisible && firstLayer.PointToScreen(new Point()) == startPosition);
            Check("short-thread", CheckMouthEnd("short-thread.png"));
            await Until(() => pet.Meals == 1);
            Check("thread-removed", pieces.All(p => !p.IsVisible));
            Check("meal", pet.Stored == null);
            pet.Hang(Area.Top, size);
            rate = 2;
            await Until(() => pet.Y < Area.Top + 210);
            await Task.Delay(500);
            Check("swing", pet.Hanging && Math.Abs(pet.X + size * .5 - pet.Anchor) > 1);
            Snapshot("swing.png", action!);
            manualHidden = true; UpdateVisibility();
            Check("hidden", !action!.IsVisible && !leftWeb!.IsVisible && !rightWeb!.IsVisible);
            manualHidden = false; UpdateVisibility();
            pet.EnableSilk(false);
            await Task.Delay(250);
            Check("cleared", !action.IsVisible && !leftWeb!.IsVisible && !rightWeb!.IsVisible && !pet.Hanging);
        }
        catch (Exception ex) { log.Add(ex.ToString()); Environment.ExitCode = 1; }
        finally { File.WriteAllLines("hunt.txt", log); Close(); }
    }
}



