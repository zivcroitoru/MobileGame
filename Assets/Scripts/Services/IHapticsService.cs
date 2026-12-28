public enum Haptic
{
    Tap,
    Launch,
    Win
}

public interface IHapticsService
{
    void Play(Haptic kind);
}