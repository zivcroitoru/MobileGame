using UnityEngine;

// Interface and particle sprites use Kenney and Phosphor Icons. See CREDITS.md.
internal static class PawArt
{
    public static Sprite Pill => Resources.Load<Sprite>("PawPathUI/Pill");
    public static Sprite Disc => Resources.Load<Sprite>("PawPathUI/Soft");

    public static Color ColorOf(int rgb, float alpha = 1) =>
        new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(alpha * 255));
}
