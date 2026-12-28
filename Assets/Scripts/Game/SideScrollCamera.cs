
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class SideScrollCamera : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Rigidbody _target;
    [SerializeField] private TapToPush3D _launchControls;

    [Header("Framing")]
    [SerializeField, Range(0.05f, 0.5f)]
    private float _targetViewportX = 0.3f;

    [SerializeField, Range(-0.5f, 0.5f)]
    private float _verticalOffset = 0.18f;

    [Header("Smooth Following")]
    [SerializeField, Range(0.02f, 0.5f)]
    private float _followSmoothTime = 0.10f;

    [SerializeField, Range(0.02f, 1f)]
    private float _directionSmoothTime = 0.25f;

    private Camera _camera;
    private Vector2 _followVelocity;

    private float _currentLookAhead;
    private float _lookAheadVelocity;

    private bool _tower, _climb, _won;
    private Vector2 _home;
    private float _zoom;
    private float _trackedHeight;
    private bool _hasHeight;

    public void FocusHome(Vector2 home)
    {
        _home = home;
        _won = true;
    }

    private float _bottom, _top;

    public void FrameTower(float bottom, float top, bool climb)
    {
        _bottom = bottom;
        _top = top;
        _tower = true;
        _climb = climb;
        transform.rotation = Quaternion.Euler(6f, 0f, 0);
    }

    private void Awake()
    {
        _camera = GetComponent<Camera>();
    }

    private void Start()
    {
        if (_target == null)
            return;

        // Interpolate physics movement for smooth rendering.
        if (!_target.isKinematic) _target.interpolation = RigidbodyInterpolation.Interpolate;

        float direction = GetLaunchDirection();
        _currentLookAhead = GetLookAhead(direction);

        // Start at the correct position without an initial jump.
        Vector2 initialPosition = ViewCenter();
        transform.position = new Vector3(
            initialPosition.x,
            initialPosition.y,
            transform.position.z
        );
    }

    private void LateUpdate()
    {
        if (_target == null)
            return;

        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        // Smooth direction changes instead of instantly
        // jumping to the other side of the cat.
        float desiredLookAhead =
            GetLookAhead(GetLaunchDirection());

        _currentLookAhead = Mathf.SmoothDamp(
            _currentLookAhead,
            desiredLookAhead,
            ref _lookAheadVelocity,
            _directionSmoothTime,
            Mathf.Infinity,
            dt
        );

        Vector2 targetPosition = ViewCenter();

        // Smooth camera movement with minimal lag.
        Vector2 newPosition = Vector2.SmoothDamp(
            new Vector2(transform.position.x, transform.position.y),
            targetPosition,
            ref _followVelocity,
            _followSmoothTime,
            Mathf.Infinity,
            dt
        );

        // Preserve camera depth.
        transform.position = new Vector3(
            newPosition.x,
            newPosition.y,
            transform.position.z
        );
    }

    private float GetLaunchDirection()
    {
        return _launchControls != null
            ? _launchControls.LaunchDirection
            : 1f;
    }

    private float GetLookAhead(float direction)
    {
        float viewWidth =
            2f * _camera.orthographicSize * _camera.aspect;

        return direction *
            (0.5f - _targetViewportX) * viewWidth;
    }

    private Vector2 ViewCenter()
    {
        Vector2 center = GetTargetPosition();
        if (_tower) center += (Vector2)transform.forward * (transform.position.z / transform.forward.z);
        return center;
    }

    private Vector2 GetTargetPosition()
    {
        // Use the interpolated Transform position instead
        // of sampling the physics center of mass directly.
        Vector3 position = _target.transform.position;

        if (_tower)
        {
            // Hold the entire room width steady even when the player reverses mid-air.
            float size = Mathf.Max(5.36f, 3.26f / _camera.aspect);
            if (_won)
            {
                _zoom = Mathf.MoveTowards(_zoom, 1, Time.deltaTime * 1.55f);
                float t = Mathf.SmoothStep(0, 1, _zoom);
                _camera.orthographicSize = size * Mathf.Lerp(1, .56f, t);
                return Vector2.Lerp(new Vector2(CourseBook.Middle, Mathf.Clamp(_home.y + 1.2f,
                    _bottom + 3.2f, _top - 3.2f)), _home + Vector2.up * .91f, t);
            }
            _camera.orthographicSize = size;
            float margin = size * .61f;
            float mid = (_bottom + _top) / 2;
            // Let a small hop happen inside the frame. Follow the next floor
            // promptly during a long drop, without following each roll of the pelvis.
            float target = position.y + (_climb ? 1.51f : -.91f);
            float slack = _climb ? .38f : .58f;
            _trackedHeight = _hasHeight ? Mathf.Clamp(_trackedHeight, target - slack, target + slack) : target;
            _hasHeight = true;
            float y = Mathf.Clamp(_trackedHeight, Mathf.Min(mid, _bottom + margin),
                Mathf.Max(mid, _top - margin));
            return new Vector2(CourseBook.Middle, y);
        }
        return new Vector2(
            position.x + _currentLookAhead,
            position.y +
                _camera.orthographicSize * _verticalOffset
        );
    }
}
