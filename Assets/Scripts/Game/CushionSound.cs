using UnityEngine;

// A padded kicker only fires on a landing from above. Defer the impulse until
// the contact solver has completed, and apply it once to the entire rig.
public sealed class CushionSound : MonoBehaviour
{
    private CatRagdoll _cat;
    private float _outward, _next, _lift;

    private Transform _cap, _coil;
    private SwipeLaunchVfx _fx;
    private float _rest, _release, _compression;

    public void Bind(CatRagdoll cat, float outward, Transform cap, Transform coil, SwipeLaunchVfx fx)
    {
        _cat = cat;
        _outward = outward;
        _cap = cap;
        _coil = coil;
        _fx = fx;
        _rest = cap.localPosition.y;
        Pose(0);
    }

    private void OnCollisionEnter(Collision hit)
    {
        if (!_cat || !_cat.OwnsRigidbody(hit.rigidbody) || Time.time < _next || hit.contactCount == 0) return;
        if (hit.GetContact(0).normal.y > -.55f) return;
        float speed = Mathf.Abs(hit.relativeVelocity.y);
        if (speed < 1.85f) return;
        _next = Time.time + .56f;
        _compression = Mathf.Lerp(.10f, .18f, Mathf.InverseLerp(2, 13, speed));
        _release = Time.time + .04f;
        Pose(-_compression);
        _lift = Mathf.Clamp(3.7f + speed * .21f, 4.8f, 6.35f);
    }

    private void FixedUpdate()
    {
        if (_lift <= 0 || Time.time < _release) return;
        _cat.Boost(new Vector2(_outward, _lift));
        _lift = 0;
        _release = Time.time;
        _fx.SpringPop(_cap.position + Vector3.back * .72f);
        PawSound.Play(PawSound.Cue.Cushion);
    }

    private void Update()
    {
        if (_compression == 0 || _lift > 0) return;
        float age = Time.time - _release;
        if (age >= .42f) _compression = 0;
        Pose(-_compression * Mathf.Exp(-9 * age) * Mathf.Cos(38 * age));
    }

    private void Pose(float offset)
    {
        _cap.localPosition = Vector3.up * (_rest + offset);
        _cap.localScale = new Vector3(1 - offset * .55f, 1, 1);
        _coil.localScale = new Vector3(1, _rest + offset - _coil.localPosition.y - .04f, 1);
    }
}
