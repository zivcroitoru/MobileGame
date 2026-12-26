using UnityEngine;
using static CourseBook;
using static PawArt;

public sealed partial class PawCourse
{
    private StageArt _art;
    private Transform _bowl;
    private Transform _furniture;

    private void BuildShell()
    {
        int level = ScreenFlow.CurrentLevel;
        _art = gameObject.AddComponent<StageArt>();
        _art.Setup(_camera, -1);
        _art.LightModel(_cat.transform, true);
        float height = _high - _low;
        float mid = (_high + _low) * .5f;
        Solid("West wall", Left - .5f, mid, 1, height + 1);
        Solid("East wall", Right + .5f, mid, 1, height + 1);
        Solid("Ceiling", Middle, _high + .5f, 5.6f, 1);
        Solid("Base", Middle, _low - .5f, 5.6f, 1);
        // Full-depth side walls extend into the coloured outer frame of the cutaway.
        Block("wall", transform, Left - 2, mid, 1.61f, 4, height + 14, 1.72f, 2);
        Block("wall", transform, Right + 2, mid, 1.61f, 4, height + 14, 1.72f, 2);
        Block("wall", transform, Middle, _high + 3.55f, .9f, 5.62f, 7, 3.1f, 6);
        Block("wall", transform, Middle, _low - 3.75f, .9f, 5.62f, 7, 3.1f, 6);
        Deck(Left, Right, _low);
        Deck(Left, Right, _high + .38f);
        for (int row = 0; row < _course.Rooms; row++)
        {
            _furniture = _art.Group("Room " + (row + 1), new Vector2(0, _course.Floor(row)));
            float ceiling = _course.Ceiling(row);
            float lamp = LampPosition(level, row);
            var paper = Block("wall", transform, Middle, _course.Floor(row) + ceiling / 2 + .19f,
                2.72f, 5.61f, ceiling + .381f, .18f, 0);
            RoomParameters(paper, new Vector4(_course.Floor(row), 0, lamp, ceiling));
            DressRoom(level, row);
            _art.BatchRoom(_furniture);
        }
    }

    private Transform Block(string model, Transform parent, float x, float y, float z,
        float width, float height, float depth, int style)
    {
        var panel = _art.Model(model, parent, new Vector3(x, y, z), new Vector3(width, height, depth));
        _art.Finish(panel, style);
        return panel;
    }

    private static void RoomParameters(Transform panel, Vector4 settings)
    {
        var data = new MaterialPropertyBlock();
        data.SetVector("_Room", settings);
        foreach (var r in panel.GetComponentsInChildren<MeshRenderer>()) r.SetPropertyBlock(data);
    }

    private void Solid(string label, float x, float y, float width, float height)
    {
        var solid = _art.Group(label, new Vector2(x, y)).gameObject.AddComponent<BoxCollider>();
        solid.size = new Vector3(width, height, 2);
    }

    // Derive the mesh and collider from the same inclined top edge. The lower
    // end always meets the gap at floor height, even on the steep banks.
    private void Deck(float from, float to, float floor, float rise = 0, bool solid = false)
    {
        float width = to - from;
        if (width < .05f) return;
        float slope = rise / width;
        float x = (from + to) * .5f;
        float top = floor + Mathf.Abs(rise) * .5f;
        float length = Mathf.Sqrt(width * width + rise * rise);
        var rotation = Quaternion.Euler(0, 0, Mathf.Atan(slope) * Mathf.Rad2Deg);
        var center = new Vector3(x, top, 0) + rotation * (Vector3.down * .19f);
        if (solid)
        {
            var shelf = _art.Group(rise == 0 ? "Shelf" : "Bank", center);
            shelf.localRotation = rotation;
            var box = shelf.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(length, .38f, 2);
            if (rise != 0) box.sharedMaterial = _slide;
        }
        var deck = Block("floorFull", transform, center.x, center.y, .86f, length, .38f, 3.06f, 1);
        deck.localRotation = rotation;
        RoomParameters(deck, new Vector4(top + (Middle - x) * slope, slope, 0, 0));
    }

    private void BuildPrizes()
    {
        _shadow = StageArt.SoftSpot(transform, Vector3.zero, 2.08f, 1.17f, ColorOf(0x270E30, .58f), true);

        _collectibles = new CourseCollectibles(_course.Stars, _art, _camera, _fx);
        _bowl = _art.Group("Supper", _course.Goal);
        _art.Model("rugRectangle", _bowl, Vector3.up * .021f, new Vector3(1.57f, .04f, 1.22f));
        _art.Model("bowl-cereal", _bowl, new Vector3(0, .296f, .08f), new Vector3(1.12f, .51f, .98f));
        _heart = _art.Group("Dinner heart", Vector2.up * 1.18f, _bowl);
        StageArt.SoftSpot(_heart, Vector3.forward * .28f, 1.45f, 1.45f, ColorOf(0xFF6483, .68f));
        _art.Model("heart_red", _heart, Vector3.zero, new Vector3(0, .61f, 0), pitch: -12);
    }
}
