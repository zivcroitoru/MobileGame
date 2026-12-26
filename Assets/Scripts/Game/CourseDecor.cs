using UnityEngine;
using static CourseBook;
using static PawArt;

public sealed partial class PawCourse
{
    // All furnishings are authored in the local coordinates of one floor.
    // Keep the gap clear and the colour of decorative props below that of the cat.
    private Transform Prop(string key, float x, float y, float height, float yaw = 0,
        float width = 0, float depth = 0, float z = 1.81f)
    {
        var model = _art.Model(key, _furniture, new Vector3(x, y + height / 2, z),
            new Vector3(width, height, depth), yaw);
        _art.LightModel(model);
        return model;
    }

    private void Window(float x, float y, float width)
    {
        Block("wall", _furniture, x, y, 2.39f, width, 1.37f, .09f, 3);
        for (int side = -1; side <= 1; side++)
        {
            float h = side == 0 ? .038f : .086f;
            Block("paneling", _furniture, x, y + side * .662f, 2.28f, width + .06f, h, .06f, 7);
            Block("paneling", _furniture, x + side * width / 2, y, 2.29f, h, 1.38f, .067f, 7);
        }
        Block("paneling", _furniture, x, y - .75f, 2.24f, width + .19f, .08f, .29f, 7);
    }

    // Some spaces are daylit or use table lamps. Keep overhead fixtures out
    // of the drop path, and put their pools of light on the same wall panel.
    private static float LampPosition(int level, int row) => (level, row) switch
    {
        (1,0) or (4,0) or (5,0) => 1.84f,
        (1,1) or (2,4) or (4,6) or (5,2) => 3.48f,
        (1,4) or (2,0) or (2,5) or (5,8) => .4f,
        (2,2) or (4,2) or (5,5) => -.39f,
        _ => -10
    };

    private void DressRoom(int level, int row)
    {
        float lamp = LampPosition(level, row);
        float ceiling = _course.Ceiling(row);
        if (lamp > Left)
        {
            Block("wall", _furniture, lamp, ceiling - .19f, 1.64f, .032f, .38f, .035f, 7);
            var shade = _art.Model("bowl-cereal", _furniture, new Vector3(lamp,ceiling-.51f,1.64f),
                new Vector3(.6f,.28f,.6f), pitch:180);
            _art.Finish(shade, 8);
            Block("floorFull", _furniture, lamp, ceiling-.67f, 1.63f, .51f, .04f, .45f, 4);
            StageArt.SoftSpot(_furniture, new Vector3(lamp, ceiling-.73f, 1.24f), 1.13f, .72f, ColorOf(0xFFCC69,.21f));
        }
        switch (level)
        {
            case 1: Kitchen(row); break;
            case 2: Lounge(row); break;
            case 3: Garden(row); break;
            case 4: Arcade(row); break;
            case 5: Loft(row); break;
        }
    }

    private void Kitchen(int row)
    {
        switch (row)
        {
            case 0:
                Prop("kitchenCabinetDrawer", -.33f, 0, .87f, 0, 1, .72f);
                Prop("kitchenStove", .69f, 0, .87f, 0, 1, .72f);
                Prop("cake-birthday", .69f, .87f, .61f, 0, .91f, .79f);
                Prop("kitchenCabinetUpperDouble", .18f, 2.02f, .75f, 0, 1.94f, .46f, 2.29f);
                break;
            case 1:
                Window(3.14f, 2.39f, 1.93f);
                Prop("kitchenSink", 3.14f, 0, .92f, 0, 2.22f, .83f);
                Prop("kitchenBlender", 2.31f, .92f, .63f, 0, .36f, .38f);
                break;
            case 2:
                Prop("kitchenFridge", 3.85f, 0, 2.28f, 0, 1.06f, .86f);
                Prop("kitchenBar", 2.34f, 0, .83f, 0, 1.72f, .72f);
                Prop("kitchenCoffeeMachine", 2.02f, .83f, .72f, 0, .71f, .61f);
                Prop("cup-coffee", 2.78f, .83f, .28f);
                break;
            case 3:
                Window(.42f, 3.38f, 2.01f);
                Prop("kitchenCabinetUpper", 3.81f, 2.82f, .97f, 0, 1.03f, .42f, 2.31f);
                break;
            case 4:
                Prop("tableCoffee", .32f, 0, .68f, 0, 1.84f, .85f);
                Prop("loaf-baguette", .08f, .68f, .29f, 36, .48f, .95f);
                Prop("honey", .93f, .68f, .41f);
                break;
        }
    }

    private void Lounge(int row)
    {
        switch (row)
        {
            case 0:
                Window(.59f, 2.02f, 2.13f);
                Prop("loungeSofa", .58f, 0, 1.11f, 0, 2.7f, .98f);
                break;
            case 1:
                Window(.07f, 2.31f, 1.41f);
                Prop("lampWall", 3.88f, 1.73f, .61f, 0, .46f, .44f, 2.31f);
                break;
            case 2:
                Prop("pottedPlant", 4.15f, 0, 1.59f, 0, .68f, .68f);
                break;
            case 3:
                Prop("speaker", -.43f, 0, 1.18f, 0, .66f, .58f);
                Prop("speaker", 4.03f, 0, 1.18f, 0, .66f, .58f);
                break;
            case 4:
                Window(3.37f, 2.26f, 1.79f);
                break;
            case 5:
                Prop("cabinetTelevision", .59f, 0, .69f, 0, 2.46f, .72f);
                Prop("televisionModern", .59f, .69f, 1.14f, 0, 1.96f, .23f);
                break;
        }
    }

    private void Garden(int row)
    {
        switch (row)
        {
            case 0:
                Prop("tree_oak", .21f, 0, 2.54f, 0, 1.89f, .88f);
                Prop("mushroom_redGroup", 1.59f, 0, .46f, 0, .63f, .61f);
                break;
            case 1:
                Prop("fence_planksDouble", .53f, 0, 1.02f, 0, 2.72f, .2f, 2.36f);
                Prop("flower_yellowA", -.47f, 0, .81f);
                break;
            case 2:
                Prop("tree_palmBend", 3.18f, 0, 2.49f, 0, 2.4f, .97f);
                break;
            case 3:
                Prop("fence_planksDouble", .49f, 0, 1.02f, 0, 2.7f, .18f, 2.38f);
                Prop("rock_crystalsLargeA", .44f, 0, .86f, 0, 1.37f, .76f);
                break;
            case 4:
                Prop("tree_fat_fall", 3.73f, 0, 2.8f, 0, 1.43f, .94f);
                Prop("plant_bushLarge", 2.34f, 0, .74f, 0, 1.08f, .66f);
                break;
            case 5:
                Prop("tree_pineRoundA", -.41f, 0, 2.52f, 0, 1.02f, .92f);
                Prop("tree_pineRoundC", .77f, 0, 1.67f, 0, 1.11f, .85f);
                break;
            case 6:
                Prop("fence_planksDouble", 3.08f, 0, .98f, 0, 2.8f, .21f, 2.37f);
                Prop("flower_redC", 4.24f, 0, .84f, 0, .49f, .55f);
                break;
        }
    }

    private void Arcade(int row)
    {
        switch (row)
        {
            case 0:
                Prop("desk", 3.2f, 0, .82f, 0, 2.4f, .87f);
                Prop("televisionVintage", 3.2f, .82f, 1.08f, 0, 1.29f, .73f);
                Prop("speaker", 4.09f, .82f, .93f, 0, .36f, .45f);
                Prop("speaker", 2.31f, .82f, .93f, 0, .36f, .45f);
                break;
            case 1: Prop("craft_racer", 3.28f, 2.1f, .73f, 28, 1.43f, .82f); break;
            case 2: Window(3.41f, 2.13f, 1.53f); break;
            case 3:
                Prop("rock_crystalsLargeA", -.16f, 0, 1.64f, 0, 1.4f, .77f);
                Prop("meteor_detailed", 3.73f, 2.77f, .87f, 0, .91f, .89f);
                break;
            case 4:
                Prop("cabinetTelevision", .24f, 0, .81f, 0, 2.1f, .85f);
                Prop("radio", .31f, .81f, .73f);
                break;
            case 5:
                Window(3.42f, 2.18f, 1.79f);
                Prop("boat-sail-a", 3.42f, 1.48f, .99f, 90, .49f, 1.26f, 1.74f);
                break;
            case 6:
                Prop("computerScreen", 3.31f, .79f, 1.02f);
                Prop("desk", 3.31f, 0, .79f, 0, 2.12f, .84f);
                break;
            case 7:
                Prop("arch_wide_blue", 2.95f, 0, 2.78f, 0, 3.07f, .57f);
                break;
        }
    }

    private void Loft(int row)
    {
        switch (row)
        {
            case 0:
                Window(.33f, 2.08f, 1.95f);
                Prop("bedSingle", .49f, 0, .87f, 90, .93f, 2.63f);
                break;
            case 1:
                Prop("bookcaseOpen", .06f, 0, 2.47f, 0, 1.59f, .58f);
                break;
            case 2:
                Window(-.02f, 2.03f, 1.36f);
                break;
            case 3:
                Prop("kitchenCabinetUpperDouble", 3.34f, 1.99f, .75f, 0, 1.89f, .53f, 2.32f);
                break;
            case 4:
                Prop("loungeChair", 3.36f, 0, 1.37f, -19, 1.39f, .78f);
                Prop("lampRoundFloor", 1.91f, 0, 2.16f, 0, .67f, .68f);
                break;
            case 5:
                Prop("stairsOpen", .42f, 0, 2.12f, 0, 2.58f, .8f);
                Window(3.52f, 3.09f, 1.46f);
                break;
            case 6:
                Prop("plantSmall1", -.54f, 0, .91f, 0, .55f, .49f);
                Prop("lampWall", 3.99f, 1.4f, .56f, 0, .45f, .35f, 2.35f);
                break;
            case 7:
                Window(.05f, 2.27f, 1.61f);
                break;
            case 8:
                Prop("cabinetBed", .54f, 0, .83f, 0, 1.2f, .78f);
                Prop("lampRoundTable", .54f, .83f, .79f);
                Prop("books", 1.64f, 0, .43f, 0, .67f, .44f);
                break;
        }
    }
}
