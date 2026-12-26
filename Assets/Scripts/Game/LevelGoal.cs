using UnityEngine;

public class LevelGoal : MonoBehaviour
{
    [SerializeField] private Rigidbody _catPelvis;
    [SerializeField] private LevelResultController _result;

    [SerializeField] private GameObject[] _previewObjects;
    public PawCourse Course { get; private set; }

    private CatRagdoll _catRagdoll;
    private bool _triggered;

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
