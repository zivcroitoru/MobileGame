using UnityEngine;
using static CourseBook;
using static PawArt;

[DefaultExecutionOrder(20)]
public sealed partial class PawCourse : MonoBehaviour
{
    private CourseObstacles _obstacles;
    private CourseCollectibles _collectibles;
    private TapToPush3D _input;
    private CourseBook _course;
    private CatRagdoll _cat;
    private SwipeLaunchVfx _fx;
    private Transform _heart, _shadow;
    private Camera _camera;
    private float _low, _high;
    private bool _done, _started;

    public bool MagnetActive { get => _collectibles.MagnetActive; set => _collectibles.MagnetActive = value; }
    public int Stars => _collectibles.Stars;
    public int BankShots => _collectibles.BankShots;
    public bool OverHatch => _obstacles.OverHatch(_cat.Pelvis.position);
    public int Launches => _collectibles.Launches;
    public float Progress { get; private set; }

    private Rigidbody _goalBody;
    private PhysicsMaterial _slide;

    public void Build(CatRagdoll cat, Rigidbody goal)
    {
        _course = Current;
        _cat = cat;
        _goalBody = goal;
        _input = cat.GetComponent<TapToPush3D>();
        _fx = cat.GetComponent<SwipeLaunchVfx>();
        _low = Mathf.Min(0, _course.LastFloor);
        _high = Mathf.Max(0, _course.LastFloor) + Height;
        _camera = Camera.main;
        _camera.GetComponent<SideScrollCamera>().FrameTower(_low, _high, _course.Climb);
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = _course.Wall;
        BuildShell();
        _slide = new PhysicsMaterial("Polished banks")
        {
            dynamicFriction = .03f, staticFriction = .04f, frictionCombine = PhysicsMaterialCombine.Minimum
        };
        for (int i = 0; i < _course.Route.Length; i++)
        {
            var lane = _course.Route[i];
            float floor = _course.Floor(_course.Climb ? i + 1 : i);
            Deck(Left, lane.X - lane.Half, floor, -lane.Rise, true);
            Deck(lane.X + lane.Half, Right, floor, lane.Rise, true);
        }

        _obstacles = new CourseObstacles(_course, cat, _art, _fx, goal, _slide);
        _course.BuildObstacles(_obstacles);
        BuildPrizes();
        _input.Launched += _collectibles.RecordLaunch;
        _input.FirstSwipePerformed += StartCourse;
    }

    private void StartCourse() => _started = true;

    private void OnDestroy()
    {
        if (_input && _collectibles != null)
        {
            _input.Launched -= _collectibles.RecordLaunch;
            _input.FirstSwipePerformed -= StartCourse;
        }
        if (_slide) Destroy(_slide);
    }

    private void FixedUpdate()
    {
        if (_done || !_cat) return;
        Vector2 p = _cat.Pelvis.position;
        _obstacles.Step(p);
        _collectibles.Collect(p, _cat.BounceCountSinceLaunch, _started);
        if (!_started) return;
        float travel = Mathf.InverseLerp(0, _course.LastFloor, p.y - .34f);
        float opening = .12f * Mathf.InverseLerp(_course.StartX, _course.Route[0].X, p.x);
        float finish = 1 - Mathf.Clamp01(Mathf.Abs(p.x - _course.Goal.x) / 3.5f);
        Progress = Mathf.Max(Progress, Mathf.Max(opening, .84f * travel + (travel > .94f ? .15f * finish : 0)));
    }

    private void Update()
    {
        float t = Time.time;
        _collectibles.Animate(t);
        _obstacles.Animate(t);
        if (!_done) _bowl.position = _goalBody.transform.position + Vector3.down * .5f;
        _heart.localScale = Vector3.one * (1 + .085f * Mathf.Sin(t * 4));
        var p = _cat.Pelvis.transform.position;
        bool grounded = _cat.TryFloor(out var floor);
        _shadow.gameObject.SetActive(grounded && !_done);
        if (grounded)
        {
            _shadow.position = floor.point + floor.normal * .014f + Vector3.back * .2f;
            _shadow.rotation = Quaternion.FromToRotation(Vector3.up, floor.normal) * Quaternion.Euler(90, 0, 0);
        }
    }

    public void Celebrate()
    {
        _done = true;
        _heart.gameObject.SetActive(false);
        var meal = (Vector2)_bowl.position;
        // On the patio the bowl can be right beside the shaft. Make sure
        // the full landing pose and the mat both fit on the upper shelf.
        float bowlX = Mathf.Clamp(meal.x + .37f, _course.Climb ? 3.46f : 3.1f, Right - .85f);
        _camera.GetComponent<SideScrollCamera>().FocusHome(new Vector2(bowlX - .53f, meal.y));
        _input.enabled = false;
        _cat.RestAtGoal(new Vector2(bowlX - 1.13f, meal.y));
        _bowl.position = new Vector3(bowlX, meal.y, 0);
        _fx.Burst(meal + Vector2.up, ColorOf(0xFF95AC));
        PawSound.Play(PawSound.Cue.Finish);
    }
}
