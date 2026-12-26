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
        var card = Box("Win bonus", group, Center, 0, 191, 842, 638);
        var prize = Place("Prize", card, Top, 0, 26, 430, 292);
        Icon(prize, "Token", Center, 0, 29, 293, 293).rectTransform.localRotation = Quaternion.Euler(0, 0, -12);
        Icon(prize, "Sparkle", Center, -159, 74, 83, 83).color = Gold;
        Icon(prize, "Sparkle", Center, 165, 119, 62, 62);
        Plate(prize, 0, -98, 363, 63, Violet, 32);
        var tier = Label(prize, "", 40, Color.white, Center, 0, -97, 349, 60);

        Label(card, "Coins per win", 77, Navy, Center, 0, 151, 729, 99);
        Icon(card, "Token", Center, -264, 21, 113, 113);
        var before = Label(card, "", 77, Muted, Center, -146, 22, 150, 105);
        var arrow = Icon(card, "arrowUp", Center, 0, 21, 88, 88);
        arrow.color = Violet;
        arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
        Icon(card, "Token", Center, 141, 21, 132, 132);
        var after = Label(card, "", 92, PawArt.ColorOf(0x05835B), Center, 263, 22, 153, 109);

        var shop = card.gameObject.AddComponent<UpgradeShop>();
        var buy = Place("Buy", card, Center, 0, -145, 640, 144);
        var button = ButtonOn(buy, "Primary", out var edge);
        var verb = Label(buy, "Upgrade", 65, LimeInk, Center, -131, 6, 298, 97);
        Icon(buy, "Token", Center, 71, 6, 99, 99);
        var price = Label(buy, "", 66, LimeInk, Center, 205, 6, 173, 97);
        price.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        var status = Label(card, "", 41, Muted, Center, 0, -258, 712, 67);
        shop.Bind(button, edge, wallet, tier, before, after, verb, price, status);

        button.onClick.AddListener(() => _host.StartCoroutine(Pop(prize)));
        Dismiss(card, () =>
        {
            _dialogs.CloseModal();
            _onClose();
        });
        Headline(group, "Free boosts", 65, Center, 0, -234, 698, 96, .16f);
        BoostTile(group, -217, -501, true);
        BoostTile(group, 217, -501, false);
        _host.StartCoroutine(Pop(group));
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
