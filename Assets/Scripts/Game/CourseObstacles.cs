using System.Collections.Generic;
using UnityEngine;
using static CourseBook;

// PawCourse drives these methods in the original physics and animation order.
internal sealed class CourseObstacles
{
    private sealed class Spinner
    {
        public Rigidbody Body;
        public float Speed;
    }

    private sealed class Fan
    {
        public Transform Rotor;
        public Vector2 Center, Velocity;
        public float Cooldown, NextGust;
    }

    private readonly List<Spinner> _spinners = new();
    private readonly List<BrickPanel> _hatches = new();
    private readonly List<Fan> _fans = new();
    private float _gateFloor, _gateHalfHeight;
    private readonly Collider[] _gateContacts = new Collider[24];
    private Rigidbody _slidingGate;
    private readonly CourseBook _course;
    private readonly CatRagdoll _cat;
    private readonly StageArt _art;
    private readonly SwipeLaunchVfx _fx;
    private readonly Rigidbody _goalBody;
    private readonly PhysicsMaterial _slide;

    public CourseObstacles(CourseBook course, CatRagdoll cat, StageArt art, SwipeLaunchVfx fx,
        Rigidbody goalBody, PhysicsMaterial slide)
    {
        _course = course;
        _cat = cat;
        _art = art;
        _fx = fx;
        _goalBody = goalBody;
        _slide = slide;
    }

    public void AddPatioFans()
    {
        for (int i = 0; i < _course.Route.Length; i++)
        {
            var lane = _course.Route[i];
            float y = _course.Floor(i);
            float direction = lane.X > Middle ? -1 : 1;
            float lift = Mathf.Sqrt(44 * (lane.Spacing + 1.93f));
            AddFan(new Vector2(lane.X, y + .21f), new Vector2(0, lift));
            // Only the first shaft blows the cat ashore. After that the player has to
            // dash out near the top, or fall back onto the fan and try again.
            if (i > 0) continue;
            AddFan(new Vector2(lane.X - direction * (lane.Half - .23f),
                y + lane.Spacing + 1.26f), new Vector2(direction * 5.65f, 4.05f));
        }
    }

    public void AddLoftFan() =>
        AddFan(new Vector2(Left + .23f, _course.LastFloor + 1.28f), new Vector2(5.4f, 5.5f));

    // The shelf ends here, next to the opening that leaves the room.
    private float Edge(int row)
    {
        var lane = _course.Route[row];
        return lane.X < Middle ? lane.X + lane.Half + .2f : lane.X - lane.Half - .2f;
    }

    // A half wall between the landing and the way out. Roll into it and you stop.
    public void Fence(int row, float height) => FenceAt(row, Edge(row), height);

    public void FenceAt(int row, float x, float height) => Wall(x, _course.Floor(row), height, true);

    // Hangs from the ceiling, so only a flat swipe gets underneath.
    public void Curtain(int row, float gap) =>
        Wall(Edge(row), _course.Floor(row) + gap, _course.Ceiling(row) - gap, false);

    private void Wall(float x, float bottom, float height, bool standing)
    {
        const float width = .4f;
        var wall = _art.Group(standing ? "Fence" : "Curtain", new Vector2(x, bottom + height * .5f));
        var box = wall.gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(width, height - width * .5f, 2);
        box.center = Vector3.up * (width * (standing ? -.25f : .25f));
        box.sharedMaterial = _slide;
        // Round off the free end so the cat rolls over it instead of balancing on top.
        float tip = (height - width) * (standing ? .5f : -.5f);
        var cap = wall.gameObject.AddComponent<CapsuleCollider>();
        cap.direction = 2;
        cap.radius = width * .5f;
        cap.height = 2.4f;
        cap.center = Vector3.up * tip;
        cap.sharedMaterial = _slide;
        var body = _art.Part(wall, PrimitiveType.Cube, box.center, new Vector3(width, height - width * .5f, 1.5f), 0);
        var round = _art.Part(wall, PrimitiveType.Cylinder, Vector3.up * tip, new Vector3(width, 1.5f, width), 0);
        round.localRotation = Quaternion.Euler(90, 0, 0);
        _art.Tint(body, _course.Trim);
        _art.Tint(round, _course.Trim);
    }

    // Seals the way out of a room until the cat dives through it.
    public void Hatch(int row)
    {
        var lane = _course.Route[row];
        Bricks(new Vector2(lane.X, _course.Floor(row) - .19f), new Vector2(lane.Half * 2, .38f), true);
    }

    public void BrickWall(int row) => BrickWallAt(row, Edge(row));

    // Fills the room from floor to ceiling. Dash into it.
    public void BrickWallAt(int row, float x)
    {
        float height = _course.Ceiling(row);
        Bricks(new Vector2(x, _course.Floor(row) + height * .5f), new Vector2(.4f, height), false);
    }

    private void Bricks(Vector2 center, Vector2 size, bool floor)
    {
        var panel = _art.Group(floor ? "Brick hatch" : "Brick wall", center);
        var box = panel.gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(size.x, size.y, 2);
        int count = Mathf.Max(2, Mathf.RoundToInt((floor ? size.x : size.y) / .56f));
        var bricks = new Transform[count * 2];
        float length = (floor ? size.x : size.y) / count;
        for (int i = 0; i < bricks.Length; i++)
        {
            float along = (i / 2 + .5f - count * .5f) * length;
            float across = (i % 2 - .5f) * .19f;
            int color = (i / 2 + i) % 2 == 0 ? 0xF08A4B : 0xD96A35;
            bricks[i] = _art.Part(panel, PrimitiveType.Cube,
                floor ? new Vector3(along, across, 0) : new Vector3(across, along, 0),
                floor ? new Vector3(length - .045f, .175f, 1.5f) : new Vector3(.185f, length - .045f, 1.5f), color);
        }
        var brick = panel.gameObject.AddComponent<BrickPanel>();
        brick.Bind(_cat, _fx, box, bricks, floor);
        if (floor) _hatches.Add(brick);
    }

    // True while a dive from here would smash through the floor.
    public bool OverHatch(Vector2 p)
    {
        foreach (var hatch in _hatches)
        {
            if (!hatch || hatch.Broken) continue;
            Vector2 offset = p - (Vector2)hatch.transform.position;
            if (Mathf.Abs(offset.x) < 1.1f && offset.y > .8f && offset.y < 3.5f) return true;
        }
        return false;
    }

    public void Spin(int row, float speed, float x, float height)
    {
        var arm = _art.Group("Spinner", new Vector2(x, _course.Floor(row) + height));
        var body = arm.gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        const float width = 1.94f;
        arm.gameObject.AddComponent<BoxCollider>().size = new Vector3(width, .345f, 1.65f);
        _spinners.Add(new Spinner { Body = body, Speed = speed });
        _art.Model("barrier_4x1x1_red", arm, Vector3.zero, new Vector3(width - .035f, .27f, .68f));
        // Faceted hinge caps sit just in front of each paddle.
        var hub = _art.Model("bowl-cereal", arm, Vector3.back * .91f,
            new Vector3(.49f, .14f, .49f), pitch: 90);
        _art.Finish(hub, 11);
        var cap = _art.Model("bowl-cereal", arm, Vector3.back * .99f,
            new Vector3(.37f, .11f, .37f), pitch: 90);
        _art.Finish(cap, 12);
    }

    public void Spring(int row, float x, float kick, bool ramp = false)
    {
        float width = ramp ? 1.84f : 1.62f;
        float tilt = -Mathf.Sign(kick) * (ramp ? 14 : 9);
        float radians = tilt * Mathf.Deg2Rad;
        float height = (width * Mathf.Abs(Mathf.Sin(radians)) + .4f * Mathf.Cos(radians)) * .5f;
        var foot = _art.Group("Spring", new Vector2(x, _course.Floor(row)));
        var pad = _art.Group("Landing surface", Vector2.up * height, foot);
        pad.localRotation = Quaternion.Euler(0, 0, tilt);
        var box = pad.gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(width, .4f, 1.42f);

        _art.Part(foot, PrimitiveType.Cylinder, Vector3.up * .05f, new Vector3(width * .84f, .10f, 1.2f), 0x602659);
        var coil = _art.Coil(foot);
        coil.localPosition = Vector3.up * .08f;
        var cap = _art.Group("Spring cap", Vector2.up * (height + .13f), foot);
        cap.localRotation = pad.localRotation;
        _art.Part(cap, PrimitiveType.Cylinder, Vector3.down * .04f, new Vector3(width, .08f, 1.4f), 0xBF254F);
        _art.Part(cap, PrimitiveType.Cylinder, Vector3.up * .03f, new Vector3(width, .08f, 1.4f), 0xFF6149);
        _art.Part(cap, PrimitiveType.Cylinder, Vector3.up * .071f, new Vector3(width * .70f, .012f, .94f), 0xFFCE38);
        pad.gameObject.AddComponent<CushionSound>().Bind(_cat, kick, cap, coil, _fx);
    }

    public void Slide(int row)
    {
        _gateFloor = _course.Floor(row);
        var gate = _art.Group("Sliding gate", new Vector2(Middle, GateTarget()));
        _slidingGate = gate.gameObject.AddComponent<Rigidbody>();
        _slidingGate.isKinematic = true;
        _slidingGate.interpolation = RigidbodyInterpolation.Interpolate;
        var box = gate.gameObject.AddComponent<BoxCollider>();
        float length = _course.Climb ? 1.04f : 1.6f;
        _gateHalfHeight = length * .5f;
        // Allow for the central brace and the cat's fur when the gate slides past.
        box.size = new Vector3(.39f, length, 1.42f);
        _art.Model("barrier_4x1x1_yellow", gate, Vector3.zero, new Vector3(length, .32f, 1.18f), roll: 90);
        _art.Model("bracing_medium_blue", gate, Vector3.back * .63f, new Vector3(.35f,.35f,.09f), 180);
    }

    private float GateTarget()
    {
        float s = Mathf.SmoothStep(0, 1, .5f + .5f * Mathf.Cos(Time.fixedTime * 2.29f));
        return _gateFloor + (_course.Climb ? .56f + s * 3.03f : .84f + s * 2.04f);
    }

    private void AdvanceGate()
    {
        // Sweep the leading edge before moving a kinematic gate. Wait for the
        // whole cat to clear, then rejoin the cycle without snapping through it.
        float y = _slidingGate.position.y;
        float next = Mathf.MoveTowards(y, GateTarget(), Time.fixedDeltaTime * 5.25f);
        float sign = Mathf.Sign(next - y);
        float edge = (y + next) * .5f + sign * (_gateHalfHeight + .055f);
        var halfSize = new Vector3(.21f, .10f + .5f * Mathf.Abs(next - y), .72f);
        int count = Physics.OverlapBoxNonAlloc(new Vector3(Middle, edge, 0), halfSize,
            _gateContacts, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (_cat.OwnsRigidbody(_gateContacts[i].attachedRigidbody)) return;
        _slidingGate.MovePosition(new Vector3(Middle, next, 0));
    }

    private void AddFan(Vector2 pos, Vector2 velocity)
    {
        var fan = _art.Group("Breeze pad", pos);
        bool lift = velocity.y > 10;
        float angle = lift ? 0 : Mathf.Sign(-velocity.x) * 90;
        fan.localRotation = Quaternion.Euler(0, 0, angle);
        var housing = fan.gameObject.AddComponent<BoxCollider>();
        housing.size = new Vector3(1.46f, .41f, 1.36f);
        _art.Part(fan, PrimitiveType.Cylinder, Vector3.down * .067f, new Vector3(1.46f, .27f, 1.36f), 0x733BDC);
        _art.Part(fan, PrimitiveType.Cylinder, Vector3.up * .055f, new Vector3(1.47f, .06f, 1.37f), 0xAE80FF);
        _art.Part(fan, PrimitiveType.Cylinder, Vector3.up * .09f, new Vector3(1.32f, .03f, 1.25f), 0x361565);
        _art.Part(fan, PrimitiveType.Cylinder, Vector3.up * .17f, new Vector3(.17f, .19f, .17f), 0x452484);
        var axle = _art.Group("Motor", Vector2.up * .27f, fan);
        axle.localRotation = Quaternion.Euler(-14, 0, 0);
        var rotor = _art.Group("Impeller", Vector2.zero, axle);
        for (int i = 0; i < 3; i++)
        {
            var arm = _art.Group("Blade", Vector2.zero, rotor);
            arm.localRotation = Quaternion.Euler(0, 120 * i, 0);
            var blade = _art.Part(arm, PrimitiveType.Sphere, Vector3.right * .39f,
                new Vector3(.61f, .095f, .31f), 0xE8FFFF);
            blade.localRotation = Quaternion.Euler(21, -12, 0);
        }
        _art.Part(axle, PrimitiveType.Sphere, Vector3.zero, new Vector3(.34f, .24f, .34f), 0x7139D7);
        _fans.Add(new Fan { Center = pos, Velocity = velocity, Rotor = rotor });
    }

    public void Step(Vector2 p)
    {
        if (_slidingGate) AdvanceGate();
        if (_course.Climb)
        {
            float x = _course.Goal.x + Mathf.Sin(Time.fixedTime * 1.89f) * .69f;
            _goalBody.MovePosition(new Vector3(x, _course.LastFloor + .5f, 0));
        }
        foreach (var spinner in _spinners)
            spinner.Body.MoveRotation(Quaternion.Euler(0, 0, Time.fixedTime * spinner.Speed + 25));

        foreach (var fan in _fans)
        {
            Vector2 diff = p - fan.Center;
            bool lift = fan.Velocity.y > 10;
            if ((!lift && diff.y < -.47f) || Time.time < fan.Cooldown || Mathf.Abs(diff.x) > (lift ? 1.16f : 1.81f)
                || Mathf.Abs(diff.y) > (lift ? 1.02f : .94f)) continue;
            fan.Cooldown = Time.time + .65f;
            var velocity = fan.Velocity;
            if (lift) velocity.x = -diff.x * 2.1f;
            else if (diff.y < -.2f) velocity.y += .85f;
            _cat.Boost(velocity);
            _fx.Wind(fan.Center, fan.Velocity, 14, true);
            PawSound.Play(PawSound.Cue.Fan);
            break;
        }
    }

    public void Animate(float t)
    {
        foreach (var fan in _fans)
        {
            float surge = Mathf.Clamp01((fan.Cooldown - t - .28f) / .37f);
            fan.Rotor.Rotate(0, (360 + 460 * surge) * Time.deltaTime, 0);
            if (t < fan.NextGust || Mathf.Abs(fan.Center.y - _cat.Pelvis.position.y) > 12) continue;
            fan.NextGust = t + .055f;
            _fx.Wind(fan.Center, fan.Velocity, 1, surge > .25f);
        }
    }
}
