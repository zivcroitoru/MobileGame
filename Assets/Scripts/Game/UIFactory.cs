using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal static class PawPathUIFactory
{
    internal static readonly Color Ink = new Color32(30, 42, 81, 255);
    internal static readonly Color Muted = new Color32(68, 80, 119, 255);
    internal static readonly Color Sky = new Color32(205, 230, 255, 255);
    internal static readonly Color Gold = new Color32(255, 208, 42, 255);
    internal static readonly Color GreenButton = new Color32(168, 255, 32, 255);
    internal static readonly Color BlueButton = new Color32(19, 201, 255, 255);
    internal static readonly Color Mint = new Color32(64, 209, 143, 255);
    internal static readonly Vector2 Center = new(0.5f, 0.5f);
    internal static readonly Vector2 Top = new(0.5f, 1f);
    internal static readonly Vector2 TopLeft = new(0f, 1f);
    internal static readonly Vector2 TopRight = Vector2.one;

    private static TMP_FontAsset _font;

    internal static RectTransform SafeArea(RectTransform parent)
    {
        var area = Stretch("Safe Area", parent);
        area.gameObject.AddComponent<SafeAreaFitter>();
        return area;
    }

    internal static readonly Vector2 Bottom = new(.5f, 0);
    internal static readonly Color Navy = PawArt.ColorOf(0x211844);
    internal static readonly Color LimeInk = PawArt.ColorOf(0x143D18);
    internal static readonly Color Violet = PawArt.ColorOf(0x693DC9);

    // Scale the imported nine-slice corners independently of the button width.
    internal static Image Plate(RectTransform parent, float x, float y, float w, float h,
        Color tint, float corner = 30, string art = "Pill")
    {
        var face = Picture(Place(art, parent, Center, x, y, w, h), art, tint);
        // Match the Canvas reference of 100 pixels per unit, including the 128 PPU UI pack.
        face.pixelsPerUnitMultiplier = face.sprite.border.x * 100f / (face.sprite.pixelsPerUnit * Mathf.Min(corner, h / 2));
        return face;
    }

    internal static TMP_Text Headline(RectTransform parent, string text, float size,
        Vector2 anchor, float x, float y, float width, float height, float outline = .28f)
    {
        var label = Label(parent, text, size, Color.white, anchor, x, y, width, height);
        label.outlineColor = Navy;
        label.outlineWidth = outline;
        label.fontMaterial.EnableKeyword("OUTLINE_ON");
        label.UpdateMeshPadding();
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }

    internal static RectTransform Banner(RectTransform parent, string text, Vector2 anchor,
        float x, float y, float width, float height, float tilt = 6)
    {
        var root = Place("Ribbon", parent, anchor, x, y, width, height);
        root.localRotation = Quaternion.Euler(0, 0, tilt);
        Plate(root, 0, -10, width + 12, height + 10, Violet, 24);
        Plate(root, 0, 0, width, height, Color.white, 23);
        Plate(root, 0, 1, width - 9, height - 9, PawArt.ColorOf(0x08D8FF), 20, "Gloss");
        Headline(root, text, height * .81f, Center, 0, height * .04f, width - 52, height * 1.25f);
        return root;
    }

    internal static RectTransform Box(string name, RectTransform parent, Vector2 anchor,
        float x, float y, float width, float height)
    {
        var box = Place(name, parent, anchor, x, y, width, height);
        Plate(box, 0, -17, width + 18, height + 18, PawArt.ColorOf(0x140D35, .9f), 67);
        Plate(box, 0, -8, width + 3, height + 8, PawArt.ColorOf(0xA28CEB), 62);
        Plate(box, 0, 0, width, height, Color.white, 62, "Gloss");
        return box;
    }

    internal static Button Action(RectTransform parent, string title, string icon, bool primary,
        float y, UnityAction onClick, float height = 112)
    {
        var rect = Place(title, parent, Center, 0, y, 660, height);
        var button = ButtonOn(rect, primary ? "Primary" : "Secondary");
        if (icon != null)
            Icon(rect, icon, Center, -250, 4, 74, 74).color = primary ? LimeInk : Color.white;
        ButtonLabel(rect, title, primary, height >= 140 ? 76 : 53,
            icon == null ? 0 : 28, icon == null ? 622 : 470);
        button.onClick.AddListener(onClick);
        return button;
    }

    internal static TMP_Text ButtonLabel(RectTransform parent, string text, bool primary,
        float size, float x, float width)
    {
        var label = primary
            ? Label(parent, text.ToUpperInvariant(), size, LimeInk, Center, x, 5, width, parent.sizeDelta.y - 12)
            : Headline(parent, text.ToUpperInvariant(), size, Center, x, 5, width, parent.sizeDelta.y - 12, .22f);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }

    internal static Button GlyphButton(RectTransform parent, string title, string icon,
        Vector2 anchor, float x, float y)
    {
        var rect = Place(title, parent, anchor, x, y, 123, 123);
        var back = Picture(Stretch("Hit area", rect), null, Color.clear);
        back.raycastTarget = true;
        var glyph = Icon(rect, icon, Center, 0, 0, 96, 96);
        var outline = glyph.gameObject.AddComponent<Outline>();
        outline.effectColor = Navy;
        outline.effectDistance = new Vector2(5, -5);
        return AttachButton(rect, glyph);
    }

    internal static Button ButtonOn(RectTransform rect, string art) => ButtonOn(rect, art, out _);

    internal static Button ButtonOn(RectTransform rect, string art, out Image edge)
    {
        bool primary = art == "Primary";
        float w = rect.sizeDelta.x, h = rect.sizeDelta.y;
        float corner = Mathf.Min(44, h * .31f);
        Plate(rect, 0, -9, w + 12, h + 12, Navy, corner + 4);
        edge = Plate(rect, 0, -5, w, h + 5, primary ? PawArt.ColorOf(0x4DA111) : PawArt.ColorOf(0x394FC9), corner);
        var target = Plate(rect, 0, 5, w, h - 8, primary ? GreenButton : BlueButton, corner, "Gloss");
        if (primary)
            Plate(rect, 0, h * .5f - 9, w - corner * 1.74f, 9, PawArt.ColorOf(0xFFFFFF, .55f), 5);
        target.raycastTarget = true;
        return AttachButton(rect, target);
    }

    internal static Button Circle(RectTransform parent, string name, string icon,
        Vector2 anchor, float x, float y, float size, UnityAction onClick, bool close = false)
    {
        var rect = Place(name, parent, anchor, x, y, size, size);
        Plate(rect, 0, -7, size + 10, size + 10, PawArt.ColorOf(0x160F40, .93f), size / 2);
        var target = Plate(rect, 0, 0, size, size, close ? PawArt.ColorOf(0xFF5279) : Color.white, size / 2, "Gloss");
        target.raycastTarget = true;
        float glyph = size * .67f;
        Icon(rect, icon, Center, 0, 2, glyph, glyph).color = close ? Color.white : Navy;
        var button = AttachButton(rect, target);
        button.onClick.AddListener(onClick);
        return button;
    }

    internal static Button TapArea(RectTransform rect, UnityAction onClick)
    {
        var target = Picture(Stretch("Hit area", rect), null, Color.clear);
        target.raycastTarget = true;
        var button = AttachButton(rect, target);
        button.onClick.AddListener(onClick);
        return button;
    }

    internal static void Dismiss(RectTransform card, UnityAction onClick) =>
        Circle(card, "Back", "cross", TopRight, -40, -36, 132, onClick, true);

    private static Button AttachButton(RectTransform rect, Image target)
    {
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = target;
        button.onClick.AddListener(() =>
        {
            PawSound.Play(PawSound.Cue.Press);
            Services.Haptics?.Play(Haptic.Tap);
        });
        rect.gameObject.AddComponent<ButtonMotion>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.pressedColor = new Color32(209, 225, 244, 255);
        colors.disabledColor = new Color32(146, 157, 190, 255);
        colors.fadeDuration = .055f;
        button.colors = colors;
        return button;
    }

    internal static Image Icon(RectTransform parent, string art, Vector2 anchor,
        float x, float y, float width, float height)
    {
        // Phosphor's matching Fill and Regular weights share a 256-unit view box.
        // Tint at runtime so rewards, buttons and tutorials use the same artwork.
        bool fullColor = art is "Soft" or "Spark" or "Gloss" or "Fish";
        string key = fullColor ? art : "Pop_" + art;
        Color tint = art switch
        {
            "Stars" or "Lightning" or "Win" or "Token" => Gold,
            "Magnet" or "Store" => PawArt.ColorOf(0xFF476D),
            "Map" or "Clock" => PawArt.ColorOf(0x36DEFF),
            "Locks" => PawArt.ColorOf(0xBFBDDF),
            "Flag" => Navy,
            _ => Color.white
        };
        var rect = Place(art, parent, anchor, x, y, width, height);
        var image = Picture(rect, key, tint);
        image.preserveAspect = true;
        if (art is "Stars" or "Lightning" or "Token" or "Magnet" or "Clock" or "Win" or "Map"
            or "Touch" or "Store" or "Locks")
        {
            var line = Picture(Stretch("Ink", rect), key + "Line", Navy);
            line.preserveAspect = true;
            line.rectTransform.localScale = Vector3.one * 1.025f;
        }
        if (art == "Token")
        {
            Icon(rect, "Rim", Center, 0, 0, width * .697f, height * .697f).color = PawArt.ColorOf(0xFFAA19);
            float size = width * .51f;
            Icon(rect, "Paw", Center, 0, 1, size, size).color = PawArt.ColorOf(0x9B4C08);
            if (width > 140) Icon(rect, "Spark", Center, width * .2f, height * .21f, width * .43f, height * .43f);
        }
        return image;
    }

    internal static void Backdrop(RectTransform area, int tint)
    {
        Picture(Stretch("Backdrop", area), null, PawArt.ColorOf(tint));
        var pattern = Picture(Stretch("Stripes", area), "Pop_Stripes", PawArt.ColorOf(0xFFFFFF, .35f));
        pattern.type = Image.Type.Tiled;
        pattern.pixelsPerUnitMultiplier = .24f;
        Icon(area, "Soft", Center, 0, 94, 2340, 2340).color = PawArt.ColorOf(0xA177FF, .72f);
    }

    internal static Image Picture(RectTransform rect, string art, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        if (art != null)
        {
            image.sprite = Art(art);
            if (image.sprite != null && image.sprite.border != Vector4.zero)
                image.type = Image.Type.Sliced;
        }

        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    internal static Sprite Art(string name) =>
        Resources.Load<Sprite>("PawPathUI/" + (name == "Card" ? "Panel" : name));

    internal static TMP_Text Label(RectTransform parent, string text, float size, Color color,
        Vector2 anchor, float x, float y, float width, float height)
    {
        var rect = Place(text.Length == 0 ? "Label" : text, parent, anchor, x, y, width, height);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (!_font) _font = TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("PawPathUI/LilitaOne-Regular"));
        if (_font) label.font = _font;
        label.text = text;
        label.fontSize = size;
        label.fontStyle = FontStyles.Normal;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * 0.65f;
        label.fontSizeMax = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        if (color == Color.white)
        {
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = PawArt.ColorOf(0x191542, .55f);
            shadow.effectDistance = new Vector2(0, -Mathf.Max(2, size * .055f));
        }
        label.raycastTarget = false;
        return label;
    }

    internal static RectTransform Place(string name, RectTransform parent, Vector2 anchor,
        float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    internal static RectTransform Stretch(string name, RectTransform parent)
    {
        var rect = Place(name, parent, Vector2.zero, 0, 0, 0, 0);
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    internal static void StagePreview(RectTransform parent, int level, float x, float y,
        float width, float height, bool open)
    {
        var frame = Place("Stage preview", parent, Center, x, y, width, height);
        Plate(frame, 0, 0, width + 12, height + 12, Color.white, 37);
        var crop = Picture(Stretch("Mask", frame), "Pill", Color.white);
        crop.pixelsPerUnitMultiplier = 2;
        crop.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var picture = Picture(Place("Stage", crop.rectTransform, Center, 0, 0, height * 552 / 336, height),
            "Stage" + level, Color.white);
        if (!open) picture.color = PawArt.ColorOf(0xADB2CD);
    }

    internal static Image[] StarRow(RectTransform parent, float x, float y, int count, float size)
    {
        var stars = new Image[3];
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i] = Icon(parent, "Stars", Center, x + (i - 1) * size * 1.08f,
                y + (i == 1 ? .11f * size : 0), size, size);
            stars[i].color = i < count ? Gold : new Color(.2f, .2f, .42f, .48f);
        }
        return stars;
    }

    internal static CoinCounter BuildWallet(RectTransform area)
    {
        var wallet = Place("Wallet", area, TopRight, -162, -99, 231, 73);
        Plate(wallet, 0, -3, 243, 85, Navy, 44);
        var face = Plate(wallet, 0, 0, 231, 73, Color.white, 39, "Gloss");
        face.raycastTarget = true;
        wallet.gameObject.AddComponent<EventTrigger>();
        Icon(wallet, "Token", Center, -98, 0, 116, 116);
        var balance = Label(wallet, "", 52, Navy, Center, 30, 1, 153, 74);
        balance.textWrappingMode = TextWrappingModes.NoWrap;
        var coins = wallet.gameObject.AddComponent<CoinCounter>();
        coins.Bind(balance);
        return coins;
    }


    internal static IEnumerator Pop(RectTransform target)
    {
        for (float t = 0; t < 1 && target; t += Time.unscaledDeltaTime * 4)
        {
            target.localScale = Vector3.one * (1 + .06f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        if (target) target.localScale = Vector3.one;
    }
}
