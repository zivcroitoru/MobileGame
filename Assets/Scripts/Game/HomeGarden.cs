using UnityEngine;
using static PawArt;

// A live miniature of the garden built with the same cat, props and lights as the course.
public sealed class HomeGarden : MonoBehaviour
{
    private GameObject _cat;
    private AnimationClip _idle;
    private Transform _gold, _pink;
    private float _time;

    public void Build(Camera camera)
    {
        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(5.35f, 2.95f / camera.aspect);
        var look = Quaternion.Euler(10f, 0, 0);
        camera.transform.SetPositionAndRotation(look * Vector3.back * 10, look);
        var art = gameObject.AddComponent<StageArt>();
        art.Setup(camera, 1);
        const float y = -1.05f;
        art.Model("platform_6x2x1_green", transform, new Vector3(0, y - .43f, .5f),
            new Vector3(5.39f, .86f, 3.76f));
        art.Model("cliff_block_rock", transform, new Vector3(0, y - 3.12f, .69f),
            new Vector3(4.63f, 5, 2.58f));
        for (int i = -1; i <= 1; i += 2)
        {
            art.Model("tree_pineRoundC", transform, new Vector3(2.11f * i, y + .97f, 1.81f),
                new Vector3(0, 2.05f, 0), 30 * i);
            art.Model("plant_bushLarge", transform, new Vector3(2.09f * i, y + .33f, .98f),
                new Vector3(0, .72f, 0), 21 * i);
            art.Model(i == 1 ? "flower_redC" : "flower_yellowA", transform,
                new Vector3(2 * i, y + .41f, -.12f), new Vector3(0, .82f, 0), 40 * i);
            art.Model("mushroom_redGroup", transform, new Vector3(1.63f * i, y + .24f, -.61f),
                new Vector3(0, .51f, 0), -12 * i);
            for (int j = 0; j < 3; j++)
                art.Model("hanging_moss", transform, new Vector3(i * (1.61f + .26f * j), y - .66f, -1.43f),
                    new Vector3(.32f, .62f + .22f * (j % 2), .13f), 5);
        }
        for (int i = -4; i <= 4; i++)
            art.Scenic("tree_oak", i * 1.31f, -6, 4, 5.63f + Mathf.Sin(i * 12.9f), i * 52, 2.85f);

        StageArt.SoftSpot(transform, new Vector3(-.16f, y + .018f, .33f), 3.66f, 3.08f, ColorOf(0x170D4C, .69f), true);
        _gold = art.Model("star_yellow", transform, Vector3.zero, new Vector3(0, .78f, 0));
        _pink = art.Model("heart_red", transform, Vector3.zero, new Vector3(0, .65f, 0));
        // The clip keys the prefab root. Keep its presentation transform on a separate pivot.
        var pivot = new GameObject("Cat pedestal").transform;
        pivot.SetParent(transform, false);
        _cat = Instantiate(art.Kit.Cat, pivot);
        var animator = _cat.GetComponent<Animator>();
        animator.enabled = false;
        foreach (var clip in animator.runtimeAnimatorController.animationClips)
            if (clip.name.EndsWith("_Idle")) _idle = clip;
        pivot.localPosition = new Vector3(-.21f, y, .51f);
        pivot.localRotation = Quaternion.Euler(0, 160, 0);
        pivot.localScale = Vector3.one * 3.03f;
    }

    private void Update()
    {
        _time += Time.deltaTime;
        if (_idle) _idle.SampleAnimation(_cat, Mathf.Repeat(_time, _idle.length));
        float t = Mathf.Sin(_time * 2.65f);
        _gold.localPosition = new Vector3(-1.99f, 1.98f + .12f * t, -.35f);
        _pink.localPosition = new Vector3(2.05f, 1.99f - .11f * t, -.35f);
        _gold.localRotation = Quaternion.Euler(-12, t * 28f, 12);
        _pink.localRotation = Quaternion.Euler(-9, -t * 21f, -12);
    }
}
