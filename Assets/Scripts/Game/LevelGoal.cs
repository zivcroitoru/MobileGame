using UnityEngine;

public class LevelGoal : MonoBehaviour
{
    [SerializeField] private Rigidbody _catPelvis;
    [SerializeField] private LevelResultController _result;

    [SerializeField] private GameObject[] _previewObjects;
    public PawCourse Course { get; private set; }

    private CatRagdoll _catRagdoll;
    private bool _triggered;
    private TapToPush3D _input;
    private int _moves, _used;
    private float _sinceMove, _resting;

    public int MovesLeft => Mathf.Max(0, _moves - _used);

    public Rigidbody CatPelvis => _catPelvis;
    public LevelResultController Result => _result;

    private void Awake()
    {
        if (!_catPelvis) return;
        _catRagdoll = _catPelvis.GetComponentInParent<CatRagdoll>();
        foreach (var preview in _previewObjects)
            if (preview) preview.SetActive(false);

        GetComponent<MeshRenderer>().enabled = false;
        transform.position = CourseBook.Current.Goal + Vector2.up * .5f;
        transform.localScale = new Vector3(1.22f, 1.06f, 1.5f);
        Course = new GameObject("Paw Path - " + CourseBook.Current.Name).AddComponent<PawCourse>();
        var body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        Course.Build(_catRagdoll, body);
        _input = _catRagdoll.GetComponent<TapToPush3D>();
        _input.Launched += OnLaunched;
        _input.MidFlightActionTriggered += OnAirMove;
        RefreshMoves();
    }

    private void OnDestroy()
    {
        if (!_input) return;
        _input.Launched -= OnLaunched;
        _input.MidFlightActionTriggered -= OnAirMove;
    }

    // Also called when the shop closes, since moves can be bought before the first launch.
    public void RefreshMoves()
    {
        _moves = CourseBook.Current.Moves;
        if (Services.Save != null && Services.Config != null)
        {
            var progress = new PlayerProgress(Services.Save, Services.Config.Economy);
            _moves += progress.ExtraMoves(progress.MoveTier);
        }
        _input.CanMove = MovesLeft > 0;
    }

    private void OnLaunched(Vector2 _) => UseMove();
    private void OnAirMove(TapToPush3D.MidFlightActionType _, float direction) => UseMove();

    // Every jump, dive and dash costs one move.
    private void UseMove()
    {
        _used++;
        _sinceMove = _resting = 0;
        _input.CanMove = MovesLeft > 0;
    }

    // The last move plays out in full, including springs and fans.
    private void FixedUpdate()
    {
        if (_triggered || !_input || MovesLeft > 0) return;
        _sinceMove += Time.fixedDeltaTime;
        bool still = _sinceMove > .5f && _catRagdoll.HasFooting && _catRagdoll.GetAverageVelocity().magnitude < .6f;
        _resting = still ? _resting + Time.fixedDeltaTime : 0;
        // Beside the bowl, wait longer: on the patio it can still slide into the cat.
        var course = CourseBook.Current;
        float wait = course.RoomAt(_catPelvis.position.y) == course.Rooms - 1 ? 2.5f : .8f;
        // The time cap covers a cat held up by a fan or knocked about by a spinner.
        if (_resting < wait && _sinceMove < 10) return;
        _triggered = true;
        _input.enabled = false;
        _result.Lose();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_triggered || _result == null)
            return;

        Rigidbody hitBody = other.attachedRigidbody;
        if (hitBody == null)
            return;

        bool isCat = (_catRagdoll != null && _catRagdoll.OwnsRigidbody(hitBody))
                  || (_catPelvis != null && hitBody == _catPelvis);

        if (!isCat)
            return;

        _triggered = true;
        Course.Celebrate();
        _result.Win(Mathf.Max(1, Course.Stars), Course.BankShots);
    }
}
