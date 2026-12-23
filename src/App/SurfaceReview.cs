using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Companion;

partial class Desktop
{
    // 명시적으로 요청한 검토에서만 자체 창을 이동한다.
    async void CheckSurfaces()
    {
        var log = new List<string>();
        var fixture = new Window
        {
            Title = "까망이 발판 검증",
            Width = 320,
            Height = 130,
            ShowActivated = false,
            Topmost = true,
            ShowInTaskbar = true,
            Background = Brushes.SlateBlue,
            Content = new System.Windows.Controls.TextBlock
            {
                Text = "발판 이동 · 최소화 테스트",
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        void Check(string name, bool ok)
        {
            log.Add($"{name}={ok} ({pet.X:F0},{pet.Y:F0})");
            if (!ok) Environment.ExitCode = 1;
        }
        try
        {
            pet.Rest = true;
            var b = Area;
            int left = b.Left + b.Width / 3, top = b.Top + b.Height / 2;
            fixture.Show();
            var id = new WindowInteropHelper(fixture).Handle;
            SetWindowPos(id, new(-1), left, top, 410, 180, 0x10);
            pet.X = left + 110; pet.Y = top - size - 110;
            Place();
            await Task.Delay(1550);
            Check("land", pet.Platform == id);
            double x = pet.X, y = pet.Y;
            SetWindowPos(id, new(-1), left + 65, top - 48, 410, 180, 0x10);
            await Task.Delay(450);
            Check("follow", pet.Platform == id && Math.Abs(pet.X - x - 65) < 1 && Math.Abs(pet.Y - y + 48) < 1);
            y = pet.Y;
            fixture.WindowState = WindowState.Minimized;
            await Task.Delay(480);
            Check("fall", pet.Platform != id && pet.Y > y);
            platforms = false;
            pet.X = b.Left; pet.Y = b.Top + 60; pet.Climb(-1);
            await Task.Delay(1100);
            Check("ceiling", pet.Path == Route.Across && pet.X > b.Left && pet.Y == b.Top);
            pet.CancelRoute();
            manualHidden = true; UpdateVisibility();
            Check("hidden", !IsVisible);
            manualHidden = false; UpdateVisibility();
            Check("shown", IsVisible);
        }
        catch (Exception ex) { log.Add(ex.Message); Environment.ExitCode = 1; }
        finally
        {
            fixture.Close();
            File.WriteAllLines("surfaces.txt", log);
            Close();
        }
    }
}
