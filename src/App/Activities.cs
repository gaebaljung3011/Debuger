using System.Windows.Controls;
using Companion;

partial class Desktop
{
    void Activities()
    {
        var rules = new List<Action>();
        Button ActionButton(string text, Action command, Func<bool> allowed)
        {
            var b = Btn(text, () => { if (allowed()) command(); refreshPanel?.Invoke(); });
            rules.Add(() => b.IsEnabled = allowed());
            return b;
        }
        bool Idle() => !pet.Paused && !pet.Held && pet.Phase == HuntPhase.Idle;
        bool Feed() => Idle() && !pet.Developer && !pet.Hanging && pet.Path == Route.Free;
        bool Silk() => pet.UseSilk && !pet.Paused && !pet.Held;
        var care = Section(page);
        var state = Label("", 16, highlight, true); care.Children.Add(state);
        var sleep = ActionButton("재우기", () => pet.Care(pet.Sleeping ? Behavior.Free : Behavior.Sleep), () => pet.CanCare);
        Row(care, Btn("쓰다듬기", pet.Stroke), Btn("점프", pet.Jump),
            ActionButton("놀아 주기", () => pet.Care(Behavior.Chase), () => pet.CanCare && !pet.Rest),
            ActionButton("몸단장", () => pet.Care(Behavior.Groom), () => pet.CanCare), sleep);
        var food = Section(page);
        food.Children.Add(Label("먹이와 고치", 17, highlight, true));
        var hint = Label("", 13, muted); food.Children.Add(hint);
        string[] names = ["초파리", "개미", "모기", "딱정벌레", "황금벌레", "일반 벌레"];
        var choices = names.Select((name, i) => ActionButton(name, () => pet.Feed((Insect)i, size), Feed)).ToArray();
        foreach (var choice in choices) choice.Width = 124;
        Row(food, choices);
        var save = ActionButton("", () => pet.SaveNext = !pet.SaveNext, () => Feed() && pet.UseSilk && pet.Stored == null);
        Row(food, save, ActionButton("보관 고치 먹기", () => pet.Feed(default, size, true), () => Feed() && pet.UseSilk && pet.Stored != null),
            ActionButton("사냥 취소", pet.CancelHunt, () => pet.Phase != HuntPhase.Idle));
        var web = Section(page);
        web.Children.Add(Label("거미줄", 17, highlight, true));
        Row(web, ActionButton("모서리에 만들기", pet.BuildWeb, () => Silk() && pet.Webs < pet.WebLimit),
            ActionButton("매달리기", () => pet.Hang(Area.Top, size), Silk),
            ActionButton("매달려 낮잠", () => pet.Hang(Area.Top, size, true), Silk));
        Row(web, ActionButton("흔들기", pet.PushSwing, () => pet.Hanging),
            ActionButton("올라가기", () => pet.ReelBy(-size), () => pet.Hanging),
            ActionButton("내려가기", () => pet.ReelBy(size), () => pet.Hanging),
            ActionButton("줄 놓기", pet.LetGo, () => pet.Hanging));
        Row(web, Btn("거미줄과 보관 고치 모두 제거", () =>
        {
            if (System.Windows.MessageBox.Show(panel!, "거미줄과 보관한 고치를 모두 지울까요?", "거미줄 제거", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning, System.Windows.MessageBoxResult.No) == System.Windows.MessageBoxResult.Yes) pet.ClearWebs();
        }));
        var move = Section(page);
        move.Children.Add(Label("이동과 위치", 17, highlight, true));
        var rest = Btn("", () => pet.Rest = !pet.Rest);
        Row(move, Btn("왼쪽 벽 타기", () => pet.Climb(-1)), Btn("오른쪽 벽 타기", () => pet.Climb(1)), Btn("내려오기", pet.CancelRoute));
        Row(move, rest, Btn("위치 초기화", Reset), ActionButton("다음 모니터", NextMonitor, () => pet.World.Areas.Length > 1));
        var play = Section(page);
        play.Children.Add(Label("표정과 시간", 17, highlight, true));
        Row(play, Btn("놀라기", () => pet.Shock = 2), Btn("화내기", () => pet.Care(Behavior.Angry)), Btn("삐지기", () => pet.Care(Behavior.Sulk)),
            Btn("말풍선 미리보기", () => pet.Voice.Say("throw", pet.Time, true)));
        Row(play, Label("시간 배속   "), Btn("×0.5", () => rate = .5), Btn("×1", () => rate = 1), Btn("×2", () => rate = 2));
        refreshPanel = () =>
        {
            state.Text = $"{pet.Profile.Name}   ·   {pet.State}    ×{rate}";
            hint.Text = pet.Developer ? "개발자 모드에서는 코드 오류를 사냥해요." : Feed() ? "먹이를 선택하면 사냥을 시작해요." : "사냥을 마치고 바닥에 있을 때 먹이를 줄 수 있어요.";
            sleep.Content = pet.Sleeping ? "깨우기" : "재우기";
            save.Content = pet.SaveNext ? "보관 예약 취소" : "다음 고치 보관";
            rest.Content = pet.Rest ? "자율 이동" : "제자리 모드";
            foreach (var rule in rules) rule();
        };
    }
}
