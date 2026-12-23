using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Companion;

partial class Desktop
{
    System.Drawing.Point lastPointer;
    double pointerMoved;
    bool Quiet => pet.Paused || ((pet.Rest || pet.Sleeping) && Now - pointerMoved > 12 && !pet.Held && !pet.Hanging && pet.Path == Route.Free && pet.Phase == HuntPhase.Idle && pet.Vx == 0 && pet.Vy == 0 && !pet.Developer);
    double FrameInterval() => Quiet ? 80 : prefs.Fps == 60 ? 16 : 32;
    async void PanelReview()
    {
        var log = new List<string>();
        void Check(string name, bool ok) { log.Add($"{name}={ok}"); if (!ok) Environment.ExitCode = 1; }
        try
        {
            autoHide = false;
            pet.AutoFeed = false;
            pet.Rest = true;
            var real = pet;
            real.Stroke();
            var menu = tray.ContextMenuStrip!;
            Check("menu", menu.Items.Count == 6 && menu.Items[0].Text == "상세 설정" && menu.Items[1].Text == "돌봄 · 놀이");
            menu.Items[0].PerformClick(); Check("settings", panel != null && tab == 1);
            menu.Items[1].PerformClick(); Check("activities", tab == 3);
            menu.Items[2].PerformClick(); Check("paused", pet.Paused); menu.Items[2].PerformClick();
            foreach (int index in new[] { 0, 1, 3, 2 })
            {
                OpenPanel(index);
                await Task.Delay(550);
                var v = (FrameworkElement)panel!.Content;
                SaveLayer(v, $"panel-{index}.png", (int)v.ActualWidth, (int)v.ActualHeight, 96);
                Check($"page-{index}", v.ActualWidth > 400 && v.ActualHeight > 250);
            }
            Simulate(100);
            await Task.Delay(700);
            Check("mock", pet.Issues.Count() == 100 && pet != real && real.Stats.Errors == 0);
            SolveMocks(); Check("resolved", pet.Issues.All(x => x.Status == "resolved"));
            ChangeTab(0);
            Check("restore", real == pet && real.Stats.Resolved == 0 && real.Experience == 0);
            panel!.Close();
            var test = new SaveStore(Path.Combine(Environment.CurrentDirectory, "qa-profile"));
            pet.Profile.Name = "나비"; pet.Profile.Skin = "moon-fluff"; pet.Profile.Accessory = "bow";
            prefs.Size = 128; ApplyOptions();
            await Task.Delay(350);
            SaveLayer(portrait, "skin.png", 128, 128, VisualTreeHelper.GetDpi(this).PixelsPerInchX);
            foreach (int dpi in new[] { 96, 120, 144, 192 })
            {
                var drawing = new DrawingVisual();
                using (var ctx = drawing.RenderOpen())
                {
                    double scale = 128d * 96 / (360 * dpi);
                    ctx.PushTransform(new ScaleTransform(scale, scale));
                    new Fluff(skin).Paint(ctx, pet);
                    ctx.Pop();
                }
                var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(128, 128, dpi, dpi, PixelFormats.Pbgra32);
                bitmap.Render(drawing);
                var bytes = new byte[128 * 128 * 4]; bitmap.CopyPixels(bytes, 512, 0);
                Check($"dpi-{dpi}", bytes[3] == 0 && bytes[64 * 512 + 64 * 4 + 3] > 240);
            }
            prefs.ClickThrough = true; ApplyOptions(); await Task.Delay(240);
            var origin = PointToScreen(new Point());
            Check("pass", WindowFromPoint(new((int)origin.X + 64, (int)origin.Y + 64)) != handle);
            prefs.ClickThrough = false; ApplyOptions(); await Task.Delay(240);
            Check("solid", WindowFromPoint(new((int)origin.X + 64, (int)origin.Y + 64)) == handle);
            var copy = new Pet();
            Check("save", test.Save(pet, prefs) && test.Read(copy).Size == 128 && copy.Profile.Name == "나비" && copy.Profile.Accessory == "bow");
        }
        catch (Exception ex) { log.Add(ex.ToString()); Environment.ExitCode = 1; }
        finally { File.WriteAllLines("panel.txt", log); Close(); }
    }
    async void SoakReview()
    {
        using var proc = System.Diagnostics.Process.GetCurrentProcess();
        try
        {
            autoHide = false; pet.Rest = true; pet.AutoFeed = false;
            File.WriteAllText("soak.txt", "seconds cpu_seconds handles working_MiB managed_MiB interval_ms windows\n");
            for (int i = 0; i <= 12; i++)
            {
                if (i > 0) await Task.Delay(10000);
                var managed = GC.GetTotalMemory(true); proc.Refresh();
                File.AppendAllText("soak.txt", $"{Now:F1} {proc.TotalProcessorTime.TotalSeconds:F2} {proc.HandleCount} {proc.WorkingSet64 / 1048576d:F2} {managed / 1048576d:F2} {timer.Interval.TotalMilliseconds} {Application.Current.Windows.Count}\n");
                if (i < 6)
                {
                    Film(true); Simulate(100); ResizePet(sizes[i % sizes.Length]);
                    await Task.Delay(2000); SolveMocks(); Film(false);
                    if (pet.Stats.Errors != 0) throw new InvalidOperationException("mock leak");
                }
            }
        }
        catch (Exception ex) { File.AppendAllText("soak.txt", ex.ToString()); Environment.ExitCode = 1; }
        finally { Close(); }
    }
}
