using UnityEngine;

// A dive smashes a floor panel and a dash smashes a wall. Ordinary hard
// landings only crack it, so a missed cue never leaves the cat stuck.
public sealed class BrickPanel : MonoBehaviour
{
    private const int Strength = 3;
    private const float CrackSpeed = 4.5f, DebrisLife = .8f;
    private CatRagdoll _cat;
    private SwipeLaunchVfx _fx;
    private BoxCollider _box;
    private Transform[] _bricks;
    private Vector3[] _velocities;
    private bool _floor;
    private int _cracks;
    private float _nextHit, _brokenAt;
    private Vector2 _follow;
    private bool _pushThrough;

    public bool Broken { get; private set; }

    public void Bind(CatRagdoll cat, SwipeLaunchVfx fx, BoxCollider box, Transform[] bricks, bool floor)
    {
        _cat = cat;
        _fx = fx;
        _box = box;
        _bricks = bricks;
        _floor = floor;
    }

    private void OnCollisionEnter(Collision hit)
    {
        if (Broken || !_cat || !_cat.OwnsRigidbody(hit.rigidbody)) return;
        Vector2 into = _floor ? Vector2.down
            : Vector2.right * Mathf.Sign(transform.position.x - _cat.Pelvis.position.x);
        // Hitting a floor panel from below or a wall on its end does no damage.
        if (_floor && _cat.Pelvis.position.y < transform.position.y) return;
        if (Vector2.Dot(_cat.Pounce, into) > .5f)
        {
            Break(into);
            return;
        }
        float speed = Mathf.Abs(Vector2.Dot(hit.relativeVelocity, into));
        if (speed < CrackSpeed || Time.time < _nextHit) return;
        _nextHit = Time.time + .5f;
        if (++_cracks >= Strength) Break(into);
        else Crack();
    }

    private void Crack()
    {
        foreach (var brick in _bricks)
        {
            brick.localRotation = Quaternion.Euler(0, 0, Random.Range(-5f, 5f) * _cracks);
            brick.localScale *= .95f;
        }
        _fx.Burst(_cat.Pelvis.position, PawArt.ColorOf(0xFFC58A));
        PawSound.Play(PawSound.Cue.Gate, 1.25f);
    }

    private void Break(Vector2 into)
    {
        Broken = true;
        _brokenAt = Time.time;
        _box.enabled = false;
        // The contact has already stopped the cat. Carry it on through the gap.
        _follow = _floor ? new Vector2(_cat.GetAverageVelocity().x * .3f, -7) : new Vector2(into.x * 5.4f, 2.4f);
        _pushThrough = true;
        _velocities = new Vector3[_bricks.Length];
        for (int i = 0; i < _bricks.Length; i++)
            _velocities[i] = (Vector3)into * Random.Range(1f, 5f) +
                new Vector3(Random.Range(-2.6f, 2.6f), Random.Range(1f, 5f), Random.Range(-3f, -.5f));
        _fx.Burst(_cat.Pelvis.position, PawArt.ColorOf(0xFFC58A));
        PawSound.Play(PawSound.Cue.Gate, .8f);
    }

    private void FixedUpdate()
    {
        if (!_pushThrough) return;
        _pushThrough = false;
        _cat.Boost(_follow);
    }

    private void Update()
    {
        if (!Broken) return;
        float age = Time.time - _brokenAt;
        if (age > DebrisLife)
        {
            Destroy(gameObject);
            return;
        }
        for (int i = 0; i < _bricks.Length; i++)
        {
            _velocities[i] += Physics.gravity * Time.deltaTime;
            _bricks[i].position += _velocities[i] * Time.deltaTime;
            _bricks[i].Rotate(0, 0, _velocities[i].x * 150 * Time.deltaTime);
            _bricks[i].localScale *= Mathf.Exp(-2.2f * Time.deltaTime);
        }
    }
}
