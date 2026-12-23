using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Companion;

partial class Desktop
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr WindowFromPoint(System.Drawing.Point pt);
    int sampleIndex;
    double startCpu, startTime;
    readonly List<string> results = new();
    void ReviewFrame()
    {
        if (pet.Time < 1) return;
        if (startTime == 0)
        {
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            startCpu = process.TotalProcessorTime.TotalSeconds;
            startTime = Now;
        }
        if (pet.Time < 6 + sampleIndex * .45) return;
        if (sampleIndex == 0)
        {
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            double cpu = (process.TotalProcessorTime.TotalSeconds - startCpu) * 100 / (Now - startTime) / Environment.ProcessorCount;
            results.Add($"CPU={cpu:F2}% workingSet={process.WorkingSet64 / 1048576d:F1}MiB fps={fps:F1}");
        }
        else
        {
            double pixels = ActualWidth * VisualTreeHelper.GetDpi(this).DpiScaleX;
            results.Add($"wanted={size} measured={pixels:F1}");
        }
        if (sampleIndex < sizes.Length) ResizePet(sizes[sampleIndex]);
        else if (sampleIndex == sizes.Length) ResizePet(96);
        else Review();
        sampleIndex++;
    }
    void Review()
    {
        var sheet = new DrawingVisual();
        using (var d = sheet.RenderOpen())
        {
            d.DrawRectangle(new SolidColorBrush(Color.FromRgb(192, 222, 255)), null, new(0, 0, 840, 360));
            d.DrawRectangle(new SolidColorBrush(Color.FromRgb(42, 47, 62)), null, new(360, 180, 480, 180));
            void Sample(int x, int y, int width, Pet pose)
            {
                d.PushTransform(new TranslateTransform(x, y));
                d.PushTransform(new ScaleTransform(width / 360d, width / 360d));
                new Fluff(skin).Paint(d, pose);
                d.Pop(); d.Pop();
            }
            Sample(0, 0, 360, new() { LookX = .98, LookY = -.4 });
            Sample(380, 20, 150, new() { Joy = 1, Tilt = -6 });
            Sample(540, 20, 150, new() { Shock = 1, Air = 1, Time = .6 });
            Sample(700, 40, 128, new() { Vx = 96, Speed = 1, Stride = 1.1, Tilt = 6 });
            Sample(390, 222, 96, new() { LookX = .95 });
            Sample(520, 254, 64, new() { LookY = -.8 });
            Sample(610, 270, 48, new() { Joy = 1 });
            Sample(680, 185, 162, new() { Stretch = -.16 });
        }
        void Save(Visual v, string name, int width, int height, double dpi)
        {
            var bitmap = new RenderTargetBitmap(width, height, dpi, dpi, PixelFormats.Pbgra32);
            bitmap.Render(v);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(name);
            encoder.Save(stream);
        }
        Save(sheet, "poses.png", 840, 360, 96);
        Save(portrait, "live.png", size, size, VisualTreeHelper.GetDpi(this).PixelsPerInchX);
        var origin = PointToScreen(new Point());
        bool Own(int a) => WindowFromPoint(new((int)origin.X + a, (int)origin.Y + a)) == handle;
        results.Add($"body={Own(size / 2)} corner={Own(1)} fps={fps:F1} size={ActualWidth} dpi={VisualTreeHelper.GetDpi(this).DpiScaleX}");
        File.WriteAllLines("review.txt", results);
        Close();
    }
}



