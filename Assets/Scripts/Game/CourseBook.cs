using UnityEngine;

internal sealed class CourseBook
{
    public const float Left = -1f, Right = 4.6f, Middle = 1.8f, Height = 3.72f;
    public readonly string Name, Hint;
    public readonly int Moves;
    public readonly Color Wall, Interior, Trim;
    public readonly Vector2[] Stars;
    public readonly Vector2 Goal;
    public readonly Opening[] Route;
    public readonly System.Action<CourseObstacles> BuildObstacles;
    private readonly float[] _floors;
    public float StartX => Route[0].X < Middle ? Right - 1.04f : Left + 1.04f;
    public float LastFloor => Goal.y;
    public bool Climb { get; }
    public float Floor(int room) => _floors[room];
    public float Ceiling(int room)
    {
        int above = room + (Climb ? 1 : -1);
        return above < 0 || above >= Rooms ? Height : Floor(above) - Floor(room) - .38f;
    }
    public static int Count => All.Length;
    public static CourseBook Current => All[ScreenFlow.CurrentLevel - 1];
    public int Rooms => _floors.Length;
    public int RoomAt(float y)
    {
        for (int i = 0; i < Route.Length; i++)
            if (Climb ? y < Floor(i + 1) - .2f : y >= Floor(i) - .2f) return i;
        return Rooms - 1;
    }

    // Spacing is the travel to the next floor. Rise is the height at the outer
    // end of a bank. Side openings always run flush to the corresponding wall.
    internal readonly struct Opening
    {
        public readonly float X, Half, Spacing, Rise;
        public Opening(int side, float width, float spacing, float rise = 0)
        {
            Half = width / 2;
            X = side < 0 ? Left + Half : Right - Half;
            Spacing = spacing;
            Rise = rise;
        }
    }
    private static Opening L(float w, float h, float rise = 0) => new(-1,w,h,rise);
    private static Opening R(float w, float h, float rise = 0) => new(1,w,h,rise);

    private CourseBook(string name, string hint, int moves, int wall, int interior, int trim, Opening[] route,
        float goalX, bool climb, System.Action<CourseObstacles> buildObstacles,
        params (int room, float x, float y)[] treats)
    {
        Name = name;
        Hint = hint;
        Moves = moves;
        Wall = PawArt.ColorOf(wall);
        Interior = PawArt.ColorOf(interior);
        Trim = PawArt.ColorOf(trim);
        Climb = climb;
        Route = route;
        BuildObstacles = buildObstacles;
        _floors = new float[route.Length + 1];
        for (int i = 0; i < route.Length; i++)
            _floors[i + 1] = _floors[i] + (climb ? 1 : -1) * route[i].Spacing;
        Goal = new Vector2(goalX, Floor(route.Length));
        Stars = new Vector2[treats.Length];
        for (int i = 0; i < treats.Length; i++)
            Stars[i] = new Vector2(treats[i].x, Floor(treats[i].room) + treats[i].y);
    }

    // Consecutive openings always sit on opposite sides, so a fall ends on solid
    // floor and every room needs its own swipe. CourseBot checks that this holds.
    public static readonly CourseBook[] All =
    {
        new("Kitchen Counter", "Hop the wall, then dive through the bricks!", 26, 0xE44177, 0x90244F, 0xFF9ABC,
            new[] { R(2.48f,4.9f), L(2.5f,3.9f), R(2.4f,5.2f), L(2.5f,4.1f) },
            3.21f, false, obstacles =>
            {
                obstacles.Fence(0, .8f);
                obstacles.Spring(1, 3.39f, -5.7f, true);
                obstacles.Hatch(1);
                obstacles.Fence(2, 1.3f);
                obstacles.Hatch(3);
                obstacles.FenceAt(4, 1.4f, 1.3f);
            },
            (0,1.92f,2.1f), (2,-.3f,2.6f), (4,1.4f,2.5f)),
        new("Living Room Sofa", "Dash through brick walls. Dive through floors.", 30, 0x0DB387, 0x106957, 0x62FFCE,
            new[] { L(2.4f,4.82f), R(2.4f,4.1f), L(2.4f,4.2f), R(2.4f,4.5f), L(2.4f,4.34f) },
            3.18f, false, obstacles =>
            {
                obstacles.Fence(0, 1.3f);
                obstacles.Hatch(1);
                obstacles.BrickWall(2);
                obstacles.Fence(3, 1.5f);
                obstacles.Hatch(3);
                obstacles.BrickWall(4);
                obstacles.Hatch(4);
                obstacles.Spring(5, .1f, 5.18f);
                obstacles.FenceAt(5, 1.4f, 1.6f);
            },
            (0,1.6f,2.5f), (2,4f,2.6f), (3,2f,2.7f)),
        new("Backyard Patio", "Ride the fan up, then dash onto the ledge!", 10, 0x2176EE, 0x16479D, 0x5CE5FF,
            new[] { R(2.58f,4.1f), L(2.6f,4.9f), R(2.5f,3.77f), L(2.6f,4.54f), R(2.6f,4.8f), L(2.55f,3.55f) },
            3.3f, true, obstacles =>
            {
                obstacles.AddPatioFans();
                obstacles.FenceAt(0, 1.8f, 1.1f);
                obstacles.FenceAt(2, 1.8f, .7f);
                obstacles.Slide(3);
                obstacles.FenceAt(4, 1.8f, 1.1f);
                obstacles.FenceAt(5, 1.8f, 1.2f);
                obstacles.FenceAt(6, 1.75f, 1.2f);
            },
            (0,1.8f,2.3f), (2,4f,2.2f), (4,1.8f,2.2f)),
        new("Neon Arcade", "Time your dives between the spinners.", 55, 0x8040EA, 0x482086, 0xC79DFF,
            new[] { L(2.4f,4.7f), R(2.4f,4.3f), L(2.4f,4.8f), R(2.4f,4.4f),
                L(2.4f,5.2f), R(2.4f,4.4f), L(2.4f,4.4f) },
            3.22f, false, obstacles =>
            {
                obstacles.Fence(0, 1.5f);
                obstacles.Hatch(0);
                obstacles.Spin(1, 76, 1.7f, 2f);
                obstacles.Hatch(1);
                obstacles.BrickWall(2);
                obstacles.Hatch(2);
                obstacles.Spring(3, .08f, 5.86f);
                obstacles.Spin(3, -94, 1.9f, 2.5f);
                obstacles.Hatch(3);
                obstacles.Fence(4, .7f);
                obstacles.Curtain(4, 2.9f);
                obstacles.Spin(5, 104, 1.7f, 2.1f);
                obstacles.Hatch(5);
                obstacles.Fence(6, 1.8f);
                obstacles.Hatch(6);
                obstacles.FenceAt(7, 1.4f, 1.2f);
                obstacles.Spin(7, -80, 1.4f, 3f);
            },
            (1,-.3f,2.6f), (4,4f,2.8f), (6,1.6f,3f)),
        new("Moonlit Loft", "Smash, squeeze and time every room.", 52, 0x177CAB, 0x173459, 0x6AE6FB,
            new[] { R(2.4f,4.35f), L(2.4f,4.72f), R(2.4f,4.2f), L(2.4f,4.6f),
                R(2.4f,5.17f), L(2.4f,4.14f), R(2.4f,5.2f), L(2.4f,4.6f) },
            3.22f, false, obstacles =>
            {
                obstacles.Fence(0, 1.6f);
                obstacles.Hatch(0);
                obstacles.Spin(1, 83, 1.7f, 2.2f);
                obstacles.Hatch(1);
                obstacles.BrickWall(2);
                obstacles.Hatch(2);
                obstacles.Fence(3, .8f);
                obstacles.Curtain(3, 2.9f);
                obstacles.Hatch(3);
                obstacles.Spring(4, .06f, 5.74f);
                obstacles.Fence(4, 1.7f);
                obstacles.Hatch(4);
                obstacles.Slide(5);
                obstacles.Hatch(5);
                obstacles.BrickWall(6);
                obstacles.Hatch(6);
                obstacles.Fence(7, 1f);
                obstacles.Spin(7, -100, 1.6f, 2.9f);
                obstacles.Hatch(7);
                obstacles.AddLoftFan();
                obstacles.BrickWallAt(8, 1.5f);
            },
            (1,4f,2.6f), (4,2f,2.9f), (6,-.4f,2.8f))
    };
}
