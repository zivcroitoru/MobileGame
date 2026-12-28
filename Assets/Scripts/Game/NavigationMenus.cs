using UnityEngine;
using UnityEngine.UI;
using static PawPathUIFactory;

public partial class PawPathUI
{
    private Button _reminderToggle;
    private Image _reminderFace;
    private TMPro.TMP_Text _reminderState, _reminderHint;
    private bool _requestingReminders;

    private void ShowAudio()
    {
        var card = Box("Settings", _dialogs.Overlay("Settings", .7f), Center, 0, 0, 792, 968);
        Label(card, "Settings", 78, Navy, Center, 0, 374, 606, 108);
        Dismiss(card, () => { _dialogs.CloseModal(); if (_frozen) PauseOptions(); });
        SoundSwitch(card, -165, "Sound", Services.Settings.SoundOn, value => Services.Settings.SoundOn = value);
        SoundSwitch(card, 165, "Music", PawSound.MusicOn, value => PawSound.MusicOn = value);
        VibrationSwitch(card);
        var row = Place("Reminders", card, Center, 0, -220, 605, 144);
        _reminderFace = Plate(row, 0, 0, 605, 144, Color.white, 48);
        Icon(row, "Clock", Center, -235, 0, 92, 92);
        Label(row, "Reminders", 51, Navy, Center, -30, 0, 295, 72);
        _reminderState = Label(row, "", 46, Muted, Center, 206, 0, 136, 72);
        _reminderHint = Label(card, "", 32, Muted, Center, 0, -323, 704, 52);
        _reminderToggle = TapArea(row, ToggleReminders);
        RefreshReminders();

        var credits = Place("Credits", card, Center, 0, -402, 380, 123);
        Icon(credits, "information", Center, -95, 0, 92, 92).color = Violet;
        Label(credits, "Credits", 47, Violet, Center, 28, 0, 197, 75);
        TapArea(credits, ShowCredits);
        StartCoroutine(Pop(card));
    }

    private static void SoundSwitch(RectTransform card, float x, string title, bool on, System.Action<bool> set)
    {
        var toggle = Place(title, card, Center, x, 174, 275, 264);
        var face = Plate(toggle, 0, 0, 275, 264, Color.white, 56);
        var icon = Icon(toggle, title == "Sound" ? "SoundOn" : "musicOn", Center, 0, 50, 131, 131);
        var state = Label(toggle, "", 46, Navy, Center, 0, -66, 245, 76);
        void Refresh()
        {
            icon.sprite = Art(title == "Music" ? "Pop_musicOn" : on ? "Pop_SoundOn" : "Pop_SoundOff");
            face.color = PawArt.ColorOf(on ? 0xCBF7DC : 0xECE9F6);
            icon.color = state.color = on ? PawArt.ColorOf(0x087657) : Muted;
            state.text = on ? "ON" : "OFF";
        }
        Refresh();
        TapArea(toggle, () => { on = !on; set(on); Refresh(); });
    }

    private static void VibrationSwitch(RectTransform card)
    {
        var row = Place("Vibration", card, Center, 0, -52, 605, 144);
        var face = Plate(row, 0, 0, 605, 144, Color.white, 48);
        Icon(row, "Touch", Center, -235, 0, 92, 92);
        Label(row, "Vibration", 51, Navy, Center, -30, 0, 295, 72);
        var state = Label(row, "", 46, Muted, Center, 206, 0, 136, 72);
        void Refresh()
        {
            bool on = Services.Settings.VibrationOn;
            face.color = PawArt.ColorOf(on ? 0xCBF7DC : 0xECE9F6);
            state.color = on ? PawArt.ColorOf(0x087657) : Muted;
            state.text = on ? "ON" : "OFF";
        }
        Refresh();
        TapArea(row, () =>
        {
            Services.Settings.VibrationOn = !Services.Settings.VibrationOn;
            Refresh();
        });
    }

    private void OnApplicationFocus(bool focused)
    {
        if (focused && _reminderToggle) RefreshReminders();
    }

    private void RefreshReminders(bool denied = false)
    {
        if (!_reminderToggle) return;
        _reminderToggle.interactable = !_requestingReminders;
        if (_requestingReminders)
        {
            _reminderState.text = "...";
            _reminderHint.text = "";
            return;
        }

        bool on = Services.Settings.RemindersOn;
        if (on && !Services.Notifications.CanPostReminders)
        {
            DisableReminders();
            on = false;
            denied = true;
        }
        _reminderFace.color = PawArt.ColorOf(on ? 0xCBF7DC : 0xECE9F6);
        _reminderState.color = on ? PawArt.ColorOf(0x087657) : Muted;
        _reminderState.text = on ? "ON" : "OFF";
        _reminderHint.text = denied ? "Allow notifications in Android settings, then try again." : "";
    }

    private void ToggleReminders()
    {
        if (_requestingReminders) return;
        if (Services.Settings.RemindersOn)
        {
            DisableReminders();
            RefreshReminders();
            return;
        }
        StartCoroutine(EnableReminders());
    }

    private static void DisableReminders()
    {
        Services.Settings.RemindersOn = false;
        Services.Notifications.CancelAll();
    }

    private System.Collections.IEnumerator EnableReminders()
    {
        _requestingReminders = true;
        RefreshReminders();
        yield return Services.Notifications.AskForPermission();
        _requestingReminders = false;
        RefreshReminders(!Services.Settings.RemindersOn);
    }

    private void ShowCredits()
    {
        var card = Box("Credits", _dialogs.Overlay("Credits", .7f), Center, 0, 0, 851, 836);
        Dismiss(card, ShowAudio);
        Label(card, "Credits", 78, Navy, Center, 0, 303, 664, 114);
        Label(card, "Music by Abstraction", 53, Ink, Center, 0, 167, 753, 74);
        Label(card, "Schmoovin, Freefall & Crushing It\nTallbeard Studios  /  CC0", 42, Muted, Center, 0, 58, 766, 130);
        Label(card, "Kenney UI & sounds\nPhosphor Icons", 43, Muted, Center, 0, -107, 754, 135);
        Action(card, "Music pack", "musicOn", false, -282, () =>
            Application.OpenURL("https://tallbeard.itch.io/music-loop-bundle"), 139);
        StartCoroutine(Pop(card));
    }

    private void ShowLevels()
    {
        var card = _dialogs.Modal("Levels", _celebrating ? 1320 : 1176);
        for (int i = 0; i < CourseBook.Count; i++)
        {
            int level = i + 1;
            var course = CourseBook.All[i];
            bool open = level <= ScreenFlow.UnlockedLevel;
            var row = Place(course.Name, card, Center, 0, (_celebrating ? 414 : 342) - 193 * i, 785, 160);
            var button = ButtonOn(row, "Secondary");
            button.targetGraphic.color = open ? course.Wall : PawArt.ColorOf(0x8087AD);
            button.interactable = open;
            button.onClick.AddListener(() => _flow.SelectLevel(level));
            StagePreview(row, level, -269, 5, 196, 120, open);
            Headline(row, course.Name, 52, Center, 62, open ? 35 : 5, 448, 72, .21f);
            if (open)
            {
                int best = Services.Save.GetInt(PlayerProgress.BestKey(level), 0);
                StarRow(row, 62, -29, best, 58);
            }
            Icon(row, open ? "Next" : "Locks", Center, 325, 5, 86, 86);
        }
        if (_celebrating) Circle(card, "Home", "home", Center, 0, -538, 135, _flow.Back);
        else Dismiss(card, _dialogs.CloseModal);
    }

    private void ShowUpgrades()
    {
        if (_goal) FreezeCourse();
        new UpgradeMenu(this, _dialogs, _lost ? ShowLost : OnShopClosed, BoosterInfo).Show();
    }

    private void OnShopClosed()
    {
        _coins.Refresh();
        if (!_goal) return;
        _goal.RefreshMoves();
        UnfreezeCourse();
    }
}
