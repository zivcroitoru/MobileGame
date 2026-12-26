using UnityEngine;

internal sealed class CourseBook
{
    public const float Left = -1f, Right = 4.6f, Middle = 1.8f, Height = 3.72f;
    public readonly string Name, Hint;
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
        public readonly bool Split;
        public Opening(int side, float width, float spacing, float rise = 0)
        {
            Half = width / 2;
            X = side < 0 ? Left + Half : side > 0 ? Right - Half : Middle;
            Split = side == 0;
            Spacing = spacing;
            Rise = rise;
        }
    }
    private static Opening L(float w, float h, float rise = 0) => new(-1,w,h,rise);
    private static Opening R(float w, float h, float rise = 0) => new(1,w,h,rise);
    private static Opening C(float w, float h, float rise = 0) => new(0,w,h,rise);

    private CourseBook(string name, string hint, int wall, int interior, int trim, Opening[] route,
        float goalX, bool climb, System.Action<CourseObstacles> buildObstacles,
        params (int room, float x, float y)[] treats)
    {
        Name = name;
        Hint = hint;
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

    public static readonly CourseBook[] All =
    {
        new("Kitchen Counter", "Jump onto the spring for a bank shot!", 0xE44177, 0x90244F, 0xFF9ABC,
            new[] { R(2.48f,4.9f), L(2.8f,3.45f), L(2.34f,5.45f), R(2.54f,3.98f,1.43f) },
            3.21f, false, obstacles =>
            {
                obstacles.Spring(1, 3.39f, -5.7f, true);
                obstacles.Door(2);
            },
            (0,1.62f,1.86f), (2,.39f,2.28f), (3,1.68f,1.74f)),
        new("Living Room Sofa", "Tap in the air to dive. Swipe to dash.", 0x0DB387, 0x106957, 0x62FFCE,
            new[] { R(2.4f,4.82f), C(3.54f,3.68f,.4f), C(3.94f,3.42f), C(3.38f,4.5f), L(2.64f,4.34f,1.09f) },
            3.18f, false, obstacles =>
            {
                obstacles.Door(0);
                obstacles.Door(1);
                obstacles.Door(2);
                obstacles.Door(3);
                obstacles.Spring(5, .22f, 5.18f);
            },
            (1,2.99f,2.68f), (2,1.64f,1.63f), (4,1.76f,2.44f)),
        new("Backyard Patio", "Ride the fans up. Time the sliding gate!", 0x2176EE, 0x16479D, 0x5CE5FF,
            new[] { R(2.58f,4.1f), L(2.92f,4.9f), R(2.35f,3.77f), L(2.7f,4.54f), R(2.98f,4.8f), L(2.55f,3.55f) },
            2.65f, true, obstacles =>
            {
                obstacles.AddPatioFans();
                obstacles.Slide(3);
            },
            (0,3.36f,2.25f), (2,.25f,1.54f), (4,3.36f,2.03f)),
        new("Neon Arcade", "Time your dives between the spinners.", 0x8040EA, 0x482086, 0xC79DFF,
            new[] { L(2.45f,4.7f), C(3.75f,3.88f,.44f), L(2.74f,5.2f,.92f), R(2.68f,3.67f),
                R(2.38f,5.6f), C(3.8f,4.07f,.48f), L(2.6f,4.4f) },
            3.22f, false, obstacles =>
            {
                obstacles.Spin(1, 76, 1.38f, 2.47f);
                obstacles.Door(1);
                obstacles.Spin(3, -94, 1.52f, 2.75f);
                obstacles.Spring(3, .08f, 5.86f);
                obstacles.Door(3);
                obstacles.Spin(5, 104, 1.34f, 3.22f);
                obstacles.Door(5);
                obstacles.Door(6);
                obstacles.Spring(7, .22f, 5.34f);
            },
            (1,-.19f,2.35f), (3,.04f,2.44f), (6,1.86f,2.51f)),
        new("Moonlit Loft", "Bounce off springs and slip past the gates.", 0x177CAB, 0x173459, 0x6AE6FB,
            new[] { R(2.34f,4.35f), R(2.65f,4.72f), C(3.52f,3.9f,.61f), L(2.94f,3.95f,.97f),
                L(2.39f,5.17f), R(2.64f,4.14f), C(3.74f,5.6f), L(2.65f,4.32f,.96f) },
            3.22f, false, obstacles =>
            {
                obstacles.Spin(1, 83, 1.38f, 2.05f);
                obstacles.Door(1);
                obstacles.Door(2);
                obstacles.Door(3);
                obstacles.Door(4);
                obstacles.Slide(5);
                obstacles.Spring(5, .06f, 5.74f);
                obstacles.Door(6);
                obstacles.Spin(7, -116, 2.62f, 2.06f);
                obstacles.AddLoftFan();
            },
            (1,3.5f,2.65f), (4,.37f,2.58f), (7,.35f,2.68f))
    };
}
