using UnityEngine;
using static PawPathUIFactory;

internal sealed class UpgradeMenu
{
    private readonly MonoBehaviour _host;
    private readonly ModalManager _dialogs;
    private readonly System.Action _onClose;
    private readonly System.Action<bool, bool> _boosterInfo;

    public UpgradeMenu(MonoBehaviour host, ModalManager dialogs, System.Action onClose,
        System.Action<bool, bool> boosterInfo)
    {
        _host = host;
        _dialogs = dialogs;
        _onClose = onClose;
        _boosterInfo = boosterInfo;
    }

    public void Show()
    {
        var area = _dialogs.Overlay("Upgrades", .966f);
        Backdrop(area, 0x20145A);
        var wallet = BuildWallet(area);
        var group = Place("Shop window", area, Center, 0, 0, 855, 1400);
        var top = UpgradeCard(group, 425, wallet, true);
        UpgradeCard(group, 60, wallet, false);
        Circle(top, "Back", "cross", TopRight, -8, 8, 120, () =>
        {
            _dialogs.CloseModal();
            _onClose();
        }, true);
        Headline(group, "Free boosts", 65, Center, 0, -234, 698, 96, .16f);
        BoostTile(group, -217, -501, true);
        BoostTile(group, 217, -501, false);
        _host.StartCoroutine(Pop(group));
    }

    private RectTransform UpgradeCard(RectTransform group, float y, CoinCounter wallet, bool moves)
    {
        var card = Box(moves ? "Extra moves" : "Win bonus", group, Center, 0, y, 842, 325);
        var prize = Place("Prize", card, Center, -289, 25, 230, 230);
        Icon(prize, moves ? "Touch" : "Token", Center, 0, 12, 196, 196);
        Icon(prize, "Sparkle", Center, -88, 84, 55, 55).color = Gold;
        Plate(prize, 0, -121, 184, 57, Violet, 28);
        var tier = Label(prize, "", 38, Color.white, Center, 0, -120, 170, 54);

        Label(card, moves ? "Moves per level" : "Coins per win", 60, Navy, Center, 108, 103, 510, 80);
        var before = Label(card, "", 66, Muted, Center, 0, 22, 150, 88);
        var arrow = Icon(card, "arrowUp", Center, 108, 22, 66, 66);
        arrow.color = Violet;
        arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
        var after = Label(card, "", 74, PawArt.ColorOf(0x05835B), Center, 220, 22, 150, 92);

        var buy = Place("Buy", card, Center, 108, -86, 510, 118);
        var button = ButtonOn(buy, "Primary", out var edge);
        var verb = Label(buy, "Upgrade", 54, LimeInk, Center, -106, 6, 250, 84);
        Icon(buy, "Token", Center, 62, 6, 80, 80);
        var price = Label(buy, "", 56, LimeInk, Center, 172, 6, 140, 84);
        price.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        card.gameObject.AddComponent<UpgradeShop>()
            .Bind(moves, button, edge, wallet, tier, before, after, verb, price);
        button.onClick.AddListener(() => _host.StartCoroutine(Pop(prize)));
        return card;
    }

    private void BoostTile(RectTransform parent, float x, float y, bool magnet)
    {
        var tile = Place(magnet ? "Fish magnet" : "Slow motion", parent, Center, x, y, 400, 338);
        Plate(tile, 0, -9, 400, 332, PawArt.ColorOf(0x140C3D, .36f), 61);
        Plate(tile, 0, 0, 400, 332, PawArt.ColorOf(magnet ? 0xFFEBF5 : 0xDCF8FF), 61, "Gloss");
        Icon(tile, "information", Center, 142, 107, 71, 71).color = Navy;
        var hero = Icon(tile, magnet ? "Magnet" : "Clock", Center, 0, 65, 166, 166);
        hero.rectTransform.localRotation = Quaternion.Euler(0, 0, magnet ? 6 : -12);
        if (magnet) Icon(tile, "Fish", Center, -93, 22, 68, 68);
        Label(tile, magnet ? "2.5x range" : $"{PawPathUI.SlowSpeed * 100:0}% speed", 53, Navy, Center, 0, -52, 367, 76);
        Label(tile, magnet ? "Lv. 2 & 3" : "Lv. 4 & 5", 40, Muted, Center, 0, -112, 363, 61);
        TapArea(tile, () => _boosterInfo(magnet, true));
    }
}
