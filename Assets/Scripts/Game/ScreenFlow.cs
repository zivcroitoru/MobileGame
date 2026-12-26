using UnityEngine;
using UnityEngine.SceneManagement;

public class ScreenFlow : MonoBehaviour
{
    public static int CurrentLevel { get; private set; } = 1;
    public static int UnlockedLevel => Mathf.Clamp(Services.Save.GetInt(PlayerProgress.UnlockedKey, 1), 1, CourseBook.Count);

    private bool _loading;

    public void Play() => LoadLevel(UnlockedLevel);
    public void SelectLevel(int level) => LoadLevel(Mathf.Clamp(level, 1, UnlockedLevel));
    public void Retry() => LoadLevel(CurrentLevel);
    public void NextLevel()
    {
        if (CurrentLevel == CourseBook.Count) Back();
        else SelectLevel(CurrentLevel + 1);
    }
    public void Back() => Load("Home");

    private void LoadLevel(int level)
    {
        if (_loading) return;
        CurrentLevel = level;
        Load("Level");
    }

    private void Load(string scene)
    {
        if (_loading) return;
        _loading = true;
        SceneManager.LoadScene(scene);
    }
}
