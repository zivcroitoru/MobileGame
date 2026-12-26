using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static PawPathUIFactory;

public partial class PawPathUI
{
    private const float BoostDuration = 5f;
    internal const float SlowSpeed = .48f;
    private Image[] _stars;
    private int _starCount, _banks;
    private TMP_Text _praise;
    private float _praiseTime;
    private bool _celebrating;
    private Button _booster;
    private TMP_Text _boostText;
    private Image _boostBar;
    private float _boostLeft;
    private float _normalSpeed;
    private bool UsesMagnet => ScreenFlow.CurrentLevel <= 3;
    private string BoostIcon => UsesMagnet ? "Magnet" : "Clock";
    private RectTransform _pin;
    private Button _settings, _restart;
    private Image _charge;
    private TMP_Text _moveText;
    private RectTransform _movePad;
    private int _movesShown = -1;
    private bool _lost;
    private int _consolation;

    private void BuildHud()
    {
        _push = _goal.CatPelvis.GetComponentInParent<TapToPush3D>();
        _goal.Result.Finished += ShowResult;
        _coins = BuildWallet(_safeArea);
        _settings = GlyphButton(_safeArea, "Pause", "gear", TopLeft, 85, -98);
        _settings.onClick.AddListener(ShowPause);
        _restart = GlyphButton(_safeArea, "Restart", "Retry", TopLeft, 218, -98);
        _restart.onClick.AddListener(_flow.Retry);
        _restart.gameObject.SetActive(false);

        _track = Place("Course progress", _safeArea, Top, 0, -99, 293, 81);
        Picture(_track, "Pill", PawArt.ColorOf(0x231340, .49f));
        Headline(_track, $"LEVEL {ScreenFlow.CurrentLevel}", 52, Center, 0, 6, 264, 65);
        var bar = Place("Progress track", _track, Center, 0, -30, 197, 9);
        Picture(bar, "Pill", PawArt.ColorOf(0x080828, .68f)).pixelsPerUnitMultiplier = 14;
        _progress = Picture(Stretch("Progress fill", bar), "Pill", PawArt.ColorOf(0x79FCFF));
        _progress.rectTransform.anchorMax = Vector2.up;
        _progress.rectTransform.pivot = new Vector2(0, .5f);
        _progress.pixelsPerUnitMultiplier = 14;
        _stars = StarRow(_track, 0, -69, 0, 55);

        _pin = Place("Goal", _safeArea, Bottom, 0, 0, 106, 106);
        Plate(_pin, 0, -2, 109, 109, Navy, 56);
        Plate(_pin, 0, 0, 99, 99, Color.white, 50, "Gloss");
        Icon(_pin, "Flag", Center, 0, 2, 74, 74);
        bool climb = CourseBook.Current.Climb;
        Icon(_pin, climb ? "arrowUp" : "arrowDown", Center, 0, climb ? 64 : -64, 54, 54);
        _praise = Headline(_safeArea, "", 76, Center, 0, 300, 748, 136, .32f);
        _praise.rectTransform.localRotation = Quaternion.Euler(0, 0, 7);
        _charge = Icon(_safeArea, "Lightning", TopLeft, 147, -207, 68, 68);
        _charge.gameObject.SetActive(false);
        _movePad = Place("Moves left", _safeArea, TopRight, -162, -205, 231, 88);
        Plate(_movePad, 0, 0, 231, 88, PawArt.ColorOf(0x231340, .72f), 44);
        _moveText = Headline(_movePad, "", 68, Center, -62, 3, 100, 90, .2f);
        Headline(_movePad, "MOVES", 38, Center, 44, 2, 120, 60, .2f);
        UpdateMoves();
        if (ScreenFlow.CurrentLevel > 1) BuildBooster();
        BuildLesson();
        _push.FirstSwipePerformed += HideTip;
        _push.MidFlightActionTriggered += OnAirMove;
        UpdateProgress();
    }

    private void BuildBooster()
    {
        var pad = Place("Booster", _safeArea, Bottom, 0, 140, 264, 139);
        _booster = ButtonOn(pad, "Secondary");
        _booster.targetGraphic.color = Violet;
        _booster.onClick.AddListener(UseBooster);
        Plate(pad, -57, 9, 105, 105, Color.white, 53);
        Icon(pad, BoostIcon, Center, -57, 9, 110, 110);
        _boostText = Headline(pad, "x1", 60, Center, 55, 10, 114, 78, .18f);
        _boostBar = Plate(pad, 52, -35, 94, 10, Color.white, 5);
        _boostBar.rectTransform.pivot = new Vector2(0, .5f);
        _boostBar.rectTransform.anchoredPosition = new Vector2(5, -35);
        _boostBar.enabled = false;
        pad.gameObject.SetActive(false);
    }

    private void UseBooster()
    {
        if (_frozen || _celebrating || _boostLeft > 0 || !_booster.interactable) return;
        EndAirLesson();
        _booster.interactable = false;
        var colors = _booster.colors;
        colors.disabledColor = Color.white;
        _booster.colors = colors;
        _booster.targetGraphic.color = PawArt.ColorOf(0x00BAAC);
        _normalSpeed = Time.timeScale;
        _boostLeft = BoostDuration;
        _boostBar.enabled = true;
        if (UsesMagnet) _goal.Course.MagnetActive = true;
        else Time.timeScale = _normalSpeed * SlowSpeed;
        PawSound.Play(PawSound.Cue.Fan);
        StartCoroutine(Pop(_booster.GetComponent<RectTransform>()));
    }

    private void ClearBooster()
    {
        if (_boostLeft > 0)
        {
            Time.timeScale = _normalSpeed;
            if (_goal && _goal.Course) _goal.Course.MagnetActive = false;
            _boostLeft = 0;
        }
        if (_booster) _booster.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!_progress || _frozen || _celebrating) return;
        _bestProgress = _goal.Course.Progress;
        UpdateProgress();
        UpdateLesson();
        UpdateMoves();
        if (_starCount != _goal.Course.Stars)
        {
            _starCount = _goal.Course.Stars;
            Praise(_banks < _goal.Course.BankShots ? "Bank shot!" : _starCount == 3 ? "Purrfect!" : "Yum!");
            _banks = _goal.Course.BankShots;
            for (int i = 0; i < _starCount; i++) _stars[i].color = Gold;
            StartCoroutine(Pop(_stars[_starCount - 1].rectTransform));
        }

        if (_praiseTime > 0)
        {
            _praiseTime = Mathf.Max(0, _praiseTime - Time.deltaTime);
            float t = _praiseTime / .76f;
            _praise.alpha = Mathf.Clamp01(t * 3);
            _praise.rectTransform.localScale = Vector3.one * (.95f + .18f * Mathf.Sin(t * Mathf.PI));
            _praise.rectTransform.anchoredPosition = new Vector2(0, 600 - 108 * t);
        }
        if (_boostLeft > 0)
        {
            float next = _boostLeft - Time.unscaledDeltaTime;
            if (next <= 0) ClearBooster();
            else
            {
                if (Mathf.CeilToInt(next) != Mathf.CeilToInt(_boostLeft) || _boostLeft == BoostDuration)
                    _boostText.text = $"{Mathf.CeilToInt(next)}s";
                _boostLeft = next;
                _boostBar.rectTransform.sizeDelta = new Vector2(94 * next / BoostDuration, 10);
            }
        }
    }

    private void UpdateMoves()
    {
        int left = _goal.MovesLeft;
        if (left == _movesShown) return;
        _movesShown = left;
        _moveText.text = left.ToString();
        _moveText.color = left <= 3 ? PawArt.ColorOf(0xFF6F86) : Color.white;
        if (!_launched || left > 3) return;
        StartCoroutine(Pop(_movePad));
        if (left == 1) Praise("Last move!");
    }

    private void ShowLost()
    {
        var card = _dialogs.Modal("Out of moves", 860);
        Label(card, $"{_bestProgress * 100:0}% of the way", 68, Navy, Center, 0, 262, 760, 92);
        Icon(card, "Token", Center, -83, 142, 98, 98);
        Label(card, $"+{_consolation:N0}", 68, Ink, Center, 51, 142, 201, 86);
        Action(card, "Retry", "Retry", true, -8, _flow.Retry, 146);
        Action(card, "More moves", "Store", false, -169, ShowUpgrades);
        Action(card, "Home", "home", false, -311, _flow.Back);
    }

    private void Praise(string words)
    {
        _praise.text = words;
        _praiseTime = .76f;
    }

    private void UpdateProgress()
    {
        _progress.rectTransform.sizeDelta = new Vector2(197 * _bestProgress, 0);
        bool climb = CourseBook.Current.Climb;
        var target = Camera.main.WorldToViewportPoint(_goal.transform.position);
        _pin.gameObject.SetActive(_launched && !_celebrating && (climb ? target.y > 1 : target.y < 0));
        if (_pin.gameObject.activeSelf)
        {
            float x = Mathf.Clamp((target.x - .5f) * _safeArea.rect.width, -411, 411);
            if (Mathf.Abs(x) < 327) x = x < 0 ? -327 : 327;
            _pin.anchoredPosition = new Vector2(x, climb ? _safeArea.rect.height - 285 : 146);
        }
    }

    private void ShowResult(bool won, LevelPayout result)
    {
        _dialogs.CloseModal();
        EndAirLesson();
        ClearBooster();
        if (!won)
        {
            _coins.Refresh();
            FreezeCourse();
            PawSound.Play(PawSound.Cue.Gate, .7f);
            _lost = true;
            _consolation = result.Total;
            ShowLost();
            return;
        }

        _celebrating = true;
        _screenInput.blocksRaycasts = false;
        _bestProgress = 1;
        UpdateProgress();
        _praise.text = "";
        _track.gameObject.SetActive(false);
        _settings.gameObject.SetActive(false);
        _restart.gameObject.SetActive(false);
        _charge.gameObject.SetActive(false);
        _movePad.gameObject.SetActive(false);
        _intro.gameObject.SetActive(false);
        var screen = new ResultScreen(this, _dialogs, _flow, _safeArea, _coins, ShowLevels);
        screen.Show(result);
    }
}
