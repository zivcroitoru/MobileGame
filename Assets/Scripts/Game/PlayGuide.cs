using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PawPathUIFactory;

public partial class PawPathUI
{
    private const string SwipeSeen = "guide_launch";
    private const string DiveSeen = "guide_smash";
    private const string MagnetSeen = "guide_magnet", SlowSeen = "guide_slow";
    private string BoosterSeen => UsesMagnet ? MagnetSeen : SlowSeen;
    private RectTransform _intro, _finger, _slideTitle, _shopTab, _airTip;
    private CanvasGroup _introAlpha;
    private float _demoClock, _airTime, _lessonSpeed;
    private bool _launched, _teachDive;

    private void BuildLesson()
    {
        int level = ScreenFlow.CurrentLevel;
        _intro = Stretch("Before launch", _safeArea);
        _introAlpha = _intro.gameObject.AddComponent<CanvasGroup>();
        _slideTitle = Banner(_intro, CourseBook.Current.Name, TopLeft, 324, -293, 587, 96, 7);
        _shopTab = Place("Shop", _intro, new Vector2(1, .43f), -87, 0, 203, 105);
        ButtonOn(_shopTab, "Secondary").onClick.AddListener(ShowUpgrades);
        var store = Icon(_shopTab, "Store", Center, -8, 90, 127, 127);
        var trim = store.gameObject.AddComponent<Outline>();
        trim.effectColor = Color.white;
        trim.effectDistance = new Vector2(6, 6);
        Headline(_shopTab, "SHOP", 48, Center, -5, -4, 165, 62);
        bool teachLaunch = level == 1 && Services.Save.GetInt(SwipeSeen) == 0;
        _teachDive = level == 1 && Services.Save.GetInt(DiveSeen) == 0;
        float y = teachLaunch ? 242 : 198;
        var tip = Place("Launch hint", _intro, Bottom, 0, y, 784, 207);
        if (teachLaunch)
        {
            Plate(tip, 0, 15, 686, 270, PawArt.ColorOf(0x17103C, .62f), 45);
            for (int i = 0; i < 5; i++)
            {
                float r = 12 + 3 * i;
                Icon(tip, "Gloss", Center, -123 + i * 47, 19 + i * 20, r, r);
            }
            Icon(tip, "Spark", Center, 123, 127, 145, 145).color = Gold;
            _finger = Icon(tip, "Touch", Center, -103, 3, 126, 126).rectTransform;
            _finger.localRotation = Quaternion.Euler(0, 0, 19);
            Headline(tip, "SWIPE TO JUMP", 66, Center, 0, -70, 710, 84);
        }
        else
        {
            string title = level switch
            {
                1 => "Hop the walls",
                2 => "Dash through bricks",
                3 => "Ride up, dash out",
                4 => "Dodge the spinners",
                _ => "Smash your way down"
            };
            Headline(tip, title, 67, Center, 0, 0, 837, 100);
        }
        if (_booster && Services.Save.GetInt(BoosterSeen) == 0)
            BoosterInfo(UsesMagnet, false);
    }

    private void BoosterInfo(bool magnet, bool fromShop)
    {
        if (!fromShop) FreezeCourse();
        var area = _dialogs.Overlay("Booster", 1);
        Backdrop(area, 0x5521BE);
        var card = Place("Booster reveal", area, Center, 0, 0, 860, 1250);
        var heading = Place("Booster name", card, Center, 0, 536, 756, 144);
        heading.localRotation = Quaternion.Euler(0, 0, 5);
        Plate(heading, 0, -8, 775, 163, Navy, 39);
        Plate(heading, 0, 0, 756, 144, BlueButton, 32);
        Plate(heading, 0, 0, 743, 131, Color.white, 26, "Gloss");
        Label(heading, magnet ? "FISH MAGNET" : "SLOW MOTION", 95, Navy, Center, 0, 4, 700, 115);
        var tag = Place("Unlock", heading, Center, 0, -102, 428, 76);
        Plate(tag, 0, -6, 436, 85, Navy, 24);
        Plate(tag, 0, 0, 428, 76, GreenButton, 19, "Gloss");
        Label(tag, fromShop ? (magnet ? "LEVELS 2 & 3" : "LEVELS 4 & 5") : "NEW BOOST", 48, Navy, Center, 0, 0, 408, 67);

        Plate(card, 0, 108, 471, 471, Navy, 236);
        Plate(card, 0, 114, 455, 455, PawArt.ColorOf(0xFFF5DF), 228, "Gloss");
        Icon(card, "Rim", Center, 0, 114, 458, 458).color = Gold;
        var hero = Icon(card, magnet ? "Magnet" : "Clock", Center, 0, 114, 332, 332).rectTransform;
        hero.localRotation = Quaternion.Euler(0, 0, magnet ? 7 : -12);
        if (magnet)
        {
            StartCoroutine(AttractFish(Icon(card, "Fish", Center, -360, -109, 133, 133).rectTransform));
        }
        for (int i = 0; i < 4; i++)
            Icon(card, "Sparkle", Center, i % 2 == 0 ? -297 : 284, 313 - i * 105,
                i % 3 == 0 ? 101 : 57, i % 3 == 0 ? 101 : 57).color = i % 3 == 0 ? Gold : Color.white;
        StartCoroutine(FloatingPrize(hero));
        Headline(card, magnet ? "2.5x fish range" : $"{SlowSpeed * 100:0}% speed",
            78, Center, 0, -202, 888, 114, .17f);
        Icon(card, "Touch", Center, -247, -308, 83, 83);
        Label(card, $"Tap after launch  /  {BoostDuration:0}s", 51, Color.white, Center, 42, -307, 548, 75);
        Label(card, "Free once per run", 42, Color.white, Center, 0, -383, 660, 66);
        if (fromShop)
        {
            Circle(area, "Back", "cross", TopRight, -110, -108, 132, ShowUpgrades, true);
            return;
        }
        var accept = Place("Got it", card, Center, 0, -570, 354, 155);
        var confirm = ButtonOn(accept, "Primary");
        Icon(accept, "checkmark", Center, 0, 5, 105, 105).color = LimeInk;
        confirm.onClick.AddListener(() =>
        {
            Services.Save.SetInt(BoosterSeen, 1);
            _dialogs.CloseModal();
            UnfreezeCourse();
        });
    }

    private static IEnumerator AttractFish(RectTransform fish)
    {
        var start = fish.anchoredPosition;
        for (float t = 0; fish && fish.gameObject.activeInHierarchy; t += Time.unscaledDeltaTime)
        {
            float phase = Mathf.Repeat(t * .65f, 1);
            fish.anchoredPosition = Vector2.Lerp(start, new Vector2(-68, 71), phase * phase);
            float scale = Mathf.SmoothStep(0, 1, phase * 6) * Mathf.SmoothStep(0, 1, (1 - phase) * 6);
            fish.localScale = Vector3.one * scale;
            yield return null;
        }
    }

    private static IEnumerator FloatingPrize(RectTransform hero)
    {
        for (float t = 0; hero && hero.gameObject.activeInHierarchy; t += Time.unscaledDeltaTime)
        {
            float rise = Mathf.Clamp01(t / .28f);
            hero.localScale = Vector3.one * (Mathf.SmoothStep(.2f, 1, rise) + .19f * Mathf.Sin(rise * Mathf.PI));
            hero.anchoredPosition = new Vector2(0, 114 + 14 * Mathf.Sin(t * 3.5f));
            yield return null;
        }
    }

    private void HideTip()
    {
        _launched = true;
        _settings.targetGraphic.GetComponent<Image>().sprite = Art("Pop_Pause");
        _restart.gameObject.SetActive(true);
        if (_finger) Services.Save.SetInt(SwipeSeen, 1);
        _introAlpha.blocksRaycasts = false;
        StartCoroutine(DismissIntro());
        if (_booster) _booster.gameObject.SetActive(true);
    }

    private IEnumerator DismissIntro()
    {
        for (float t = 0; t < 1; t += Time.deltaTime / .22f)
        {
            _slideTitle.anchoredPosition = new Vector2(324 - t * 689, -293);
            _shopTab.anchoredPosition = new Vector2(-87 + t * 225, 0);
            _introAlpha.alpha = 1 - t;
            yield return null;
        }
        _intro.gameObject.SetActive(false);
    }

    private void UpdateLesson()
    {
        if (!_launched)
        {
            if (!_finger) return;
            _demoClock += Time.deltaTime;
            float t = Mathf.SmoothStep(0, 1, Mathf.Repeat(_demoClock, 1.45f) / 1.08f);
            _finger.anchoredPosition = new Vector2(-99 + 239 * t, 10 + 83 * t);
            _finger.localScale = Vector3.one * Mathf.Lerp(1, .8f, t);
            return;
        }
        _charge.gameObject.SetActive(_push.CanUseAirMove);
        if (_airTime > 0)
        {
            _airTime -= Time.unscaledDeltaTime;
            if (_airTime <= 0 || !_push.CanUseAirMove) EndAirLesson();
        }
        else if (_teachDive && _goal.Course.OverHatch && _push.CanUseAirMove && _boostLeft <= 0)
        {
            _teachDive = false;
            _airTime = 1.2f;
            _lessonSpeed = Time.timeScale;
            Time.timeScale = _lessonSpeed * .35f;
            _airTip = Place("Air lesson", _safeArea, Bottom, 0, 392, 565, 114);
            Banner(_airTip, "TAP TO SMASH!", Center, 0, 0, 530, 98);
            Icon(_airTip, "Touch", Center, 237, -47, 122, 122);
            Services.Save.SetInt(DiveSeen, 1);
        }
    }

    private void OnAirMove(TapToPush3D.MidFlightActionType move, float direction)
    {
        if (!_airTip && !_teachDive) return;
        _teachDive = false;
        if (!_airTip) Services.Save.SetInt(DiveSeen, 1);
        EndAirLesson();
        Praise(move == TapToPush3D.MidFlightActionType.PounceDrop ? "Nice dive!" : "Nice dash!");
    }

    private void EndAirLesson()
    {
        if (_lessonSpeed <= 0) return;
        Time.timeScale = _lessonSpeed;
        _lessonSpeed = _airTime = 0;
        if (_airTip) _airTip.gameObject.SetActive(false);
        _airTip = null;
    }

    private void ShowGuide()
    {
        var card = _dialogs.Modal("How to play", 1188);
        GuideRow(card, 350, "Touch", "Jump", "Tap either side or swipe to aim.");
        GuideRow(card, 156, "Lightning", "In the air", "Tap to dive, swipe to dash. Each costs a move.");
        GuideRow(card, -38, "Fish", "Reach the bowl", "Get there before you run out of moves. More fish, more stars.");
        GuideRow(card, -232, "Stars", $"Bank shot   +{LevelPayout.StarBonus}", "Bounce, then catch a fish within 1.75s of launch.");
        Dismiss(card, _frozen ? PauseOptions : _dialogs.CloseModal);
        if (_frozen)
            Action(card, "Resume", "Play", true, -449, () => { _dialogs.CloseModal(); UnfreezeCourse(); }, 138);
        else
            Action(card, "Play tutorial", "Play", true, -449, PlayTutorial, 138);
    }

    private void PlayTutorial()
    {
        Services.Save.SetInts(SwipeSeen, 0, DiveSeen, 0);
        Services.Save.SetInts(MagnetSeen, 0, SlowSeen, 0);
        _flow.SelectLevel(1);
    }

    private static void GuideRow(RectTransform parent, float y, string icon, string title, string body)
    {
        Icon(parent, icon, Center, -320, y, 128, 128);
        Label(parent, title, 50, Violet, Center, 86, y + 51, 593, 68).alignment = TextAlignmentOptions.Left;
        Label(parent, body, 39, Ink, Center, 86, y - 26, 593, 101).alignment = TextAlignmentOptions.MidlineLeft;
    }
}
