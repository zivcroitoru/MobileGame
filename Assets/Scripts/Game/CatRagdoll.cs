using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class CatRagdoll : MonoBehaviour
{
    public const float BodyScale = 1.42f;

    [Header("Ragdoll")]
    [SerializeField] private Rigidbody _pelvis;
    [SerializeField] private PhysicsMaterial _ragdollMaterial;

    [Header("Launch Stability & Spin")]
    [SerializeField, Range(0f, 1.5f)] private float _spinMultiplier = 0.85f;
    [SerializeField, Min(0f)] private float _maxSpinSpeed = 9f;

    [Header("2.5D Plane & Joint Cohesion")]
    [SerializeField, Min(0f)] private float _limbZAllowance = 0.11f;
    [SerializeField, Min(0f)] private float _limbZSpring = 65f;
    [SerializeField, Range(0f, 20f)] private float _limbZDamping = 8f;
    [SerializeField, Range(0f, 1f)] private float _outOfPlaneAngularDamp = 0.12f;
    [SerializeField, Min(0f)] private float _jointLimitSpring = 32f;
    [SerializeField, Min(0f)] private float _jointLimitDamper = 4.5f;

    [Header("Ground & Impact Sensing")]
    [SerializeField] private LayerMask _groundLayers = ~0;
    [SerializeField, Min(0.5f)] private float _hardImpactSpeed = 5f;
    [SerializeField, Min(0.02f)] private float _impactDebounce = 0.08f;

    private readonly HashSet<Collider> _ownColliders = new();
    private readonly HashSet<Rigidbody> _ownBodies = new();
    private CatRecovery _recovery;
    internal LayerMask GroundLayers => _groundLayers;
    public bool TryFloor(out RaycastHit hit) => _recovery.Ground(out hit);
    public bool IsIdle => _recovery != null && _recovery.Active;

    private Collider[] _colliders;
    private Rigidbody[] _bodies;
    private CharacterJoint[] _characterJoints;
    private PhysicsMaterial _runtimeMaterial;
    private float _totalMass;
    private float _planeZ;
    private double _lastImpactTime;
    private double _pounceEnds;
    private Vector2 _pounce;
    private float _slowTime;

    public Rigidbody Pelvis => _pelvis;
    public float TotalMass => _totalMass;
    public bool IsGrounded { get; private set; }
    public int BounceCountSinceLaunch { get; private set; }

    // Direction of a recent dive or dash. Zero once its force is spent.
    public Vector2 Pounce => Time.timeAsDouble < _pounceEnds ? _pounce : Vector2.zero;
    // A swipe needs something to push off: a floor, or any perch the cat has settled on.
    public bool HasFooting => IsGrounded || _slowTime > .12f;

    public event Action<Vector3, Vector3, float> HardImpact;
    // Springs, fans and smashed bricks.
    public event Action Boosted;

    private void Awake()
    {
        transform.localScale = Vector3.one * BodyScale;
        Physics.SyncTransforms();
        // The nose projects past the round skull. Cover it separately so the
        // forehead can still roll along a ramp without catching the side rail.
        var skull = GetComponentInChildren<SphereCollider>();
        if (skull)
        {
            skull.radius = .33f;
            var cheeks = skull.gameObject.AddComponent<CapsuleCollider>();
            cheeks.direction = 0;
            cheeks.center = new Vector3(0, .047f, .087f);
            cheeks.height = .945f;
            cheeks.radius = .267f;
            var muzzle = skull.gameObject.AddComponent<CapsuleCollider>();
            muzzle.direction = 0;
            muzzle.height = .762f;
            muzzle.center = new Vector3(0, -.125f, .188f);
            muzzle.radius = .267f;
        }
        _colliders = GetComponentsInChildren<Collider>(true);
        _bodies = GetComponentsInChildren<Rigidbody>();
        _characterJoints = GetComponentsInChildren<CharacterJoint>(true);

        if (_pelvis != null)
            _planeZ = _pelvis.position.z;

        PhysicsMaterial activeMaterial = GetOrCreateRagdollMaterial();

        foreach (Collider col in _colliders)
        {
            // Cover the cheeks and torso of the skinned model. The imported
            // bone colliders were much narrower than the visible silhouette.
            if (col is BoxCollider body && body.size.x > .2f)
                body.size = new Vector3(.33f, .301f, .302f);
            if (col is CapsuleCollider limb)
            {
                limb.radius = Mathf.Max(limb.radius, .065f);
                if (limb.name is "LeftLeg" or "RightLeg")
                {
                    limb.center = new Vector3(0, .105f, .033f);
                    limb.height = .245f;
                }
                if (limb.direction == 2)
                {
                    limb.height = .48f;
                    limb.center = Vector3.back * .197f;
                }
            }
            _ownColliders.Add(col);
            if (!col.isTrigger && col.sharedMaterial == null)
                col.sharedMaterial = activeMaterial;
        }

        foreach (Rigidbody body in _bodies)
        {
            _ownBodies.Add(body);
            _totalMass += body.mass;

            // Interpolate + continuous collision detection prevent high-speed limb tunneling.
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.solverIterations = 20;
            body.solverVelocityIterations = 12;
            body.maxDepenetrationVelocity = 3f;
            body.maxAngularVelocity = 16f;
        }

        if (_pelvis != null)
        {
            // Keep pelvis pinned to the 2.5D Z plane while preserving existing joint orientation.
            _pelvis.constraints |= RigidbodyConstraints.FreezePositionZ;

            if (_pelvis.GetComponent<CatImpactSensor>() == null)
                _pelvis.gameObject.AddComponent<CatImpactSensor>().Bind(this);
        }

        ConfigureCharacterJoints();
        IgnoreSelfCollisions();
        if (_pelvis != null)
            _recovery = new CatRecovery(this, _bodies, _colliders);
    }

    private void Start()
    {
        // Start standing, without dropping the loose rig onto the first counter.
        _recovery?.StandAt(new Vector2(CourseBook.Current.StartX, 0));
    }

    private void OnEnable()
    {
        if (_colliders != null)
            IgnoreSelfCollisions();
    }

    private void OnDestroy()
    {
        if (_runtimeMaterial != null)
            Destroy(_runtimeMaterial);
    }

    private void FixedUpdate()
    {
        if (_pelvis == null || _bodies == null)
            return;

        _recovery.Tick();
        IsGrounded = IsIdle || _recovery.Ground(out _);
        _slowTime = GetAverageVelocity().sqrMagnitude < 1f ? _slowTime + Time.fixedDeltaTime : 0f;
        if (IsIdle) return;
        // Limit speed on multi-storey falls without removing the angular motion
        // of the limbs or weakening the fans on the way up.
        float fall = -GetAverageVelocity().y;
        if (fall > 13.6f) ApplyUniformVelocityChange(Vector3.up * (fall - 13.6f));
        StabilizeLimbsToPlane(Time.fixedDeltaTime);
    }

    public bool OwnsRigidbody(Rigidbody body)
    {
        return body != null && _ownBodies.Contains(body);
    }

    public Vector3 GetAverageVelocity()
    {
        if (IsIdle || _totalMass <= 0f || _bodies == null)
            return Vector3.zero;

        Vector3 momentum = Vector3.zero;
        foreach (Rigidbody body in _bodies)
            momentum += body.linearVelocity * body.mass;

        return momentum / _totalMass;
    }

    public void Launch(
        float direction,
        float horizontalImpulse,
        float upwardImpulse,
        float maxSpeed,
        float maxUpwardSpeed,
        float launchSpin)
    {
        direction = direction >= 0f ? 1f : -1f;
        Vector2 impulse = new Vector2(
            direction * Mathf.Max(0f, horizontalImpulse),
            Mathf.Max(0f, upwardImpulse));

        LaunchVector(impulse, maxSpeed, maxUpwardSpeed, launchSpin);
    }

    public void LaunchVector(
        Vector2 impulseXY,
        float maxHorizontalSpeed,
        float maxUpwardSpeed,
        float launchSpin)
    {
        if (_totalMass <= 0f || _pelvis == null)
            return;

        _recovery.Release();
        float direction = impulseXY.x >= 0f ? 1f : -1f;
        Vector3 averageVelocity = GetAverageVelocity();

        // Cancel downward falling speed before applying lift so every swipe feels crisp and consistent.
        float cancelFallY = averageVelocity.y < 0f ? -averageVelocity.y : 0f;
        float currentUpward = Mathf.Max(0f, averageVelocity.y);
        float desiredUpDelta = Mathf.Max(0f, impulseXY.y) / _totalMass;
        float clampedUpDelta = Mathf.Min(desiredUpDelta, Mathf.Max(0f, maxUpwardSpeed - currentUpward));

        // Allow snappy directional reversals without fighting stale horizontal drift.
        float currentAlongDir = averageVelocity.x * direction;
        float cancelOppositeX = currentAlongDir < 0f ? -currentAlongDir * 0.75f : 0f;
        float desiredHorizDelta = Mathf.Abs(impulseXY.x) / _totalMass;
        float clampedHorizDelta = Mathf.Min(
            desiredHorizDelta,
            Mathf.Max(0f, maxHorizontalSpeed - Mathf.Max(0f, currentAlongDir)));

        Vector3 velocityChange = new Vector3(
            direction * (cancelOppositeX + clampedHorizDelta),
            cancelFallY + clampedUpDelta,
            0f);

        ApplyUniformVelocityChange(velocityChange);
        ApplyFlipSpin(direction, launchSpin);

        BounceCountSinceLaunch = 0;
        IsGrounded = false;
        _slowTime = 0f;
        _pounceEnds = 0;
        Services.Haptics?.Play(Haptic.Launch);
    }

    public void ApplyPounceDrop(float downwardSpeed, float horizontalRetention = 0.25f)
    {
        if (_totalMass <= 0f || _pelvis == null)
            return;

        _recovery.Release();
        Vector3 avg = GetAverageVelocity();
        float targetX = avg.x * Mathf.Clamp01(horizontalRetention);
        float targetY = Mathf.Min(avg.y, -Mathf.Abs(downwardSpeed));

        Vector3 velocityChange = new Vector3(targetX - avg.x, targetY - avg.y, 0f);
        ApplyUniformVelocityChange(velocityChange);

        // Gentle forward tuck spin to emphasize the downward pounce.
        float spinDir = Mathf.Abs(avg.x) > 0.2f ? Mathf.Sign(avg.x) : 1f;
        ApplyFlipSpin(spinDir, 3.2f);
        StartPounce(Vector2.down);
    }

    public void ApplyPounceDash(float direction, float dashHorizontalSpeed, float minUpwardSpeed)
    {
        if (_totalMass <= 0f || _pelvis == null)
            return;

        direction = direction >= 0f ? 1f : -1f;
        _recovery.Release();
        Vector3 avg = GetAverageVelocity();

        float targetX = direction * Mathf.Max(Mathf.Abs(dashHorizontalSpeed), Mathf.Max(0f, avg.x * direction));
        float targetY = Mathf.Max(avg.y, minUpwardSpeed);

        Vector3 velocityChange = new Vector3(targetX - avg.x, targetY - avg.y, 0f);
        ApplyUniformVelocityChange(velocityChange);
        ApplyFlipSpin(direction, 4.5f);
        StartPounce(Vector2.right * direction);
    }

    private void StartPounce(Vector2 direction)
    {
        _pounce = direction;
        _pounceEnds = Time.timeAsDouble + .6;
    }

    public void RestAtGoal(Vector2 feet) => _recovery.SettleAt(feet, true);

    public void Boost(Vector2 velocity)
    {
        _recovery.Release();
        Vector3 change = (Vector3)velocity - GetAverageVelocity();
        ApplyUniformVelocityChange(change);
        ApplyFlipSpin(Mathf.Sign(velocity.x), 5f);
        IsGrounded = false;
        _pounceEnds = 0;
        Boosted?.Invoke();
    }

    internal void NotifyCollision(Collision collision)
    {
        if (collision == null || collision.contactCount == 0)
            return;

        if (_ownColliders.Contains(collision.collider))
            return;

        double now = Time.timeAsDouble;
        if (now - _lastImpactTime < _impactDebounce)
            return;

        float impactSpeed = collision.relativeVelocity.magnitude;
        if (impactSpeed < 2.2f)
            return;

        _lastImpactTime = now;
        BounceCountSinceLaunch++;

        if (impactSpeed >= _hardImpactSpeed)
        {
            ContactPoint contact = collision.GetContact(0);
            HardImpact?.Invoke(contact.point, contact.normal, impactSpeed);
        }
    }

    private void ApplyUniformVelocityChange(Vector3 velocityChange)
    {
        foreach (Rigidbody body in _bodies)
        {
            if (body.isKinematic)
                continue;

            body.WakeUp();
            body.AddForce(velocityChange, ForceMode.VelocityChange);
        }
    }

    private void ApplyFlipSpin(float direction, float launchSpin)
    {
        if (_pelvis.isKinematic || launchSpin <= 0f)
            return;

        float currentSpin = -_pelvis.angularVelocity.z * direction;
        float availableSpin = Mathf.Max(0f, _maxSpinSpeed - currentSpin);
        float addedSpin = Mathf.Min(launchSpin * _spinMultiplier, availableSpin);

        if (addedSpin <= 0) return;

        // Rotate about the whole rig's mass center. Neighboring joint anchors
        // start with matching velocities, so the impulse produces a true tumble.
        Vector3 center = Vector3.zero;
        foreach (var body in _bodies)
            center += body.worldCenterOfMass * (body.mass / _totalMass);
        var spin = Vector3.back * (direction * addedSpin);
        foreach (var body in _bodies)
        {
            Vector3 tangent = Vector3.Cross(spin, body.worldCenterOfMass - center);
            body.AddForce(tangent, ForceMode.VelocityChange);
            body.AddTorque(spin, ForceMode.VelocityChange);
        }
    }

    private void StabilizeLimbsToPlane(float dt)
    {
        float dampFactor = Mathf.Clamp01(1f - _limbZDamping * dt);
        float angularKeep = 1f - _outOfPlaneAngularDamp;

        foreach (Rigidbody body in _bodies)
        {
            if (body == _pelvis || body.isKinematic)
                continue;

            Vector3 vel = body.linearVelocity;
            float zOffset = body.position.z - _planeZ;

            if (Mathf.Abs(zOffset) > _limbZAllowance)
            {
                float excess = zOffset - Mathf.Sign(zOffset) * _limbZAllowance;
                vel.z -= excess * _limbZSpring * dt;
            }

            vel.z *= dampFactor;
            body.linearVelocity = vel;

            // Keep limbs expressive without twisting wildly around X/Y out of the 2.5D plane.
            Vector3 angVel = body.angularVelocity;
            angVel.x *= angularKeep;
            angVel.y *= angularKeep;
            body.angularVelocity = angVel;
        }
    }

    private void LateUpdate() => _recovery?.Animate();

    private void ConfigureCharacterJoints()
    {
        if (_characterJoints == null)
            return;

        SoftJointLimitSpring softSpring = new SoftJointLimitSpring
        {
            spring = _jointLimitSpring,
            damper = _jointLimitDamper
        };

        foreach (CharacterJoint joint in _characterJoints)
        {
            joint.twistLimitSpring = softSpring;
            joint.swingLimitSpring = softSpring;
            joint.enableProjection = true;
            joint.projectionDistance = 0.015f;
            joint.projectionAngle = 15f;
            joint.enablePreprocessing = false;
        }
    }

    private PhysicsMaterial GetOrCreateRagdollMaterial()
    {
        if (_ragdollMaterial != null)
            return _ragdollMaterial;

        _runtimeMaterial = new PhysicsMaterial("CatRagdollRuntime")
        {
            dynamicFriction = 0.14f,
            staticFriction = 0.21f,
            bounciness = 0.36f,
            frictionCombine = PhysicsMaterialCombine.Minimum,
            bounceCombine = PhysicsMaterialCombine.Maximum
        };

        return _runtimeMaterial;
    }

    private void IgnoreSelfCollisions()
    {
        for (int i = 0; i < _colliders.Length; i++)
        {
            for (int j = i + 1; j < _colliders.Length; j++)
                Physics.IgnoreCollision(_colliders[i], _colliders[j], true);
        }
    }

    private sealed class CatImpactSensor : MonoBehaviour
    {
        private CatRagdoll _owner;

        public void Bind(CatRagdoll owner) => _owner = owner;

        private void OnCollisionEnter(Collision collision)
        {
            if (_owner != null)
                _owner.NotifyCollision(collision);
        }
    }
}
