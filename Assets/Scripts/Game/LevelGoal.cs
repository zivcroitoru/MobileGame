using UnityEngine;

public class LevelGoal : MonoBehaviour
{
    [SerializeField] private Rigidbody _catPelvis;
    [SerializeField] private LevelResultController _result;

    private CatRagdoll _catRagdoll;
    private bool _triggered;

    public Rigidbody CatPelvis => _catPelvis;
    public LevelResultController Result => _result;

    private void Awake()
    {
        if (_catPelvis != null)
            _catRagdoll = _catPelvis.GetComponentInParent<CatRagdoll>();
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
        _result.Win();
    }
}
