using UnityEngine;
using UnityEngine.Events;
using static PawPathUIFactory;

internal static class HomeScreen
{
    public static CoinCounter Build(RectTransform area, ScreenFlow flow, UnityAction audio,
        UnityAction guide, UnityAction levels, UnityAction upgrades)
    {
        flow.gameObject.AddComponent<HomeGarden>().Build(Camera.main);
        var title = Place("Paw Path", area, new Vector2(.5f, .79f), 0, 0, 1010, 280);
        title.localRotation = Quaternion.Euler(0, 0, 5);
        TitleLayer(title, -18, 0x241B59, 0x241B59, .50f);
        TitleLayer(title, -7, 0x9084DC, 0xF47924, .42f);
        TitleLayer(title, 3, 0xFFFDF3, 0xFFCF30, .28f);
        var coins = BuildWallet(area);
        GlyphButton(area, "Settings", "gear", TopLeft, 90, -98).onClick.AddListener(audio);
        GlyphButton(area, "Help", "question", TopLeft, 225, -98).onClick.AddListener(guide);

        int level = ScreenFlow.UnlockedLevel;
        var dock = Place("Play controls", area, new Vector2(.5f, .16f), 0, 0, 992, 355);
        var launch = Place("Play", dock, Center, 0, 0, 536, 182);
        ButtonOn(launch, "Primary").onClick.AddListener(flow.Play);
        Icon(launch, "Play", Center, -154, 4, 82, 82).color = LimeInk;
        Label(launch, $"LEVEL {level}", 80, LimeInk, Center, 55, 5, 328, 113);
        DockButton(dock, "Levels", "Map", -405, levels);
        DockButton(dock, "Upgrades", "Store", 405, upgrades);
        return coins;
    }

    private static void DockButton(RectTransform dock, string title, string icon, float x, UnityAction open)
    {
        var rect = Place(title, dock, Center, x, 0, 192, 210);
        Plate(rect, 0, -5, 173, 173, PawArt.ColorOf(0x231340, .45f), 90);
        Plate(rect, 0, 4, 165, 165, Color.white, 86, "Gloss");
        Icon(rect, icon, Center, 0, 5, 130, 130);
        TapArea(rect, open);
    }

    private static void TitleLayer(RectTransform parent, float height, int first, int last, float stroke)
    {
        var label = Label(parent, $"Paw<color=#{last:X6}>Path</color>", 246, PawArt.ColorOf(first),
            Center, 0, height, 985, 275);
        label.outlineColor = PawArt.ColorOf(0x292053);
        label.outlineWidth = stroke;
        label.fontMaterial.EnableKeyword("OUTLINE_ON");
        label.UpdateMeshPadding();
        label.characterSpacing = -2;
        label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
    }
}
