using UnityEngine;
using static PawArt;

internal sealed class CourseCollectibles
{
    private readonly Transform[] _stars, _fish, _tails;
    private readonly Vector2[] _positions;
    private readonly SwipeLaunchVfx _fx;
    private float _tapTime;

    public int Stars { get; private set; }
    public int BankShots { get; private set; }
    public int Launches { get; private set; }
    public bool MagnetActive { get; set; }

    public CourseCollectibles(Vector2[] positions, StageArt art, Camera camera, SwipeLaunchVfx fx)
    {
        _positions = positions;
        _fx = fx;
        _stars = new Transform[positions.Length];
        _fish = new Transform[positions.Length];
        _tails = new Transform[positions.Length];
        for (int i = 0; i < _stars.Length; i++)
        {
            var star = _stars[i] = art.Group("Fish treat " + (i + 1), positions[i]);
            _fish[i] = art.Group("Goldfish", Vector2.zero, star);
            _tails[i] = BuildGoldfish(art, _fish[i]);
            StageArt.SoftSpot(star, camera.transform.forward * .24f, 1.18f, 1.05f, ColorOf(0xFFDC61, .32f));
        }
    }

    private static Transform BuildGoldfish(StageArt art, Transform fish)
    {
        const int gold = 0xFFAB16, orange = 0xFF641B, cream = 0xFFF3BB;
        void Oval(Transform parent, string name, Vector3 pos, Vector3 size, int color, float roll = 0)
        {
            var part = art.Part(parent, PrimitiveType.Sphere, pos, size, color);
            part.name = name;
            part.localRotation = Quaternion.Euler(0, 0, roll);
        }

        Oval(fish, "Body", new(.07f, 0, 0), new(.53f, .42f, .36f), gold);
        Oval(fish, "Belly", new(.10f, -.088f, 0), new(.43f, .26f, .32f), cream);
        Oval(fish, "Dorsal fin", new(-.015f, .19f, 0), new(.23f, .14f, .085f), orange, -24);
        Oval(fish, "Lip", new(.326f, -.033f, 0), new(.067f, .065f, .095f), 0xFF7759);
        for (int side = -1; side <= 1; side += 2)
        {
            Oval(fish, "Fin", new(-.064f, -.05f, side * .15f), new(.175f, .103f, .068f), orange, 28);
            Oval(fish, "Eye rim", new(.197f, .04f, side * .15f), new(.14f, .156f, .067f), 0xFFFFEF);
            Oval(fish, "Eye", new(.205f, .04f, side * .175f), new(.107f, .125f, .056f), 0x291534);
            Oval(fish, "Catchlight", new(.222f, .065f, side * .2f), Vector3.one * .041f, 0xFFFFFF);
            Oval(fish, "Cheek", new(.136f, -.046f, side * .17f), new(.085f, .044f, .027f), 0xFF7965);
        }

        var tail = art.Group("Tail", Vector2.left * .155f, fish);
        for (int sign = -1; sign <= 1; sign += 2)
            Oval(tail, "Tail fin", new(-.105f, sign * .066f, 0), new(.265f, .135f, .094f), orange, -sign * 35);
        return tail;
    }

    public void RecordLaunch(Vector2 impulse)
    {
        Launches++;
        _tapTime = Time.time;
    }

    public void Collect(Vector2 p, int bounces, bool started)
    {
        float reach = MagnetActive ? 2.5f : .98f;
        for (int i = 0; i < _stars.Length; i++)
        {
            if (!_stars[i] || (p - _positions[i]).sqrMagnitude > reach * reach) continue;
            Object.Destroy(_stars[i].gameObject);
            _stars[i] = null;
            Stars++;
            if (bounces > 0 && Time.time - _tapTime < 1.75f && started) BankShots++;
            _fx.Burst(p, ColorOf(0xFFCF47));
            PawSound.Play(PawSound.Cue.Star, 1 + .12f * Stars);
        }
    }

    public void Animate(float t)
    {
        for (int i = 0; i < _stars.Length; i++)
        {
            if (!_stars[i]) continue;
            _stars[i].position = (Vector3)_positions[i] + Vector3.up * (.065f * Mathf.Sin(t * 3 + i));
            float beat = t * 11 + i * 2;
            _fish[i].localRotation = Quaternion.Euler(0, 7 * Mathf.Sin(beat), 6 * Mathf.Cos(t * 3 + i));
            _tails[i].localRotation = Quaternion.Euler(0, 38 * Mathf.Sin(beat - 1.2f), 14 * Mathf.Cos(beat));
        }
    }
}
