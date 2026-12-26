using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeShop : MonoBehaviour
{
    private PlayerProgress _progress;
    private Button _buy;
    private Image _edge;
    private TMP_Text _tier, _before, _after, _verb, _price, _status;
    private CoinCounter _wallet;

    public void Bind(Button button, Image edge, CoinCounter wallet, TMP_Text tier, TMP_Text before,
        TMP_Text after, TMP_Text verb, TMP_Text price, TMP_Text status)
    {
        _progress = new PlayerProgress(Services.Save, Services.Config.Economy);
        _edge = edge;
        _buy = button;
        _buy.onClick.AddListener(Buy);
        _wallet = wallet;
        _tier = tier;
        _before = before;
        _after = after;
        _verb = verb;
        _price = price;
        _status = status;
        Refresh(false);
    }

    public void Buy()
    {
        if (!_progress.TryUpgrade()) return;
        _wallet.Refresh();
        PawSound.Play(PawSound.Cue.Star);
        Refresh(true);
    }

    private void Refresh(bool purchased)
    {
        int level = _progress.Upgrade;
        int coins = _progress.Coins;
        int price = _progress.Price;
        _tier.text = level > 0 ? $"Permanent   Lv. {level}" : "Permanent";
        _before.text = _progress.BaseWin(level).ToString("N0");
        _after.text = price > 0 ? _progress.BaseWin(level + 1).ToString("N0") : "MAX";
        _buy.interactable = price > 0 && coins >= price;
        _edge.color = _buy.interactable ? PawArt.ColorOf(0x4DA111) : PawArt.ColorOf(0x717BA0);
        _buy.targetGraphic.color = _buy.interactable ? PawPathUIFactory.GreenButton : Color.white;
        _verb.color = _price.color = _buy.interactable ? PawPathUIFactory.LimeInk : PawPathUIFactory.Navy;
        _price.text = price > 0 ? price.ToString("N0") : "MAX";
        float offset = _buy.interactable && !purchased ? -174 : -145;
        ((RectTransform)_buy.transform).anchoredPosition = new Vector2(0, offset);
        _status.color = purchased ? PawArt.ColorOf(0x087651) : PawPathUIFactory.Muted;
        _status.text = purchased ? $"Upgraded!  {_progress.BaseWin(level):N0} per win" :
            price > coins ? $"Need {price - coins:N0} more" : "";
    }
}
