using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[DefaultExecutionOrder(50)]
[RequireComponent(typeof(CatRagdoll))]
[RequireComponent(typeof(TapToPush3D))]
public class SwipeLaunchVfx : MonoBehaviour
{
    [Header("Material")]
    [SerializeField] private Material _particleMaterial;

    [Header("Finger Swipe Trail & Sparkles")]
    [SerializeField] private float _swipePlaneZ = -0.6f;
    [SerializeField, Min(0.02f)] private float _swipeTrailWidth = 0.16f;
    [SerializeField, Min(0.04f)] private float _swipeTrailDuration = 0.16f;
    [SerializeField, Min(0.05f)] private float _dragSparkSpacing = 0.18f;

    [Header("Cat Launch & Flight VFX")]
    [SerializeField, Min(1f)] private float _flightTrailMinSpeed = 5.6f;
    [SerializeField, Min(0.02f)] private float _flightTrailWidth = 0.18f;
    [SerializeField, Min(0.05f)] private float _flightTrailDuration = 0.2f;

    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

    private CatRagdoll _ragdoll;
    private TapToPush3D _push;
    private Camera _camera;

    private Texture2D _discTexture;
    private Texture2D _sparkTexture;
    private Material _discMaterial;
    private Material _sparkMaterial;

    private Transform _fingerTrailTransform;
    private TrailRenderer _fingerTrail;
    private TrailRenderer _flightTrail;
    private ParticleSystem _puffSystem;
    private ParticleSystem _sparkSystem;

    private bool _swiping;
    private Vector2 _currentScreenPos;
    private Vector3 _lastSparkWorldPos;

    private void Awake()
    {
        _ragdoll = GetComponent<CatRagdoll>();
        _push = GetComponent<TapToPush3D>();
        _camera = Camera.main;

        BuildRuntimeMaterials();
        BuildFingerSwipeTrail();
        BuildCatFlightTrail();
        _puffSystem = CreateParticlePool("VFX_DustPuffs", _discMaterial, 96, 15);
        _sparkSystem = CreateParticlePool("VFX_SwipeSparks", _sparkMaterial, 128, 25);
    }

    private void OnEnable()
    {
        if (_push != null)
        {
            _push.SwipeBegan += HandleSwipeBegan;
            _push.SwipeUpdated += HandleSwipeUpdated;
            _push.SwipeEnded += HandleSwipeEnded;
            _push.Launched += HandleLaunched;
            _push.MidFlightActionTriggered += HandleMidFlightAction;
        }

        if (_ragdoll != null)
            _ragdoll.HardImpact += HandleHardImpact;
    }

    private void OnDisable()
    {
        if (_push != null)
        {
            _push.SwipeBegan -= HandleSwipeBegan;
            _push.SwipeUpdated -= HandleSwipeUpdated;
            _push.SwipeEnded -= HandleSwipeEnded;
            _push.Launched -= HandleLaunched;
            _push.MidFlightActionTriggered -= HandleMidFlightAction;
        }

        if (_ragdoll != null)
            _ragdoll.HardImpact -= HandleHardImpact;

        _swiping = false;
        if (_fingerTrail != null)
            _fingerTrail.emitting = false;
    }

    private void OnDestroy()
    {
        if (_fingerTrailTransform != null)
            Destroy(_fingerTrailTransform.gameObject);
        if (_puffSystem != null)
            Destroy(_puffSystem.gameObject);
        if (_sparkSystem != null)
            Destroy(_sparkSystem.gameObject);

        if (_discMaterial != null) Destroy(_discMaterial);
        if (_sparkMaterial != null) Destroy(_sparkMaterial);
        if (_discTexture != null) Destroy(_discTexture);
        if (_sparkTexture != null) Destroy(_sparkTexture);
    }

    private void LateUpdate()
    {
        // Keep the finger trail locked under the thumb after SideScrollCamera moves.
        if (_swiping && _fingerTrailTransform != null)
        {
            Vector3 worldPos = ScreenToSwipeWorld(_currentScreenPos);
            _fingerTrailTransform.position = worldPos;

            float moved = Vector3.Distance(worldPos, _lastSparkWorldPos);
            if (moved >= _dragSparkSpacing)
            {
                Vector3 tangent = (worldPos - _lastSparkWorldPos).normalized;
                EmitDragSparkle(worldPos, tangent);
                _lastSparkWorldPos = worldPos;
            }
        }

        if (_flightTrail != null && _ragdoll != null && _ragdoll.Pelvis != null)
        {
            float speed = _ragdoll.GetAverageVelocity().magnitude;
            _flightTrail.emitting = !_ragdoll.IsGrounded && speed >= _flightTrailMinSpeed;
        }
    }

    private void HandleSwipeBegan(Vector2 screenPos)
    {
        _currentScreenPos = screenPos;
        Vector3 worldPos = ScreenToSwipeWorld(screenPos);
        _lastSparkWorldPos = worldPos;

        if (_fingerTrailTransform != null && _fingerTrail != null)
        {
            _fingerTrail.emitting = false;
            _fingerTrailTransform.position = worldPos;
            _fingerTrail.Clear();
            _fingerTrail.emitting = true;
        }

        _swiping = true;
        EmitStarburst(worldPos, 4, 0.9f, new Color(1f, 0.96f, 0.78f, 0.95f));
    }

    private void HandleSwipeUpdated(Vector2 screenPos)
    {
        _currentScreenPos = screenPos;
    }

    private void HandleSwipeEnded(Vector2 screenPos, bool wasFullSwipe)
    {
        _currentScreenPos = screenPos;
        if (_fingerTrail != null)
            _fingerTrail.emitting = false;

        if (_swiping && wasFullSwipe)
        {
            Vector3 endWorld = ScreenToSwipeWorld(screenPos);
            EmitStarburst(endWorld, 7, 1.55f, new Color(1f, 0.88f, 0.42f, 1f));
        }

        _swiping = false;
    }

    private void HandleLaunched(Vector2 impulse)
    {
        if (_ragdoll == null || _ragdoll.Pelvis == null || _puffSystem == null)
            return;

        Vector3 origin = _ragdoll.Pelvis.position + Vector3.down * 0.18f;
        origin.z = _ragdoll.Pelvis.position.z - 0.15f;

        Vector2 launchDir = impulse.sqrMagnitude > 0.01f ? impulse.normalized : Vector2.up;
        float powerT = Mathf.Clamp01((impulse.magnitude - 45f) / 50f);
        int puffCount = Mathf.RoundToInt(Mathf.Lerp(9f, 15f, powerT));

        for (int i = 0; i < puffCount; i++)
        {
            float spreadRad = Random.Range(-65f, 65f) * Mathf.Deg2Rad;
            Vector2 backDir = Rotate2D(-launchDir, spreadRad);
            float speed = Random.Range(0.9f, 2.8f) * Mathf.Lerp(0.85f, 1.25f, powerT);

            var ep = new ParticleSystem.EmitParams
            {
                position = origin + new Vector3(Random.Range(-0.14f, 0.14f), Random.Range(-0.06f, 0.1f), 0f),
                velocity = new Vector3(backDir.x * speed, Mathf.Max(-0.4f, backDir.y * speed + 0.45f), 0f),
                startSize = Random.Range(0.18f, 0.34f) * Mathf.Lerp(0.9f, 1.2f, powerT),
                startLifetime = Random.Range(0.24f, 0.42f),
                rotation = Random.Range(0f, 360f),
                startColor = new Color(1f, 0.98f, 0.94f, 0.88f)
            };
            _puffSystem.Emit(ep, 1);
        }

        // Accent launch sparkles along the launch vector.
        for (int i = 0; i < 6; i++)
        {
            float spreadRad = Random.Range(-28f, 28f) * Mathf.Deg2Rad;
            Vector2 sparkDir = Rotate2D(launchDir, spreadRad);
            float speed = Random.Range(1.8f, 4.2f);

            var ep = new ParticleSystem.EmitParams
            {
                position = origin + Vector3.up * 0.12f,
                velocity = new Vector3(sparkDir.x * speed, sparkDir.y * speed, 0f),
                startSize = Random.Range(0.14f, 0.24f),
                startLifetime = Random.Range(0.22f, 0.36f),
                rotation = Random.Range(0f, 360f),
                startColor = new Color(1f, 0.88f, 0.45f, 0.95f)
            };
            _sparkSystem.Emit(ep, 1);
        }
    }

    private void HandleMidFlightAction(TapToPush3D.MidFlightActionType action, float direction)
    {
        if (_ragdoll == null || _ragdoll.Pelvis == null || _sparkSystem == null)
            return;

        Vector3 center = _ragdoll.Pelvis.position;
        center.z -= 0.18f;

        if (action == TapToPush3D.MidFlightActionType.PounceDrop)
        {
            // Horizontal shockwave ring + upward trailing streaks on mid-air Pounce Drop.
            for (int i = 0; i < 12; i++)
            {
                float t = (i / 11f) * 2f - 1f;
                var ep = new ParticleSystem.EmitParams
                {
                    position = center + new Vector3(t * 0.12f, 0.05f, 0f),
                    velocity = new Vector3(t * 3.8f, Random.Range(-0.3f, 0.5f), 0f),
                    startSize = Random.Range(0.16f, 0.26f),
                    startLifetime = Random.Range(0.18f, 0.28f),
                    rotation = Random.Range(0f, 360f),
                    startColor = new Color(0.38f, 0.94f, 1f, 1f)
                };
                _sparkSystem.Emit(ep, 1);
            }

            for (int i = 0; i < 6; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = center + new Vector3(Random.Range(-0.18f, 0.18f), 0.15f, 0f),
                    velocity = new Vector3(0f, Random.Range(1.8f, 3.4f), 0f),
                    startSize = Random.Range(0.16f, 0.24f),
                    startLifetime = Random.Range(0.18f, 0.28f),
                    startColor = new Color(1f, 1f, 1f, 0.85f)
                };
                _puffSystem.Emit(ep, 1);
            }
        }
        else if (action == TapToPush3D.MidFlightActionType.PounceDash)
        {
            float backSign = -Mathf.Sign(direction);
            for (int i = 0; i < 12; i++)
            {
                float angle = Random.Range(-32f, 32f) * Mathf.Deg2Rad;
                Vector2 dir = Rotate2D(new Vector2(backSign, -0.15f).normalized, angle);
                float speed = Random.Range(2.2f, 4.8f);

                var ep = new ParticleSystem.EmitParams
                {
                    position = center + new Vector3(backSign * 0.1f, Random.Range(-0.1f, 0.1f), 0f),
                    velocity = new Vector3(dir.x * speed, dir.y * speed, 0f),
                    startSize = Random.Range(0.16f, 0.27f),
                    startLifetime = Random.Range(0.2f, 0.34f),
                    rotation = Random.Range(0f, 360f),
                    startColor = i % 2 == 0
                        ? new Color(0.38f, 0.94f, 1f, 1f)
                        : new Color(1f, 0.9f, 0.45f, 1f)
                };
                _sparkSystem.Emit(ep, 1);
            }
        }
    }

    private void HandleHardImpact(Vector3 contactPoint, Vector3 contactNormal, float impactSpeed)
    {
        if (_sparkSystem == null || _puffSystem == null)
            return;

        Vector3 spawnPos = new Vector3(contactPoint.x, contactPoint.y, _ragdoll.Pelvis.position.z - 0.18f);
        Vector2 n2 = new Vector2(contactNormal.x, contactNormal.y);
        if (n2.sqrMagnitude < 0.01f)
            n2 = Vector2.up;
        else
            n2.Normalize();

        float intensity = Mathf.Clamp01((impactSpeed - 5f) / 7f);
        int sparkCount = Mathf.RoundToInt(Mathf.Lerp(5f, 9f, intensity));

        for (int i = 0; i < sparkCount; i++)
        {
            float fanAngle = Mathf.Lerp(-68f, 68f, sparkCount > 1 ? i / (float)(sparkCount - 1) : 0.5f) * Mathf.Deg2Rad;
            Vector2 dir = Rotate2D(n2, fanAngle);
            float speed = Random.Range(1.8f, 3.8f) * Mathf.Lerp(0.85f, 1.25f, intensity);

            var ep = new ParticleSystem.EmitParams
            {
                position = spawnPos + new Vector3(n2.x * 0.05f, n2.y * 0.05f, 0f),
                velocity = new Vector3(dir.x * speed, dir.y * speed, 0f),
                startSize = Random.Range(0.14f, 0.24f),
                startLifetime = Random.Range(0.16f, 0.26f),
                rotation = Random.Range(0f, 360f),
                startColor = Color.white
            };
            _sparkSystem.Emit(ep, 1);
        }

        for (int i = 0; i < 5; i++)
        {
            Vector2 tangent = new Vector2(-n2.y, n2.x) * Random.Range(-1.8f, 1.8f) + n2 * Random.Range(0.4f, 1.3f);
            var ep = new ParticleSystem.EmitParams
            {
                position = spawnPos,
                velocity = new Vector3(tangent.x, tangent.y, 0f),
                startSize = Random.Range(0.16f, 0.28f),
                startLifetime = Random.Range(0.22f, 0.35f),
                startColor = new Color(1f, 1f, 1f, 0.72f)
            };
            _puffSystem.Emit(ep, 1);
        }
    }

    private void EmitDragSparkle(Vector3 worldPos, Vector3 tangent)
    {
        if (_sparkSystem == null)
            return;

        Vector3 perp = new Vector3(-tangent.y, tangent.x, 0f) * Random.Range(-0.9f, 0.9f);
        var ep = new ParticleSystem.EmitParams
        {
            position = worldPos + perp * 0.08f,
            velocity = perp + Vector3.up * Random.Range(0.3f, 0.9f),
            startSize = Random.Range(0.11f, 0.2f),
            startLifetime = Random.Range(0.22f, 0.36f),
            rotation = Random.Range(0f, 360f),
            startColor = Random.value > 0.35f
                ? new Color(1f, 0.93f, 0.55f, 0.95f)
                : new Color(1f, 1f, 1f, 0.95f)
        };
        _sparkSystem.Emit(ep, 1);
    }

    private void EmitStarburst(Vector3 worldPos, int count, float speedScale, Color tint)
    {
        if (_sparkSystem == null)
            return;

        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
            float speed = Random.Range(1.1f, 2.2f) * speedScale;
            var ep = new ParticleSystem.EmitParams
            {
                position = worldPos,
                velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed, 0f),
                startSize = Random.Range(0.14f, 0.24f),
                startLifetime = Random.Range(0.2f, 0.32f),
                rotation = Random.Range(0f, 360f),
                startColor = tint
            };
            _sparkSystem.Emit(ep, 1);
        }
    }

    private Vector3 ScreenToSwipeWorld(Vector2 screenPos)
    {
        if (_camera == null)
            _camera = Camera.main;
        if (_camera == null)
            return new Vector3(0f, 0f, _swipePlaneZ);

        float depth = Mathf.Abs(_swipePlaneZ - _camera.transform.position.z);
        Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));
        world.z = _swipePlaneZ;
        return world;
    }

    private void BuildRuntimeMaterials()
    {
        _discTexture = CreateSoftDiscTexture(64);
        _sparkTexture = CreateStarSparkTexture(64);

        Shader fallbackShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                             ?? Shader.Find("Sprites/Default");

        _discMaterial = _particleMaterial != null
            ? new Material(_particleMaterial)
            : new Material(fallbackShader);
        ApplyParticleTexture(_discMaterial, _discTexture);

        _sparkMaterial = _particleMaterial != null
            ? new Material(_particleMaterial)
            : new Material(fallbackShader);
        ApplyParticleTexture(_sparkMaterial, _sparkTexture);
    }

    private static void ApplyParticleTexture(Material mat, Texture2D tex)
    {
        if (mat == null || tex == null)
            return;

        if (mat.HasProperty(BaseMapId))
            mat.SetTexture(BaseMapId, tex);
        if (mat.HasProperty(MainTexId))
            mat.SetTexture(MainTexId, tex);
    }

    private void BuildFingerSwipeTrail()
    {
        var go = new GameObject("VFX_FingerSwipeTrail");
        _fingerTrailTransform = go.transform;
        _fingerTrail = ConfigureTrail(
            go,
            _discMaterial,
            _swipeTrailWidth,
            _swipeTrailDuration,
            new Color(1f, 1f, 1f, 0.92f),
            new Color(1f, 0.88f, 0.45f, 0f),
            30);
    }

    private void BuildCatFlightTrail()
    {
        if (_ragdoll == null || _ragdoll.Pelvis == null)
            return;

        var go = new GameObject("VFX_CatFlightRibbon");
        go.transform.SetParent(_ragdoll.Pelvis.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, -0.12f);

        _flightTrail = ConfigureTrail(
            go,
            _discMaterial,
            _flightTrailWidth,
            _flightTrailDuration,
            new Color(1f, 1f, 1f, 0.55f),
            new Color(0.85f, 0.95f, 1f, 0f),
            10);
    }

    private static TrailRenderer ConfigureTrail(
        GameObject host,
        Material material,
        float startWidth,
        float duration,
        Color headColor,
        Color tailColor,
        int sortingOrder)
    {
        var trail = host.AddComponent<TrailRenderer>();
        trail.sharedMaterial = material;
        trail.time = duration;
        trail.minVertexDistance = 0.04f;
        trail.numCapVertices = 6;
        trail.numCornerVertices = 4;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.sortingOrder = sortingOrder;
        trail.emitting = false;

        var widthCurve = new AnimationCurve(
            new Keyframe(0f, startWidth),
            new Keyframe(0.55f, startWidth * 0.55f),
            new Keyframe(1f, 0f));
        trail.widthCurve = widthCurve;

        var grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(headColor.r, headColor.g, headColor.b), 0f),
                new GradientColorKey(new Color(tailColor.r, tailColor.g, tailColor.b), 1f)
            },
            new[]
            {
                new GradientAlphaKey(headColor.a, 0f),
                new GradientAlphaKey(headColor.a * 0.45f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            });
        trail.colorGradient = grad;
        return trail;
    }

    private static ParticleSystem CreateParticlePool(
        string objectName,
        Material material,
        int maxParticles,
        int sortingOrder)
    {
        var go = new GameObject(objectName);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maxParticles;
        main.gravityModifier = 0.08f;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = false;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.85f, 0.35f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = grad;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        var sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.55f),
            new Keyframe(0.22f, 1.05f),
            new Keyframe(1f, 0f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortingOrder = sortingOrder;

        return ps;
    }

    private static Texture2D CreateSoftDiscTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "SwipeSoftDisc",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        var pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        float invRadius = 1f / center;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - center) * invRadius;
                float dy = (y - center) * invRadius;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.18f, 0.98f, dist));
                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D CreateStarSparkTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "SwipeStarSpark",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        var pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        float invRadius = 1f / center;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float ax = Mathf.Abs(x - center) * invRadius;
                float ay = Mathf.Abs(y - center) * invRadius;
                float rad = Mathf.Sqrt(ax * ax + ay * ay);

                // 4-point concave star diamond + bright circular core.
                float star = Mathf.Clamp01(1f - (Mathf.Pow(ax, 0.6f) + Mathf.Pow(ay, 0.6f)) * 0.95f);
                float core = Mathf.Clamp01(1f - rad * 2.2f);
                float alpha = Mathf.Clamp01(Mathf.Max(star * star * 1.35f, core)) * Mathf.Clamp01((1f - rad) * 3f);
                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Vector2 Rotate2D(Vector2 v, float radians)
    {
        float c = Mathf.Cos(radians);
        float s = Mathf.Sin(radians);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }
}
