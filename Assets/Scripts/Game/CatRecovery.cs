using UnityEngine;

// Only drive the rig with animation while every bone is kinematic.
// The imported controller defaults to Run and the idle clip is non-looping.
internal sealed class CatRecovery
{
    private readonly CatRagdoll _cat;
    private readonly Rigidbody[] _bodies;
    private readonly Collider[] _shapes;
    private readonly AnimationClip _idle;
    private readonly Transform[] _bones;
    private readonly Quaternion[] _rotations;
    private readonly Quaternion _facing;
    private readonly RaycastHit[] _hits = new RaycastHit[20];
    private readonly Collider[] _clearance = new Collider[32];
    private Vector3 _from, _feet;
    private float _elapsed, _settled;
    private bool _finished;
    private Quaternion _startFacing, _endFacing;
    public bool Active { get; private set; }

    public CatRecovery(CatRagdoll cat, Rigidbody[] bodies, Collider[] shapes)
    {
        _cat = cat;
        _bodies = bodies;
        _shapes = shapes;
        _facing = cat.transform.rotation;
        var animator = cat.GetComponent<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.enabled = false;
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                if (clip.name.EndsWith("_Idle")) _idle = clip;
        }
        _bones = cat.Pelvis.GetComponentsInChildren<Transform>();
        _rotations = new Quaternion[_bones.Length];
    }

    public bool Ground(out RaycastHit floor)
    {
        floor = default;
        var origin = _cat.Pelvis.position + Vector3.up * .12f;
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, _hits, .81f,
            _cat.GroundLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = _hits[i];
            if (hit.rigidbody != null || hit.normal.y < .85f) continue;
            if (!floor.collider || hit.distance < floor.distance) floor = hit;
        }
        return floor.collider != null;
    }

    public void StandAt(Vector2 feet)
    {
        if (!_idle) return;
        SettleAt(feet);
        _elapsed = .25f;
        Animate();
        Physics.SyncTransforms();
    }

    public void Tick()
    {
        if (Active || !_idle) return;
        bool supported = Ground(out var floor);
        Vector3 v = _cat.GetAverageVelocity();
        _settled = supported && Mathf.Abs(v.y) < .65f && Mathf.Abs(v.x) < .95f
            ? _settled + Time.fixedDeltaTime : 0f;
        if (_settled < .24f || floor.normal.y < .998f) return;
        // Do not straighten the rig through a cushion or a moving obstacle.
        if (floor.collider.name != "Shelf" && floor.collider.name != "Base") return;

        Bounds b = floor.collider.bounds;
        if (b.size.x < 1.48f) return;
        // Reserve room for the head and tail when getting up next to a wall.
        // The base extends past both walls. Always recover inside the cutaway.
        float left = Mathf.Max(CourseBook.Left, b.min.x);
        float right = Mathf.Min(CourseBook.Right, b.max.x);
        float margin = Mathf.Min(.89f, (right - left) * .5f);
        float x = Mathf.Clamp(_cat.Pelvis.position.x + .13f, left + margin, right - margin);
        var feet = new Vector2(x, floor.point.y);
        int count = Physics.OverlapBoxNonAlloc(feet + Vector2.up * .72f, new Vector3(.78f,.68f,.39f),
            _clearance, Quaternion.identity, _cat.GroundLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (!_cat.OwnsRigidbody(_clearance[i].attachedRigidbody)) return;
        SettleAt(feet);
    }

    public void SettleAt(Vector2 feet, bool finished = false)
    {
        _finished = finished;
        _from = _cat.Pelvis.transform.position;
        _feet = feet;
        _startFacing = _cat.transform.rotation;
        var course = CourseBook.Current;
        int row = course.RoomAt(feet.y);
        float target = row < course.Route.Length ? course.Route[row].X : course.Goal.x;
        float turn = finished ? 78 : target > feet.x ? 18 : 162;
        _endFacing = Quaternion.AngleAxis(turn, Vector3.up) * _facing;
        _elapsed = 0;
        for (int i = 0; i < _bones.Length; i++) _rotations[i] = _bones[i].localRotation;
        if (!Active)
        {
            foreach (var body in _bodies)
            {
                body.linearVelocity = body.angularVelocity = Vector3.zero;
                body.interpolation = RigidbodyInterpolation.None;
                body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                body.isKinematic = true;
            }
        }
        Active = true;
    }

    public void Animate()
    {
        if (!Active || !_idle) return;
        _elapsed += Time.deltaTime;
        float t = Mathf.SmoothStep(0, 1, _elapsed / (_finished ? .39f : .24f));
        _idle.SampleAnimation(_cat.gameObject, Mathf.Repeat(_elapsed, _idle.length));
        _cat.transform.localScale = Vector3.one * CatRagdoll.BodyScale;
        var facing = Quaternion.Slerp(_startFacing, _endFacing, t);
        _cat.transform.SetPositionAndRotation(_feet, facing);
        if (t >= 1) return;

        var root = _cat.Pelvis.transform;
        root.position = Vector3.Lerp(_from, root.position, t) + Vector3.up * (.13f * Mathf.Sin(t * Mathf.PI));
        for (int i = 0; i < _bones.Length; i++)
            _bones[i].localRotation = Quaternion.Slerp(_rotations[i], _bones[i].localRotation, t);

        // During the roll upright the rig is kinematic. Keep its entire swept
        // pose inside the room even if it landed upside down against a wall.
        Physics.SyncTransforms();
        var pose = new Bounds(root.position, Vector3.zero);
        foreach (var shape in _shapes)
            if (shape.enabled && !shape.isTrigger) pose.Encapsulate(shape.bounds);
        float dx = Mathf.Max(0, CourseBook.Left - pose.min.x) + Mathf.Min(0, CourseBook.Right - pose.max.x);
        root.position += new Vector3(dx, Mathf.Max(0, _feet.y - pose.min.y), 0);
    }

    public void Release()
    {
        _settled = 0;
        if (!Active || _finished) return;
        Active = false;
        // A tap during the get-up must use the currently visible pose.
        Physics.SyncTransforms();
        foreach (var body in _bodies)
        {
            body.isKinematic = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
        }
    }
}
