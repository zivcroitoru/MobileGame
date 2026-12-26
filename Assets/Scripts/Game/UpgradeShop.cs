using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One permanent upgrade card: either extra moves per level or extra coins per win.
public class UpgradeShop : MonoBehaviour
{
    private PlayerProgress _progress;
    private bool _moves;
    private Button _buy;
    private Image _edge;
    private TMP_Text _tier, _before, _after, _verb, _price;
    private CoinCounter _wallet;

    public void Bind(bool moves, Button button, Image edge, CoinCounter wallet, TMP_Text tier,
        TMP_Text before, TMP_Text after, TMP_Text verb, TMP_Text price)
    {
        _progress = new PlayerProgress(Services.Save, Services.Config.Economy);
        _moves = moves;
        _edge = edge;
        _buy = button;
        _buy.onClick.AddListener(Buy);
        _wallet = wallet;
        _tier = tier;
        _before = before;
        _after = after;
        _verb = verb;
        _price = price;
        Refresh();
    }

    public void Buy()
    {
        if (!(_moves ? _progress.TryUpgradeMoves() : _progress.TryUpgrade())) return;
        _wallet.Refresh();
        PawSound.Play(PawSound.Cue.Star);
        // Both cards spend the same coins, so the other one may no longer be affordable.
        foreach (var card in transform.parent.GetComponentsInChildren<UpgradeShop>()) card.Refresh();
    }

    private string Amount(int tier) => _moves ? $"+{_progress.ExtraMoves(tier)}" : _progress.BaseWin(tier).ToString("N0");

    private void Refresh()
    {
        int level = _moves ? _progress.MoveTier : _progress.Upgrade;
        int price = _moves ? _progress.MovePrice : _progress.Price;
        _tier.text = $"Lv. {level}";
        _before.text = Amount(level);
        _after.text = price > 0 ? Amount(level + 1) : "MAX";
        _buy.interactable = price > 0 && _progress.Coins >= price;
        _edge.color = _buy.interactable ? PawArt.ColorOf(0x4DA111) : PawArt.ColorOf(0x717BA0);
        _buy.targetGraphic.color = _buy.interactable ? PawPathUIFactory.GreenButton : Color.white;
        _verb.color = _price.color = _buy.interactable ? PawPathUIFactory.LimeInk : PawPathUIFactory.Navy;
        _price.text = price > 0 ? price.ToString("N0") : "MAX";
    }
}
