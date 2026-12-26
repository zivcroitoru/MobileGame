using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// One set of palette materials per scene, shared by all instances of each model.
public sealed class StageArt : MonoBehaviour
{
    private readonly Dictionary<string, PawKit.Piece> _pieces = new();
    private readonly Dictionary<(Texture2D, Color), Material> _materials = new();
    private Shader _lit;
    private Sprite _panorama;
    private Transform _horizon;
    private Camera _camera;
    private float _startY;
    private readonly Dictionary<int, Material> _paint = new();
    private readonly List<Mesh> _merged = new();
    public PawKit Kit { get; private set; }

    public void Setup(Camera camera, int sky)
    {
        Kit = Resources.Load<PawKit>("PawKit");
        _camera = camera;
        _lit = Kit.Cat.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial.shader;
        foreach (var piece in Kit.Pieces) _pieces.Add(piece.Model.name, piece);

        var sun = FindAnyObjectByType<Light>();
        sun.transform.rotation = Quaternion.Euler(42, -38, 0);
        sun.color = PawArt.ColorOf(0xFFF3DC);
        sun.intensity = 1.14f;
        sun.shadowStrength = .42f;
        sun.shadowNormalBias = .14f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = PawArt.ColorOf(0xDEDFFF);
        RenderSettings.ambientEquatorColor = PawArt.ColorOf(sky < 2 ? 0xA6ACCF : 0x9896CF);
        RenderSettings.ambientGroundColor = PawArt.ColorOf(0xA28199);

        // The covered levels have their own recessed walls.
        if (sky < 0)
        {
            sun.intensity = 1.28f;
            sun.color = PawArt.ColorOf(0xFFF5EB);
            RenderSettings.ambientGroundColor = PawArt.ColorOf(0x886782);
            return;
        }
        // Frame part of Kenney's equirectangular sky behind the orthographic camera.
        var texture = Kit.Skies[sky];
        var rect = new Rect(texture.width * .11f, 0, texture.width * .32f, texture.height);
        _panorama = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
        var background = new GameObject("Sky", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        background.sprite = _panorama;
        background.transform.SetParent(camera.transform, false);
        background.transform.localPosition = new Vector3(0, -1.3f, 42);
        background.transform.localScale = new Vector3(12 / _panorama.bounds.size.x, 20 / _panorama.bounds.size.y, 1);
        background.sortingOrder = -50;
        // A thin layer of haze separates the playable track from the distant models.
        var haze = new GameObject("Haze", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        haze.sprite = PawArt.Pill;
        haze.color = sky switch
        {
            0 => PawArt.ColorOf(0xFFE7C9, .55f),
            1 => PawArt.ColorOf(0xA1DAFF, .38f),
            2 => PawArt.ColorOf(0x371674, .62f),
            _ => PawArt.ColorOf(0x181947, .33f)
        };
        haze.transform.SetParent(camera.transform, false);
        haze.transform.localPosition = Vector3.forward * 14.8f;
        haze.transform.localScale = new Vector3(38, 38, 1);
        haze.sortingOrder = -45;
        _horizon = new GameObject("Distant scenery").transform;
        _horizon.SetParent(camera.transform, false);
        _horizon.localRotation = Quaternion.Inverse(camera.transform.rotation);
    }

    public static Transform SoftSpot(Transform parent, Vector3 at, float width, float height,
        Color color, bool ground = false)
    {
        var spot = new GameObject(ground ? "Contact shadow" : "Glow", typeof(SpriteRenderer))
            .GetComponent<SpriteRenderer>();
        spot.sprite = PawArt.Disc;
        spot.color = color;
        spot.transform.SetParent(parent, false);
        spot.transform.localPosition = at;
        spot.transform.localScale = new Vector3(width, height, 1);
        if (ground) spot.transform.localRotation = Quaternion.Euler(90, 0, 0);
        return spot.transform;
    }

    // Position refers to the center of the model, independent of its FBX pivot.
    // A zero width or depth preserves that dimension's aspect ratio.
    public Transform Model(string key, Transform parent, Vector3 pos, Vector3 size,
        float yaw = 0, float pitch = 0, float roll = 0, Color? tint = null)
    {
        var piece = _pieces[key];
        var instance = Instantiate(piece.Model);
        instance.transform.position = Vector3.zero;
        var renderers = instance.GetComponentsInChildren<MeshRenderer>();
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Color color = piece.Palette ? Color.white : materials[i].color.linear;
                materials[i] = Surface(piece.Palette, color * (tint ?? Color.white));
            }
            renderer.sharedMaterials = materials;
        }
        var pivot = new GameObject(key).transform;
        instance.transform.SetParent(pivot, false);
        instance.transform.localPosition = -bounds.center;
        pivot.SetParent(parent, false);
        pivot.localPosition = pos;
        pivot.localRotation = Quaternion.Euler(pitch, yaw, roll);
        var b = bounds.size;
        float scale = size.y / b.y;
        pivot.localScale = new Vector3(size.x > 0 ? size.x / b.x : scale, scale,
            size.z > 0 ? size.z / b.z : scale);
        return pivot;
    }

    // Decorative parts share the course's materials and never participate in physics.
    internal Transform Part(Transform parent, PrimitiveType shape, Vector3 position, Vector3 size, int rgb)
    {
        var part = GameObject.CreatePrimitive(shape);
        var collider = part.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        if (shape == PrimitiveType.Cylinder) size.y *= .5f;
        part.transform.localScale = size;
        part.GetComponent<MeshRenderer>().sharedMaterial = Surface(null, PawArt.ColorOf(rgb));
        return part.transform;
    }

    internal void Tint(Transform part, Color color) =>
        part.GetComponent<MeshRenderer>().sharedMaterial = Surface(null, color);

    private Mesh _coil;
    internal Transform Coil(Transform parent)
    {
        // A thick, short helix stays legible at phone scale.
        if (!_coil)
        {
            const int steps = 60, sides = 8;
            var vertices = new Vector3[(steps + 1) * sides];
            var triangles = new int[steps * sides * 6];
            int index = 0;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float angle = t * Mathf.PI * 5;
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                for (int j = 0; j < sides; j++)
                {
                    float a = j * Mathf.PI * 2 / sides;
                    int v = i * sides + j;
                    vertices[v] = radial * (.34f + .043f * Mathf.Cos(a)) +
                        Vector3.up * (t + .105f * Mathf.Sin(a));
                    if (i == steps) continue;
                    int next = i * sides + (j + 1) % sides;
                    triangles[index++] = v;
                    triangles[index++] = next;
                    triangles[index++] = v + sides;
                    triangles[index++] = next;
                    triangles[index++] = next + sides;
                    triangles[index++] = v + sides;
                }
            }
            _coil = new Mesh { name = "Spring wire", vertices = vertices, triangles = triangles };
            _coil.RecalculateNormals();
            _merged.Add(_coil);
        }
        var wire = Group("Coil", Vector2.zero, parent);
        wire.gameObject.AddComponent<MeshFilter>().sharedMesh = _coil;
        wire.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Surface(null, PawArt.ColorOf(0xFFF2B0));
        return wire;
    }

    private Material Surface(Texture2D texture, Color color)
    {
        var key = (texture, color);
        if (_materials.TryGetValue(key, out var material)) return material;
        material = new Material(_lit) { name = "Toy finish", enableInstancing = true };
        material.SetColor("_BaseColor", color);
        if (texture) material.SetTexture("_BaseMap", texture);
        material.SetFloat("_Smoothness", .26f);
        _materials.Add(key, material);
        return material;
    }

    public void Finish(Transform model, int style)
    {
        if (!_paint.TryGetValue(style, out var material))
        {
            var room = CourseBook.Current;
            material = new Material(Resources.Load<Shader>("RoomSurface"));
            if (style == 0)
            {
                int number = ScreenFlow.CurrentLevel switch { 1 => 75, 2 => 62, 3 => 73, 4 => 34, _ => 70 };
                material.SetTexture("_Paper", Resources.Load<Texture2D>("PawPathUI/Wallpaper" + number));
            }
            material.SetColor("_Shell", room.Wall);
            material.SetColor("_Trim", room.Trim);
            material.SetColor("_Back", room.Interior);
            material.SetFloat("_Style", style);
            material.SetFloat("_Middle", CourseBook.Middle);
            _paint.Add(style, material);
        }
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
        {
            var materials = r.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            r.sharedMaterials = materials;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    // Reuse the original albedo textures, with separate lighting for fur and scenery.
    private readonly Dictionary<(Material, bool), Material> _depthMaterials = new();

    public void LightModel(Transform model, bool cat = false)
    {
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            if (cat ? renderer is not SkinnedMeshRenderer : renderer is not MeshRenderer) continue;
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                var source = slots[i];
                if (!_depthMaterials.TryGetValue((source, cat), out var material))
                {
                    material = new Material(Resources.Load<Shader>("RoomSurface"));
                    material.SetFloat("_Style", cat ? 10 : 9);
                    material.SetColor("_Back", CourseBook.Current.Interior);
                    material.SetColor("_Tint", source.GetColor("_BaseColor"));
                    var map = source.GetTexture("_BaseMap");
                    if (map) material.SetTexture("_MainTex", map);
                    _depthMaterials.Add((source, cat), material);
                }
                slots[i] = material;
            }
            renderer.sharedMaterials = slots;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    // Cull each storey separately. Combine the static furniture by material so repeated
    // chair legs, cabinet handles, etc. do not each cost a draw every frame.
    public void BatchRoom(Transform room)
    {
        var batches = new Dictionary<Material, List<CombineInstance>>();
        var sources = room.GetComponentsInChildren<MeshRenderer>();
        foreach (var renderer in sources)
        {
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            if (!mesh.isReadable) continue;
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                Material mat = materials[Mathf.Min(i, materials.Length - 1)];
                if (!batches.TryGetValue(mat, out var list)) batches.Add(mat, list = new());
                list.Add(new CombineInstance { mesh = mesh, subMeshIndex = i,
                    transform = room.worldToLocalMatrix * renderer.localToWorldMatrix });
            }
            renderer.enabled = false;
        }
        foreach (var batch in batches)
        {
            var obj = new GameObject("Furnishings", typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(room, false);
            var mesh = new Mesh { name = "Room details" };
            mesh.CombineMeshes(batch.Value.ToArray(), true, true);
            mesh.UploadMeshData(true);
            _merged.Add(mesh);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = obj.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.sharedMaterial = batch.Key;
        }
    }

    public void Scenic(string model, float x, float y, float z, float height, float yaw = 0,
        float width = 0, Color? tint = null, float depth = 0)
    {
        var prop = Model(model, _horizon, new Vector3(x, y + height / 2, z),
            new Vector3(width, height, depth), yaw, tint: tint);
        foreach (var r in prop.GetComponentsInChildren<MeshRenderer>())
            r.shadowCastingMode = ShadowCastingMode.Off;
    }

    private void Start() => _startY = _camera.transform.position.y;

    private void LateUpdate()
    {
        if (!_horizon) return;
        float parallax = Mathf.Clamp((_camera.transform.position.y - _startY) * .10f, -1.3f, .9f);
        _horizon.localPosition = new Vector3(0, -parallax, 18);
    }

    private void OnDestroy()
    {
        foreach (var material in _materials.Values) Destroy(material);
        foreach (var material in _depthMaterials.Values) Destroy(material);
        foreach (var material in _paint.Values) Destroy(material);
        foreach (var mesh in _merged) Destroy(mesh);
        if (_panorama) Destroy(_panorama);
    }

    internal Transform Group(string label, Vector2 pos, Transform parent = null)
    {
        var root = new GameObject(label).transform;
        root.SetParent(parent ? parent : transform, false);
        root.localPosition = pos;
        return root;
    }
}
