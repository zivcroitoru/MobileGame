using System;
using UnityEngine;

public class LevelResultController : MonoBehaviour
{
    public event Action<bool, LevelPayout> Finished;
    private bool _finished;

    public void Win() => Win(0);
    public void Win(int stars, int bankShots = 0) => Finish(true, stars, bankShots);
    public void Lose() => Finish(false, 0, 0);

    private void Finish(bool won, int stars, int bankShots)
    {
        if (_finished) return;
        _finished = true;

        var progress = new PlayerProgress(Services.Save, Services.Config.Economy);
        var payout = won
            ? progress.Complete(ScreenFlow.CurrentLevel, CourseBook.Count, stars, bankShots)
            : progress.Lose();
        if (won) Services.Haptics?.Play(Haptic.Win);
        Finished?.Invoke(won, payout);
    }
}
