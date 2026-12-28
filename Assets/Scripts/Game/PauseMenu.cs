using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using static PawPathUIFactory;

public partial class PawPathUI
{
    // Only pause an initialized, active level without another modal.
    public void PauseIfPlaying()
    {
        if (_goal != null && _screenInput != null && !_celebrating && !_frozen && !_dialogs.IsOpen)
            ShowPause();
    }

    private void ShowPause()
    {
        if (_celebrating || _frozen) return;
        FreezeCourse();
        PauseOptions();
    }

    private void PauseOptions()
    {
        var card = Box("Paused", _dialogs.Overlay("Paused", .7f), Center, 0, 0, 854, 590);
        Label(card, CourseBook.Current.Name, 69, Navy, Center, 0, 178, 765, 95);
        Action(card, "Resume", "Play", true, 16, () =>
        {
            _dialogs.CloseModal();
            UnfreezeCourse();
        }, 146);
        Circle(card, "Home", "home", Center, -269, -168, 128, _flow.Back);
        Circle(card, "Retry", "Retry", Center, -90, -168, 128, _flow.Retry);
        Circle(card, "How to play", "question", Center, 90, -168, 128, ShowGuide);
        Circle(card, "Settings", "gear", Center, 269, -168, 128, ShowAudio);
        StartCoroutine(Pop(card));
    }

    private void FreezeCourse()
    {
        if (_frozen) return;
        _frozen = true;
        _previousTimeScale = Time.timeScale;
        Time.timeScale = 0;
        if (_push != null)
        {
            _pushWasEnabled = _push.enabled;
            _push.enabled = false;
        }
    }

    private void UnfreezeCourse()
    {
        if (!_frozen) return;
        _frozen = false;
        Time.timeScale = _previousTimeScale;
        if (_push != null) _push.enabled = _pushWasEnabled;
    }
}
