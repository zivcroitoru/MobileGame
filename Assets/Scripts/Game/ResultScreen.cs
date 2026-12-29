using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PawPathUIFactory;

internal sealed class ResultScreen
{
    private const string ReminderPromptShown = "reminder_prompt_shown";
    private readonly MonoBehaviour _host;
    private readonly ModalManager _dialogs;
    private readonly ScreenFlow _flow;
    private readonly RectTransform _safeArea;
    private readonly CoinCounter _coins;
    private readonly RectTransform _wallet;
    private readonly UnityEngine.Events.UnityAction _showLevels;
    private bool _adRewarded;

    public ResultScreen(MonoBehaviour host, ModalManager dialogs, ScreenFlow flow, RectTransform safeArea,
        CoinCounter coins, UnityEngine.Events.UnityAction showLevels)
    {
        _host = host;
        _dialogs = dialogs;
        _flow = flow;
        _safeArea = safeArea;
        _coins = coins;
        _wallet = (RectTransform)coins.transform;
        _showLevels = showLevels;
    }

    public void Show(LevelPayout result)
    {
        var confetti = _host.StartCoroutine(Confetti());
        var rewards = _host.StartCoroutine(RewardFlight());
        _host.StartCoroutine(ResultsAfterLanding(result, confetti, rewards));
    }

    private IEnumerator RewardFlight()
    {
        yield return new WaitForSeconds(.27f);
        for (int i = 0; i < 8; i++)
        {
            _host.StartCoroutine(FlyCoin(i));
            yield return new WaitForSeconds(.046f);
        }
        yield return new WaitForSeconds(.39f);
        _coins.Refresh();
        yield return Pop(_wallet);
    }

    private IEnumerator FlyCoin(int index)
    {
        var coin = Icon(_safeArea, "Token", Center, 0, 0, 102, 102).rectTransform;
        Vector2 start = new((index - 3.5f) * 48, 94);
        Vector2 end = _safeArea.rect.size / 2 + _wallet.anchoredPosition + Vector2.left * 98;
        Vector2 arc = new(-365 + index * 80, end.y * .81f);
        for (float t = 0; t < 1; t += Time.deltaTime * 1.98f)
        {
            coin.anchoredPosition = Vector2.Lerp(Vector2.Lerp(start, arc, t), Vector2.Lerp(arc, end, t), t);
            coin.localScale = Vector3.one * (.5f + .74f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        Object.Destroy(coin.gameObject);
    }

    private IEnumerator ResultsAfterLanding(LevelPayout result, Coroutine confetti, Coroutine rewards)
    {
        yield return new WaitForSeconds(1.22f);
        bool last = ScreenFlow.CurrentLevel == CourseBook.Count;
        var area = _dialogs.Overlay("Finish", .09f, true);
        var header = Place("Celebration", area, new Vector2(.5f, .79f), 0, 0, 960, 406);
        Icon(header, "Soft", Center, 0, 47, 1250, 674).color = PawArt.ColorOf(0xFFAC35, .34f);
        var ribbon = Place("Victory", header, Center, 0, -113, 762, 185);
        ribbon.localRotation = Quaternion.Euler(0, 0, 4);
        Picture(Stretch("Ribbon", ribbon), "Pop_Ribbon", Color.white);
        Headline(ribbon, last ? "ALL CLEAR!" : $"LEVEL {ScreenFlow.CurrentLevel} CLEAR!",
            88, Center, 0, 10, 691, 126, .26f);
        Coroutine lastStar = null;
        for (int i = 0; i < 3; i++)
        {
            bool big = i == 1;
            float size = big ? 279 : 214;
            var star = Place("Rating", header, Center, (i - 1) * 223, big ? 147 : 113, size, size);
            star.localRotation = Quaternion.Euler(0, 0, (1 - i) * 14);
            Picture(Place("Star shadow", star, Center, 0, -11, size + 9, size + 9), "Pop_Stars", Navy);
            var face = Icon(star, "Stars", Center, 0, 0, size, size);
            if (i >= result.Stars) face.color = PawArt.ColorOf(0x191A66, .59f);
            else Icon(star, "Sparkle", Center, size * .29f, size * .28f, size * .24f, size * .24f);
            lastStar = _host.StartCoroutine(Stamp(star, i * .10f));
        }

        var dock = Place("Winnings", area, Bottom, 0, 194, 978, 200);
        var payout = Place("Payout", dock, Center, 0, 336, 430, 138);
        Plate(payout, 0, 0, 414, 126, PawArt.ColorOf(0x161134, .72f), 64);
        Icon(payout, "Token", Center, -155, 0, 165, 165);
        Label(payout, $"+{result.Total:N0}", 83, Color.white, Center, 12, 3, 191, 108);
        Icon(payout, "information", Center, 151, 0, 72, 72);
        TapArea(payout, () => ShowPayout(area, result));

        var adRect = Place("Watch Ad", dock, Center, 0, 178, 660, 124);
        var adButton = ButtonOn(adRect, "Secondary", out var adEdge);
        Icon(adRect, "Token", Center, -264, 5, 84, 84);
        var adLabel = Headline(adRect, $"Watch Ad +{PlayerProgress.RewardedAdCoins} Coins",
            48, Center, 38, 6, 510, 96, .22f);
        adButton.onClick.AddListener(() => ShowRewardedAd(adButton, adEdge, adLabel));
        UpdateAdButton(adButton, adEdge, adLabel, GetAdState());
        _host.StartCoroutine(WatchAdReadiness(adButton, adEdge, adLabel));

        var play = Place(last ? "Levels" : "Continue", dock, Center, 0, 0, 584, 170);
        ButtonOn(play, "Primary").onClick.AddListener(last ? _showLevels : _flow.NextLevel);
        if (last) Icon(play, "Map", Center, -194, 8, 154, 154);
        else StagePreview(play, ScreenFlow.CurrentLevel + 1, -194, 5, 142, 121, true);
        Label(play, last ? "Levels" : $"Level {ScreenFlow.CurrentLevel + 1}",
            77, LimeInk, Center, 39, 6, 293, 105).textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        Icon(play, "Play", Center, 237, 5, 53, 53).color = LimeInk;
        Circle(dock, "Retry", "Retry", Center, -416, 0, 153, _flow.Retry);
        Circle(dock, "Home", "home", Center, 416, 0, 153, _flow.Back);
        var dockStamp = _host.StartCoroutine(Stamp(dock, .19f));
        if (Services.Save.GetInt(ReminderPromptShown) != 0) yield break;

        // Keep payout details and navigation from opening during the first reveal.
        var input = dock.gameObject.AddComponent<CanvasGroup>();
        input.interactable = false;
        input.blocksRaycasts = false;
        yield return dockStamp;
        yield return lastStar;
        yield return rewards;
        yield return confetti;
        if (area && area.gameObject.activeInHierarchy) ShowReminderPrompt(area, input);
    }

    private void ShowReminderPrompt(RectTransform area, CanvasGroup input)
    {
        // A new ModalManager overlay would destroy the victory screen.
        var prompt = Stretch("Reminder consent", area);
        Picture(Stretch("Shade", prompt), null, PawArt.ColorOf(0x160B36, .71f)).raycastTarget = true;
        var card = Box("Reminder", prompt, Center, 0, -10, 892, 640);
        Banner(card, "WANT A REMINDER?", Top, 0, -26, 758, 114, 4);
        Label(card, "Can we send you a notification\nto play again tomorrow?",
            52, Navy, Center, 0, 111, 790, 154);

        void Close()
        {
            prompt.gameObject.SetActive(false);
            Object.Destroy(prompt.gameObject);
            input.interactable = true;
            input.blocksRaycasts = true;
        }

        Action(card, "Yes, please!", null, true, -44, () =>
        {
            Close();
            _host.StartCoroutine(Services.Notifications.AskForPermission());
        }, 146);
        Action(card, "Not now", null, false, -202, Close);
        _host.StartCoroutine(Pop(card));
        Services.Save.SetInt(ReminderPromptShown, 1);
    }

    private static RewardedAdState GetAdState() =>
        Services.Ads != null ? Services.Ads.RewardedState : RewardedAdState.Unavailable;

    private IEnumerator WatchAdReadiness(Button adButton, Image adEdge, TMP_Text adLabel)
    {
        while (adButton)
        {
            UpdateAdButton(adButton, adEdge, adLabel, GetAdState());
            yield return null;
        }
    }

    private void ShowRewardedAd(Button adButton, Image adEdge, TMP_Text adLabel)
    {
        if (_adRewarded || Services.Ads == null || !Services.Ads.IsRewardedReady) return;
        Services.Ads.ShowRewarded(() => OnAdRewarded(adButton, adEdge, adLabel));
        UpdateAdButton(adButton, adEdge, adLabel, GetAdState());
    }

    private void OnAdRewarded(Button adButton, Image adEdge, TMP_Text adLabel)
    {
        if (_adRewarded) return;
        _adRewarded = true;

        var progress = new PlayerProgress(Services.Save, Services.Config.Economy);
        progress.AddCoins(PlayerProgress.RewardedAdCoins);

        var counter = _coins ? _coins : Object.FindAnyObjectByType<CoinCounter>();
        if (counter) counter.Refresh();
        if (_host && _wallet) _host.StartCoroutine(Pop(_wallet));
        PawSound.Play(PawSound.Cue.Star);
        if (adButton) UpdateAdButton(adButton, adEdge, adLabel, GetAdState());
    }

    private void UpdateAdButton(Button adButton, Image adEdge, TMP_Text adLabel, RewardedAdState state)
    {
        bool canWatch = !_adRewarded && state == RewardedAdState.Ready;
        adButton.interactable = canWatch;
        adEdge.color = canWatch ? PawArt.ColorOf(0x394FC9) : PawArt.ColorOf(0x717BA0);
        adButton.targetGraphic.color = canWatch ? BlueButton : Color.white;
        if (_adRewarded)
        {
            adLabel.text = $"+{PlayerProgress.RewardedAdCoins} Coins Claimed!";
            return;
        }

        adLabel.text = state switch
        {
            RewardedAdState.Showing => "Watching Ad...",
            RewardedAdState.Ready => $"Watch Ad +{PlayerProgress.RewardedAdCoins} Coins",
            RewardedAdState.Loading => "Loading Ad...",
            _ => "Ad Unavailable"
        };
    }

    private static IEnumerator Stamp(RectTransform target, float delay)
    {
        target.localScale = Vector3.zero;
        while (delay > 0) { delay -= Time.unscaledDeltaTime; yield return null; }
        if (!target) yield break;
        for (float t = 0; t < 1 && target; t += Time.unscaledDeltaTime * 4)
        {
            float d = t - 1;
            target.localScale = Vector3.one * (1 + d * d * (2.5f * d + 1.5f));
            yield return null;
        }
        if (target) target.localScale = Vector3.one;
    }

    private void ShowPayout(RectTransform area, LevelPayout result)
    {
        var detail = Stretch("Reward details", area);
        void Close() { detail.gameObject.SetActive(false); Object.Destroy(detail.gameObject); }
        Picture(Stretch("Shade", detail), null, PawArt.ColorOf(0x160B36, .71f));
        TapArea(Stretch("Dismiss", detail), Close);
        float height = 458 + (result.BankPay > 0 ? 126 : 0) + (result.Upgrade > 0 ? 126 : 0);
        var panel = Box("Reward", detail, Center, 0, 0, 721, height);
        Icon(panel, "Token", Top, -106, -93, 147, 147);
        Label(panel, $"+{result.Total:N0}", 88, Navy, Top, 50, -94, 222, 106);
        float y = -229;
        void Row(string icon, string source, int amount)
        {
            if (amount <= 0) return;
            Icon(panel, icon, Top, -239, y, 93, 93);
            Label(panel, source, 49, Muted, Top, -14, y, 315, 82).alignment = TMPro.TextAlignmentOptions.Left;
            Label(panel, $"+{amount:N0}", 55, Navy, Top, 206, y, 178, 86).alignment = TMPro.TextAlignmentOptions.Right;
            y -= 126;
        }
        Row("Win", "Win", result.Base);
        Row("Stars", "Stars", result.StarPay);
        Row("Fish", "Bank shots", result.BankPay);
        Row("Token", "Upgrade", result.Upgrade);
        Dismiss(panel, Close);
        _host.StartCoroutine(Pop(panel));
    }

    private IEnumerator Confetti()
    {
        var burst = Place("Confetti", _safeArea, Center, 0, 0, 0, 0);
        var pieces = new RectTransform[56];
        var velocity = new Vector2[pieces.Length];
        Color[] colors = { Gold, Mint, Color.white, PawArt.ColorOf(0xFF638B), PawArt.ColorOf(0x6ADFFF) };
        for (int i = 0; i < pieces.Length; i++)
        {
            pieces[i] = Place("Ribbon", burst, Center, 0, -240, Random.Range(13, 28), Random.Range(25, 45));
            Picture(pieces[i], "Card", colors[i % colors.Length]);
            velocity[i] = new Vector2(Random.Range(-800, 800), Random.Range(890, 2230));
        }
        for (float t = 0; t < 1.7f; t += Time.deltaTime)
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].anchoredPosition = velocity[i] * t - Vector2.up * (240 + 1500 * t * t);
                pieces[i].localRotation = Quaternion.Euler(0, 0, i * 40 + t * 380);
                pieces[i].localScale = new Vector3(Mathf.Cos(t * 11 + i), 1, 1);
            }
            yield return null;
        }
        Object.Destroy(burst.gameObject);
    }
}
