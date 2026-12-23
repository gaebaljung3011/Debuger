using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using Companion;


partial class Desktop
{
    Layer? bubble;
    FormattedText? words;
    bool below;
    int bubbleX, bubbleY, bubbleWidth, bubbleHeight;
    double tip;
    double rubDistance, rubUntil;
    Point lastRub;
    void Rub()
    {
        if (pet.Paused || pet.Held) return;
        var pos = System.Windows.Input.Mouse.GetPosition(portrait);
        if (pos.Y > portrait.ActualHeight * .5) { rubDistance = 0; return; }
        if (Now < rubUntil) rubDistance += (pos - lastRub).Length;
        else rubDistance = 0;
        rubUntil = Now + .45;
        lastRub = pos;
        if (rubDistance >= portrait.ActualWidth * 1.25) { pet.Stroke(); rubDistance = 0; }
    }
    void InitSpeech()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "assets/dialogue.json");
            var lines = JsonSerializer.Deserialize<Dictionary<string, string[]>>(File.ReadAllText(path));
            if (lines != null)
                foreach (var pair in lines)
                    if (pair.Value != null) pet.Voice.Lines[pair.Key] = pair.Value.Where(s => !string.IsNullOrWhiteSpace(s) && s.Length <= 100).ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // 사용자 편집 중 대사 파일이 손상되어도 나머지 기능을 사용할 수 있다.
        }
        IsVisibleChanged += (_, _) => { if (!IsVisible) Conceal(bubble); };
        Closed += (_, _) => bubble?.Close();
    }

    static readonly Brush paper = new SolidColorBrush(Color.FromRgb(255, 249, 239));
    static readonly Brush ink = new SolidColorBrush(Color.FromRgb(40, 35, 49));
    static readonly Pen outline = new(ink, 1.6);
    void PaintBubble(DrawingContext d)
    {
        if (words == null) return;
        d.PushTransform(new TranslateTransform(bubbleX, bubbleY));
        double y = below ? 11 : 2, h = bubbleHeight - 13;
        d.DrawRoundedRectangle(paper, outline, new(2, y, bubbleWidth - 4, h), 14, 14);
        double edge = below ? y : y + h;
        var tail = new StreamGeometry();
        using (var c = tail.Open())
        {
            c.BeginFigure(new(tip - 8, edge), true, false);
            c.LineTo(new(tip, edge + (below ? -9 : 9)), true, false);
            c.LineTo(new(tip + 6, edge), true, false);
        }
        d.DrawGeometry(paper, outline, tail);
        d.DrawLine(new(paper, 2.5), new(tip - 7, edge), new(tip + 5, edge));
        d.DrawText(words, new(16, y + 8));
        d.Pop();
    }
    void RenderSpeech()
    {
        if (pet.Time >= pet.Voice.End || pet.Voice.Chance <= 0) { Conceal(bubble); return; }
        var area = Area;
        double dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
        if (words?.Text != pet.Voice.Text || words.PixelsPerDip != dpi)
        {
            words = new FormattedText(pet.Voice.Text, CultureInfo.GetCultureInfo("ko-KR"), FlowDirection.LeftToRight,
                new Typeface("Malgun Gothic"), 14 * dpi, ink, dpi);
            words.SetFontWeight(FontWeights.SemiBold);
            words.MaxTextWidth = Math.Min(300 * dpi, area.Width - 40);
            bubbleWidth = (int)Math.Ceiling(words.Width) + 32;
            bubbleHeight = (int)Math.Ceiling(words.Height) + 29;
        }
        int center = (int)pet.X + size / 2;
        bubbleX = Math.Clamp(center - bubbleWidth / 2, area.Left, Math.Max(area.Left, area.Right - bubbleWidth));
        below = pet.Y - bubbleHeight < area.Top;
        bubbleY = Math.Clamp((int)pet.Y + (below ? size : -bubbleHeight), area.Top, Math.Max(area.Top, area.Bottom - bubbleHeight));
        tip = Math.Clamp(center - bubbleX, 20, bubbleWidth - 20);
        (bubble ??= new(PaintBubble)).Draw(bubbleX, bubbleY, bubbleWidth, bubbleHeight);
    }
}
