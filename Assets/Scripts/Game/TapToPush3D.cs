using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Save as TapToPush3D.cs (the file name must match the MonoBehaviour).
[DisallowMultipleComponent]
[RequireComponent(typeof(CatRagdoll))]
public class TapToPush3D : MonoBehaviour
{
    public enum MidFlightActionType
    {
        None,
        PounceDrop,
        PounceDash
    }

    [Header("Launch Force (N·s, tuned for g = -22 m/s²)")]
    [SerializeField, Min(0f)] private float _horizontalImpulse = 42f;
    [SerializeField, Min(0f)] private float _upwardImpulse = 54f;
    [SerializeField, Min(0.1f)] private float _maxSpeed = 9.8f;
    [SerializeField, Min(0.1f)] private float _maxUpwardSpeed = 10.8f;
    [SerializeField, Min(0f)] private float _launchSpin = 7.5f;
    [SerializeField, Min(0f)] private float _tapCooldown = 0.22f;
    [Tooltip("A swipe made just before landing still counts for this long.")]
    [SerializeField, Min(0f)] private float _landingGrace = 0.22f;

    [Header("Directional Swipe Control")]
    [SerializeField, Range(0.01f, 0.15f)] private float _minimumSwipeScreenHeight = 0.035f;
    [SerializeField, Range(0.05f, 0.6f)] private float _fullPowerSwipeScreenHeight = 0.24f;
    [SerializeField, Range(0.1f, 1f)] private float _minimumSwipePower = 0.72f;
    [SerializeField, Range(1f, 2f)] private float _maximumSwipePower = 1.32f;
    [SerializeField, Range(0f, 0.5f)] private float _upSwipeBonus = 0.2f;
    [SerializeField, Range(15f, 55f)] private float _minLaunchElevationDeg = 28f;
    [SerializeField, Range(55f, 85f)] private float _maxLaunchElevationDeg = 74f;
    [SerializeField] private bool _allowTap = true;

    [Header("Mid-Flight Tap Drop / Dash")]
    [SerializeField] private bool _enableMidFlightAction = true;
    [SerializeField, Min(0.05f)] private float _midFlightActivationDelay = 0.14f;
    [SerializeField, Min(0.02f)] private float _groundedRechargeTime = 0.06f;
    [SerializeField, Min(2f)] private float _pounceDropSpeed = 12.5f;
    [SerializeField, Range(0f, 0.6f)] private float _pounceDropHorizontalRetention = 0.25f;
    [SerializeField, Min(2f)] private float _pounceDashSpeed = 7.5f;
    [SerializeField, Min(0f)] private float _pounceDashMinUpwardSpeed = 2.8f;

    private readonly List<RaycastResult> _uiHits = new();
    private PointerEventData _pointer;
    private CatRagdoll _ragdoll;
    private bool _trackingPress;
    private bool _launchQueued;
    private bool _firstSwipeSent;
    private bool _hasMidFlightCharge;
    private Vector2 _pressStart;
    private Vector2 _queuedImpulse;
    private float _queuedDirection;
    private float _queuedSpin;
    private MidFlightActionType _queuedMidFlightAction;
    private float _groundedTimer;
    private double _lastLaunchTime;
    private double _nextPushTime;
    private double _launchExpires;

    public float LaunchDirection { get; private set; } = 1f;
    // Turned off when the run is out of moves.
    public bool CanMove { get; set; } = true;
    public bool HasMidFlightCharge => _hasMidFlightCharge;

    public bool CanUseAirMove => CanMove && _enableMidFlightAction && _hasMidFlightCharge &&
        !_ragdoll.IsGrounded && Time.timeAsDouble >= _lastLaunchTime + _midFlightActivationDelay;

    public event Action FirstSwipePerformed;
    public event Action<Vector2> Launched;
    public event Action<MidFlightActionType, float> MidFlightActionTriggered;
    public event Action<Vector2> SwipeBegan;
    public event Action<Vector2> SwipeUpdated;
    public event Action<Vector2, bool> SwipeEnded;

    private void Awake()
    {
        _ragdoll = GetComponent<CatRagdoll>();
        if (_ragdoll.Pelvis == null)
        {
            Debug.LogError("TapToPush3D needs a pelvis Rigidbody on CatRagdoll.", this);
            enabled = false;
        }
        _ragdoll.Boosted += Recharge;
    }

    private void OnDestroy()
    {
        if (_ragdoll) _ragdoll.Boosted -= Recharge;
    }

    private void Recharge() => _hasMidFlightCharge = _enableMidFlightAction;

    private void OnDisable()
    {
        if (_trackingPress)
            SwipeEnded?.Invoke(_pressStart, false);

        _trackingPress = false;
        _launchQueued = false;
        _queuedMidFlightAction = MidFlightActionType.None;
    }

    private void Update()
    {
        // Read touch and mouse in Update, then apply physics in FixedUpdate.
        var touch = Touchscreen.current?.primaryTouch;
        if (touch != null && (touch.press.isPressed ||
                              touch.press.wasPressedThisFrame ||
                              touch.press.wasReleasedThisFrame))
        {
            Vector2 position = touch.position.ReadValue();
            if (touch.press.wasPressedThisFrame) BeginGesture(position);
            else if (_trackingPress && touch.press.isPressed) SwipeUpdated?.Invoke(position);
            if (touch.press.wasReleasedThisFrame) EndGesture(position);
            return;
        }

        var mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 mousePosition = mouse.position.ReadValue();
        if (mouse.leftButton.wasPressedThisFrame) BeginGesture(mousePosition);
        else if (_trackingPress && mouse.leftButton.isPressed) SwipeUpdated?.Invoke(mousePosition);
        if (mouse.leftButton.wasReleasedThisFrame) EndGesture(mousePosition);
    }

    private void BeginGesture(Vector2 position)
    {
        _trackingPress = false;
        if (HasPendingPhysicsAction() || !IsValidScreenPoint(position) || IsOverInteractiveUI(position))
            return;

        _pressStart = position;
        _trackingPress = true;
        SwipeBegan?.Invoke(position);
    }

    private void EndGesture(Vector2 position)
    {
        if (!_trackingPress) return;
        _trackingPress = false;

        if (HasPendingPhysicsAction() || !IsValidScreenPoint(position))
        {
            SwipeEnded?.Invoke(position, false);
            return;
        }

        Vector2 drag = position - _pressStart;
        float screenHeight = Mathf.Max(1f, Screen.height);
        float swipeFraction = drag.magnitude / screenHeight;
        bool isSwipe = swipeFraction >= _minimumSwipeScreenHeight;
        SwipeEnded?.Invoke(position, isSwipe);

        if (!CanMove || TryQueueMidFlightAction(drag, isSwipe))
            return;

        if (Time.timeAsDouble < _nextPushTime)
            return;

        if (!isSwipe && !_allowTap)
            return;

        float minimumHorizontalDistance = _minimumSwipeScreenHeight * screenHeight;
        float direction = isSwipe && Mathf.Abs(drag.x) >= minimumHorizontalDistance * 0.65f
            ? Mathf.Sign(drag.x)
            : (_pressStart.x < Screen.width * 0.5f ? -1f : 1f);

        float swipeT = Mathf.InverseLerp(
            _minimumSwipeScreenHeight,
            Mathf.Max(_minimumSwipeScreenHeight + 0.001f, _fullPowerSwipeScreenHeight),
            swipeFraction);
        float power = isSwipe
            ? Mathf.Lerp(_minimumSwipePower, _maximumSwipePower, swipeT)
            : 0.92f;

        // Compute directional arc from swipe angle so shallow swipes thread overhangs
        // and steep swipes lob cleanly onto upper platforms.
        float baseMagnitude = new Vector2(_horizontalImpulse, _upwardImpulse).magnitude;
        float elevationRad;
        if (isSwipe)
        {
            float rawAngleDeg = Mathf.Atan2(Mathf.Max(0f, drag.y), Mathf.Max(1f, Mathf.Abs(drag.x))) * Mathf.Rad2Deg;
            float clampedDeg = Mathf.Clamp(rawAngleDeg, _minLaunchElevationDeg, _maxLaunchElevationDeg);
            elevationRad = clampedDeg * Mathf.Deg2Rad;
        }
        else
        {
            elevationRad = Mathf.Atan2(_upwardImpulse, _horizontalImpulse);
        }

        float upwardT = Mathf.Clamp01(drag.y / (screenHeight * 0.25f));
        float upwardBoost = 1f + upwardT * _upSwipeBonus;

        float impulseX = Mathf.Cos(elevationRad) * baseMagnitude * power;
        float impulseY = Mathf.Sin(elevationRad) * baseMagnitude * power * upwardBoost;

        _queuedDirection = direction;
        _queuedImpulse = new Vector2(direction * impulseX, impulseY);
        _queuedSpin = _launchSpin * Mathf.Clamp(power, 0.75f, 1.25f);
        _launchQueued = true;
        _launchExpires = Time.timeAsDouble + _landingGrace;
    }

    private bool TryQueueMidFlightAction(Vector2 drag, bool isSwipe)
    {
        if (!CanUseAirMove) return false;

        bool isDownwardSwipe = isSwipe && drag.y < 0f && Mathf.Abs(drag.y) >= Mathf.Abs(drag.x) * 0.85f;
        if (!isSwipe || isDownwardSwipe)
        {
            _queuedMidFlightAction = MidFlightActionType.PounceDrop;
            _queuedDirection = LaunchDirection;
            return true;
        }

        _queuedMidFlightAction = MidFlightActionType.PounceDash;
        _queuedDirection = Mathf.Abs(drag.x) > 1f
            ? Mathf.Sign(drag.x)
            : (_pressStart.x < Screen.width * 0.5f ? -1f : 1f);
        return true;
    }

    private void FixedUpdate()
    {
        // Recharge the single mid-flight charge once the cat touches a surface cleanly.
        if (_ragdoll.IsGrounded)
        {
            _groundedTimer += Time.fixedDeltaTime;
            if (_groundedTimer >= _groundedRechargeTime)
                _hasMidFlightCharge = true;
        }
        else
        {
            _groundedTimer = 0f;
        }

        if (_queuedMidFlightAction != MidFlightActionType.None)
        {
            MidFlightActionType action = _queuedMidFlightAction;
            _queuedMidFlightAction = MidFlightActionType.None;
            _hasMidFlightCharge = false;
            _nextPushTime = Time.timeAsDouble + _tapCooldown * 0.75f;

            if (action == MidFlightActionType.PounceDrop)
            {
                _ragdoll.ApplyPounceDrop(_pounceDropSpeed, _pounceDropHorizontalRetention);
            }
            else if (action == MidFlightActionType.PounceDash)
            {
                LaunchDirection = _queuedDirection;
                _ragdoll.ApplyPounceDash(LaunchDirection, _pounceDashSpeed, _pounceDashMinUpwardSpeed);
            }

            PawSound.Play(PawSound.Cue.Dash);
            MidFlightActionTriggered?.Invoke(action, LaunchDirection);
            return;
        }

        if (!_launchQueued) return;
        // One launch per landing. Without this, repeated swipes fly past every obstacle.
        if (!_ragdoll.HasFooting)
        {
            if (Time.timeAsDouble > _launchExpires) _launchQueued = false;
            return;
        }
        _launchQueued = false;

        LaunchDirection = _queuedDirection;
        _lastLaunchTime = Time.timeAsDouble;
        _nextPushTime = _lastLaunchTime + _tapCooldown;
        _hasMidFlightCharge = _enableMidFlightAction;
        _groundedTimer = 0f;

        if (!_firstSwipeSent)
        {
            _firstSwipeSent = true;
            FirstSwipePerformed?.Invoke();
        }

        _ragdoll.LaunchVector(
            _queuedImpulse,
            _maxSpeed,
            _maxUpwardSpeed,
            _queuedSpin);

        Launched?.Invoke(_queuedImpulse);
        PawSound.Play(PawSound.Cue.Jump);
    }

    private bool HasPendingPhysicsAction()
    {
        return _launchQueued || _queuedMidFlightAction != MidFlightActionType.None;
    }

    private static bool IsValidScreenPoint(Vector2 position)
    {
        return position.x >= 0f && position.x <= Screen.width &&
               position.y >= 0f && position.y <= Screen.height;
    }

    private bool IsOverInteractiveUI(Vector2 position)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        _pointer ??= new PointerEventData(eventSystem);
        _pointer.Reset();
        _pointer.position = position;
        _uiHits.Clear();
        eventSystem.RaycastAll(_pointer, _uiHits);

        foreach (RaycastResult hit in _uiHits)
        {
            if (hit.module is GraphicRaycaster &&
                (ExecuteEvents.GetEventHandler<IPointerDownHandler>(hit.gameObject) != null ||
                 ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject) != null))
                return true;
        }
        return false;
    }
}
