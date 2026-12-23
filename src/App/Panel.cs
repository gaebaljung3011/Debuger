using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Companion;

partial class Desktop
{
    Window? panel;
    ScrollViewer scroll = new();
    StackPanel footer = new() { Margin = new(22, 0, 22, 12) };
    StackPanel page = new(), nav = new();
    Action? refreshPanel;
    int tab;
    static SolidColorBrush ColorOf(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    static readonly Brush canvas = ColorOf("#14151D"), card = ColorOf("#222431"), muted = ColorOf("#BCBED1"),
        highlight = ColorOf("#FFD592"), lilac = ColorOf("#B9ADFF"), field = ColorOf("#343648");
    static TextBlock Label(string content, double font = 14, Brush? color = null, bool bold = false) => new()
    {
        Text = content,
        FontSize = font,
        Foreground = color ?? Brushes.White,
        FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
        VerticalAlignment = VerticalAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
        Margin = new(0, 3, 0, 3)
    };
    static readonly Lazy<ResourceDictionary> panelTheme = new(() =>
        (ResourceDictionary)Application.LoadComponent(new Uri("/Debugger;component/PanelTheme.xaml", UriKind.Relative)));
    static Button Btn(string label, Action onClick, bool primary = false)
    {
        var button = new Button
        {
            Template = (ControlTemplate)panelTheme.Value["PanelButton"],
            Content = label,
            Background = primary ? highlight : field,
            Foreground = primary ? canvas : Brushes.White,
            BorderThickness = new(0),
            Padding = new(12, 7, 12, 7),
            Margin = new(0, 3, 7, 3),
            FontWeight = FontWeights.SemiBold,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        button.Click += (_, _) => onClick();
        return button;
    }
    static StackPanel Section(Panel parent)
    {
        var inner = new StackPanel();
        parent.Children.Add(new Border { Background = card, CornerRadius = new(16), Padding = new(19, 14, 19, 14), Margin = new(0, 0, 6, 12), Child = inner });
        return inner;
    }
    static WrapPanel Row(Panel parent, params UIElement[] items)
    {
        var row = new WrapPanel();
        foreach (var i in items) row.Children.Add(i);
        parent.Children.Add(row); return row;
    }
    void OpenPanel(int index)
    {
        if (panel != null) { panel.WindowState = WindowState.Normal; panel.Activate(); if (tab != index) ChangeTab(index); return; }
        var layout = new DockPanel { Background = canvas };
        var header = new StackPanel { Margin = new(22, 16, 22, 0) };
        DockPanel.SetDock(header, Dock.Top); layout.Children.Add(header);
        header.Children.Add(Label("DEBUGGER     /     상세 설정", 12, lilac, true));
        nav = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 8, 0, 14) };
        header.Children.Add(nav);
        page = new StackPanel();
        footer = new() { Margin = new(22, 0, 22, 12) }; DockPanel.SetDock(footer, Dock.Bottom); layout.Children.Add(footer);
        scroll = new() { Margin = new(22, 0, 8, 0), Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; layout.Children.Add(scroll);
        panel = new Window
        {
            Title = "Debugger · 상세 설정",
            Width = 564,
            Height = Math.Min(728, SystemParameters.WorkArea.Height - 24),
            MinWidth = 540,
            MinHeight = 350,
            Background = canvas,
            Foreground = Brushes.White,
            FontSize = 14,
            FontFamily = new("Malgun Gothic"),
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Content = layout
        };
        var update = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        update.Tick += (_, _) => refreshPanel?.Invoke();
        panel.Closed += (_, _) => { update.Stop(); refreshPanel = null; Film(false); panel = null; };
        ChangeTab(index);
        panel.Show(); update.Start();
    }
    void ChangeTab(int index)
    {
        tab = index; refreshPanel = null;
        Film(index == 2);
        nav.Children.Clear(); page.Children.Clear();
        string[] titles = ["상태 · 기록", "환경설정", "촬영", "돌봄 · 놀이"];
        foreach (int n in new[] { 0, 3, 1, 2 }) nav.Children.Add(Btn(titles[n], () => { if (tab != n) ChangeTab(n); }, n == index));
        footer.Children.Clear(); scroll.ScrollToTop();
        if (index == 0) Overview(); else if (index == 1) Options(); else if (index == 3) Activities(); else Studio();
        refreshPanel?.Invoke();
    }
    void Overview()
    {
        var hero = Section(page);
        var portraitView = new Portrait(new Fluff(skin), pet) { Width = 106, Height = 106, Margin = new(0, 0, 16, 0) };
        var details = new StackPanel { Width = 305, VerticalAlignment = VerticalAlignment.Center };
        var name = Label("", 23, highlight, true); var info = Label("", 13, muted);
        details.Children.Add(name); details.Children.Add(info);
        details.Children.Add(Label($"만난 날   {pet.Profile.Created.LocalDateTime:yyyy.MM.dd}", 13, muted));
        Row(hero, portraitView, details);
        var needs = Section(page);
        string[] names = ["포만감", "행복도", "에너지", "친밀도", "청결도"];
        List<(Border bar, TextBlock value)> meters = [];
        foreach (string key in names)
        {
            var title = Label(key); title.Width = 72;
            var value = Label("", 14, muted); value.Margin = new(14, 2, 0, 2);
            var bar = new Border { Background = meters.Count % 2 == 0 ? lilac : highlight, CornerRadius = new(5), HorizontalAlignment = HorizontalAlignment.Left };
            Row(needs, title, new Border { Width = 282, Height = 9, CornerRadius = new(5), Background = field, Child = bar, VerticalAlignment = VerticalAlignment.Center }, value);
            meters.Add((bar, value));
        }
        var stats = Section(page);
        stats.Children.Add(Label("누적 기록", 16, lilac, true)); var totals = Label(""); stats.Children.Add(totals);
        var kinds = Label("", 13, muted); stats.Children.Add(kinds);
        stats.Children.Add(Label("해금한 업적", 16, lilac, true)); var awards = Label(""); stats.Children.Add(awards);
        var note = Label("", 12, highlight); page.Children.Add(note);
        refreshPanel = () =>
        {
            portraitView.InvalidateVisual();
            name.Text = $"{pet.Profile.Name}   Lv.{pet.Level}";
            info.Text = $"{pet.State}    ·    {pet.Experience % 100} / 100 XP";
            double[] values = [pet.Satiety, pet.Happiness, pet.Energy, pet.Bond, pet.Cleanliness];
            for (int i = 0; i < 5; i++) { meters[i].bar.Width = values[i] * 2.82; meters[i].value.Text = $"{values[i]:F0}"; }
            var s = pet.Stats;
            totals.Text = $"사냥 {s.Hunts}    ·    진단 {s.Errors}    ·    해결 {s.Resolved}    ·    교감 {s.Interactions}\n누적 경험치 {pet.Experience} XP    ·    식사 {pet.Meals + pet.CodeMeals}";
            var a = s.Species;
            kinds.Text = $"초파리 {a[0]}   개미 {a[1]}   모기 {a[2]}   딱정벌레 {a[3]}   황금 {a[4]}   기타 {a[5]}   나방 {s.Moths}";
            awards.Text = pet.Badges.Unlocked.Count == 0 ? "첫 사냥에 도전해 보세요." : string.Join("   ·   ", pet.Badges.Unlocked);
            note.Text = store.Notice;
        };
    }
    static Func<T> Choice<T>(Panel host, string caption, T current, params (T value, string text)[] choices)
    {
        int index = Math.Max(0, Array.FindIndex(choices, p => Equals(current, p.value)));
        var label = Label(caption); label.Width = 162;
        Button? button = null;
        string Title() => choices[index].text + "   ›";
        button = Btn(Title(), () => { index = (index + 1) % choices.Length; button!.Content = Title(); });
        button.Width = 198;
        Row(host, label, button);
        return () => choices[index].value;
    }
    static CheckBox Toggle(Panel host, string caption, bool value)
    {
        var c = new CheckBox { Content = caption, IsChecked = value, Foreground = Brushes.White, Margin = new(0, 7, 0, 7) };
        host.Children.Add(c); return c;
    }
    void Options()
    {
        Sync();
        var devCard = Section(page);
        devCard.Children.Add(Label("VS Code 연동", 17, highlight, true));
        var developer = Toggle(devCard, "개발자 모드", prefs.Developer);
        var connection = Label("", 13, muted); devCard.Children.Add(connection);
        refreshPanel = () => connection.Text = !pet.Developer ? "일반 모드  ·  변경 후 아래에서 저장하세요." : connected ?
            $"연결됨  ·  {(runtimeEnabled switch { true => "런타임 감지 켜짐", false => "런타임 감지 꺼짐", _ => "VSIX 1.1 확인 필요" })}  ·  진행 중인 오류 {pet.Issues.Count(i => i.Status is not ("resolved" or "suspended"))}개" : "연결 대기 중  ·  VS Code에서 확장을 확인하세요.";
        var card1 = Section(page);
        card1.Children.Add(Label("꾸미기", 17, highlight, true));
        var name = new TextBox
        {
            Text = pet.Profile.Name,
            MaxLength = 16,
            Background = field,
            Foreground = Brushes.White,
            CaretBrush = Brushes.White,
            Padding = new(8),
            BorderThickness = new(0),
            Width = 198
        };
        var title = Label("이름"); title.Width = 162; Row(card1, title, name);
        var theme = Choice(card1, "털 색상", pet.Profile.Skin, ("black-fluff", "검은 털뭉치"), ("moon-fluff", "달빛 보라"));
        var accessory = Choice(card1, "장식", pet.Profile.Accessory, ("none", "없음"), ("bow", "분홍 리본"), ("crown", "금빛 왕관"));
        var width = Choice(card1, "크기", size, sizes.Select(s => (s, s + " px")).ToArray());
        var speed = Choice(card1, "이동 속도", prefs.Pace, (.5, "느리게"), (1d, "보통"), (1.5, "빠르게"), (2d, "아주 빠르게"));
        var activity = Choice(card1, "활동 빈도", prefs.Activity, (.5, "느긋하게"), (1d, "보통"), (2d, "자주"));
        var frames = Choice(card1, "프레임 제한", prefs.Fps, (30, "30 FPS"), (60, "60 FPS"));
        var card2 = Section(page);
        card2.Children.Add(Label("생활과 사냥", 17, highlight, true));
        var speech = Choice(card2, "말풍선", prefs.Speech, (0d, "끄기"), (.2, "가끔"), (.4, "보통"), (1d, "자주"));
        var seconds = Choice(card2, "표시 시간", prefs.Duration, (2, "2초"), (3, "3초"), (5, "5초"));
        var silk = Toggle(card2, "거미줄 사용", prefs.Silk);
        var webLimit = Choice(card2, "모서리 거미줄", prefs.WebLimit, (1, "최대 1개"), (2, "최대 2개"));
        var alpha = Choice(card2, "거미줄 불투명도", prefs.Opacity, (.3, "30%"), (.65, "65%"), (1d, "100%"));
        var auto = Toggle(card2, "일반 모드 자동 먹이", prefs.AutoFeed);
        var interval = Choice(card2, "먹이 간격", prefs.Interval, (15, "15초"), (55, "55초"), (120, "120초"));
        var limit = Choice(card2, "오류 벌레 표시 한도", prefs.Limit, (1, "1마리"), (5, "5마리"), (10, "10마리"), (20, "20마리"));

        if (pet.Voice.Lines.Count == 0) card2.Children.Add(Label("말풍선 대사 파일을 확인하세요.", 13, highlight));
        var card3 = Section(page);
        card3.Children.Add(Label("데스크톱", 17, highlight, true));
        var ledges = Toggle(card3, "창 위에 착지", platforms);
        var full = Toggle(card3, "전체화면 자동 숨김", autoHide);
        var pass = Toggle(card3, "거미 클릭 통과 · 트레이에서 해제 가능", prefs.ClickThrough);
        var startup = Toggle(card3, "Windows 로그인 시 자동 실행", false);
        try { startup.IsChecked = StartsWithWindows(); } catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException) { startup.IsEnabled = false; }
        var sound = Toggle(card3, "쓰다듬기와 식사 효과음", prefs.Sound);
        var volume = new Slider { Minimum = 0, Maximum = 1, Value = prefs.Volume, Width = 210, VerticalAlignment = VerticalAlignment.Center };
        Row(card3, Label("음량   "), volume, Btn("미리 듣기", () => { double old = prefs.Volume; prefs.Volume = volume.Value; Chirp(); prefs.Volume = old; }));
        var warning = Label("", 13, highlight); footer.Children.Add(warning);
        Row(footer, Btn("변경 사항 저장", () =>
        {
            if (string.IsNullOrWhiteSpace(name.Text)) { warning.Text = "이름을 입력해 주세요."; return; }
            try { if (startup.IsEnabled) SetStartup(startup.IsChecked == true); }
            catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException)
            { warning.Text = "자동 실행 설정을 변경하지 못했습니다."; return; }
            pet.Profile.Name = name.Text.Trim(); pet.Profile.Skin = theme(); pet.Profile.Accessory = accessory();
            prefs.Size = width(); prefs.Fps = frames(); prefs.Pace = speed(); prefs.Activity = activity();
            prefs.Speech = speech(); prefs.Duration = seconds(); prefs.Silk = silk.IsChecked == true;
            prefs.WebLimit = webLimit(); prefs.Opacity = alpha(); prefs.AutoFeed = auto.IsChecked == true;
            prefs.Interval = interval(); prefs.Limit = limit(); prefs.Developer = developer.IsChecked == true;
            prefs.Platforms = ledges.IsChecked == true; prefs.Fullscreen = full.IsChecked == true;
            prefs.ClickThrough = pass.IsChecked == true; prefs.Sound = sound.IsChecked == true; prefs.Volume = volume.Value;
            ApplyOptions(); Persist(); ChangeTab(0);
        }, true), Btn("저장 데이터 초기화", () =>
        {
            if (ReviewMode || store.ReadOnly) return;
            if (MessageBox.Show(panel!, "이름, 설정, 성장 기록, 업적을 초기화할까요? 자동 실행 설정은 유지됩니다.", "까망이 초기화", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            SetDeveloper(false);
            var before = pet; pet = new Pet { X = before.X, Y = before.Y, Rules = before.Rules };
            pet.Voice.Lines = before.Voice.Lines;
            ReadScreens(); prefs = new(); nextWeb = nextScan = 0;
            ApplyOptions(); Persist(); ChangeTab(0);
        }));
    }
    void Studio()
    {
        var section = Section(page);
        section.Children.Add(Label("촬영 전용 · 모의 거미", 18, highlight, true));
        section.Children.Add(Label("이 탭을 닫으면 실제 거미로 돌아갑니다. 촬영 기록은 저장되지 않습니다.", 13, muted));
        var read = Label(""); section.Children.Add(read);
        refreshPanel = () => read.Text = $"{pet.State}   ·   {fps:F0} FPS   ·   {size}px   ·   ×{rate}   ·   중력 {pet.Rules.Gravity:F0}\n포만 {pet.Satiety}   행복 {pet.Happiness:F0}   에너지 {pet.Energy:F0}   친밀 {pet.Bond:F0}   청결 {pet.Cleanliness:F0}\n모의 진단 {pet.Issues.Count(i => i.Status != "resolved")}   ·   속도 ×{pet.Pace}";
        var tools = Section(page);
        tools.Children.Add(Label("사냥", 16, lilac, true));
        Row(tools, Btn("벌레 1", () => Simulate(1)), Btn("벌레 10", () => Simulate(10)), Btn("모의 오류 100", () => Simulate(100)), Btn("모두 해결", SolveMocks));
        Row(tools, Btn("모의 오류 지우기", () => pet.Mode(false)), Btn("거미줄 만들기", pet.BuildWeb), Btn("위치 초기화", Reset));
        tools.Children.Add(Label("동작과 표정", 16, lilac, true));
        Action[] faces = [pet.Stroke, () => pet.Care(Behavior.Angry), () => pet.Care(Behavior.Sulk), () => pet.Shock = 2];
        Row(tools, Btn("무작위", () => faces[Random.Shared.Next(faces.Length)]()), Btn("행복", faces[0]), Btn("화남", faces[1]), Btn("삐짐", faces[2]), Btn("놀람", faces[3]));
        Row(tools, Btn("점프", pet.Jump), Btn("잠자기", () => pet.Care(Behavior.Sleep)), Btn("몸단장", () => pet.Care(Behavior.Groom)), Btn("충돌 영역", () => pet.ShowBounds = !pet.ShowBounds));
        var controls = Section(page);
        controls.Children.Add(Label("크기와 물리", 16, lilac, true));
        Row(controls, sizes.Select(s => Btn(s + "px", () => ResizePet(s))).ToArray());
        Row(controls, Label("중력   "), Btn("낮게", () => pet.Rules = pet.Rules with { Gravity = 600 }), Btn("기본", () => pet.Rules = original!.Rules), Btn("높게", () => pet.Rules = pet.Rules with { Gravity = 2600 }));
        Row(controls, Label("배속   "), Btn("×0.5", () => rate = .5), Btn("×1", () => rate = 1), Btn("×2", () => rate = 2));
        Row(controls, Label("보행   "), Btn("느리게", () => { pet.Rest = false; pet.Pace = .5; }), Btn("보통", () => { pet.Rest = false; pet.Pace = 1; }), Btn("빠르게", () => { pet.Rest = false; pet.Pace = 2; }));
    }
}
