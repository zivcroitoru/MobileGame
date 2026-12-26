using UnityEngine;
using UnityEngine.SceneManagement;

// Music streams independently of the short Kenney cues and survives scene changes.
public sealed class PawSound : MonoBehaviour
{
    public enum Cue { Jump, Dash, Gate, Fan, Star, Finish, Press, Land, Cushion }
    private static PawSound _instance;
    private readonly AudioClip[] _clips = new AudioClip[9];
    private readonly AudioSource[] _voices = new AudioSource[6];
    private AudioSource _music;
    private AudioSource _outgoing;
    private int _voice;
    private float _lastLanding = -1;
    private float _duckUntil;
    private const float MusicVolume = .139f;

    private bool _enabled;
    public static bool MusicOn
    {
        get => _instance._enabled;
        set
        {
            _instance._enabled = value;
            Services.Save.SetInt("music_on", value ? 1 : 0);
        }
    }

    private void Awake()
    {
        _instance = this;
        _enabled = Services.Save.GetInt("music_on", 1) == 1;
        _music = MusicChannel();
        _outgoing = MusicChannel();
        SceneManager.sceneLoaded += OnSceneLoaded;
        for (int i = 0; i < _voices.Length; i++)
        {
            _voices[i] = gameObject.AddComponent<AudioSource>();
            _voices[i].playOnAwake = false;
        }
        foreach (Cue cue in System.Enum.GetValues(typeof(Cue)))
            _clips[(int)cue] = Resources.Load<AudioClip>("PawAudio/" + cue);
    }

    private AudioSource MusicChannel()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.volume = 0;
        source.loop = true;
        source.playOnAwake = false;
        return source;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (_instance == this) _instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        int level = scene.name == "Level" ? ScreenFlow.CurrentLevel : 0;
        string track = level switch
        {
            3 or 5 => "Freefall",
            4 => "CrushingIt",
            _ => "Schmoovin"
        };
        // Keep musical time through retries and consecutive rooms with the same score.
        if (_music.clip && _music.clip.name == track) return;
        var next = Resources.Load<AudioClip>("PawAudio/" + track);
        if (!next) return;
        (_music, _outgoing) = (_outgoing, _music);
        _music.Stop();
        _music.clip = next;
        _music.volume = 0;
        _music.Play();
    }

    private void Update()
    {
        float volume = !_enabled ? 0 : Time.unscaledTime < _duckUntil ? .037f : MusicVolume;
        float fade = Time.unscaledDeltaTime * (_enabled && volume == MusicVolume ? .19f : .64f);
        _music.volume = Mathf.MoveTowards(_music.volume, volume, fade);
        _outgoing.volume = Mathf.MoveTowards(_outgoing.volume, 0, fade);
        if (_outgoing.volume <= 0 && _outgoing.isPlaying) _outgoing.Stop();
    }

    public static void Play(Cue cue, float pitch = 1)
    {
        if (_instance && Services.Settings.SoundOn) _instance.PlayCue(cue, pitch);
    }

    private void PlayCue(Cue cue, float pitch)
    {
        if (cue == Cue.Land)
        {
            if (Time.unscaledTime - _lastLanding < .16f || Time.unscaledTime < _duckUntil) return;
            _lastLanding = Time.unscaledTime;
        }
        if (cue == Cue.Finish) _duckUntil = Time.unscaledTime + 1.25f;
        float gain = cue switch
        {
            Cue.Jump => .58f, Cue.Dash => .31f, Cue.Land => .24f, Cue.Gate => .35f,
            Cue.Fan => .18f, Cue.Star => .45f, Cue.Finish => .57f, Cue.Press => .26f, _ => .42f
        };
        var source = _voices[_voice++ % _voices.Length];
        source.pitch = pitch;
        source.PlayOneShot(_clips[(int)cue], gain);
    }
}
