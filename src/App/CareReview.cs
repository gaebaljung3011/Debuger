using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using Companion;

partial class Desktop
{
    async void ReviewCare()
    {
        List<string> log = [];
        void Check(string label, bool ok)
        {
            log.Add($"{label}={ok}");
            if (!ok) Environment.ExitCode = 1;
        }
        async Task UntilEyesOpen(Behavior act)
        {
            for (int i = 0; i < 10 && act != Behavior.Sleep && pet.Eyes < .99; i++) await Task.Delay(25);
        }
        try
        {
            autoHide = false;
            platforms = false;
            pet.AutoFeed = false;
            pet.Rest = true;
            pet.Voice.Chance = 1;
            await Task.Delay(350);
            pet.Stroke();
            await Task.Delay(450);
            Check("bubble", bubble?.IsVisible == true);
            if (bubble != null)
            {
                Check("pass", WindowFromPoint(new(bubbleX + 20, bubbleY + 20)) != new WindowInteropHelper(bubble).Handle);
                SaveLayer(bubble, "bubble.png", bubbleWidth, bubbleHeight, VisualTreeHelper.GetDpi(bubble).PixelsPerInchX);
            }
            var sheet = new DrawingVisual();
            using (var d = sheet.RenderOpen())
            {
                d.DrawRectangle(new SolidColorBrush(Color.FromRgb(200, 225, 249)), null, new(0, 0, 900, 180));
                d.DrawRectangle(new SolidColorBrush(Color.FromRgb(38, 43, 60)), null, new(0, 180, 900, 112));
                int i = 0;
                foreach (var act in new[] { Behavior.Free, Behavior.Angry, Behavior.Sulk, Behavior.Sleep, Behavior.Groom })
                {
                    if (act != Behavior.Free) pet.Care(act);
                    await Task.Delay(270);
                    await UntilEyesOpen(act);
                    Check(act.ToString(), pet.Action == act);
                    foreach (int length in new[] { 168, 96 })
                    {
                        d.PushTransform(new TranslateTransform(180 * i + (180 - length) * .5, length == 96 ? 188 : 6));
                        d.PushTransform(new ScaleTransform(length / 360d, length / 360d));
                        new Fluff(skin).Paint(d, pet);
                        d.Pop(); d.Pop();
                    }
                    i++;
                }
            }
            SaveLayer(sheet, "emotions.png", 900, 292, 96);
            pet.Voice.Dismiss();
            await Task.Delay(200);
            Check("dismiss", bubble?.IsVisible == false);
            pet.Care(Behavior.Sleep);
            pet.Grab(); Check("grab-wakes", !pet.Sleeping); pet.Release(0, 0);
            await Task.Delay(200);
            pet.Y = Area.Top;
            pet.Voice.Say("hungry", pet.Time, true);
            RenderSpeech();
            Check("edge", below && bubbleY >= Area.Top && bubbleX >= Area.Left && bubbleX + bubbleWidth <= Area.Right);
            manualHidden = true; UpdateVisibility();
            Check("hidden", bubble?.IsVisible == false);
        }
        catch (Exception ex) { log.Add(ex.ToString()); Environment.ExitCode = 1; }
        finally { File.WriteAllLines("care.txt", log); Close(); }
    }
}

