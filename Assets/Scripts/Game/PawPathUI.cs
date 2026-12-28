using UnityEngine;
using UnityEngine.UI;

using static PawPathUIFactory;

[RequireComponent(typeof(ScreenFlow))]
public partial class PawPathUI : MonoBehaviour
{
    [SerializeField] private LevelGoal _goal;

    private ScreenFlow _flow;
    private RectTransform _safeArea;
    private CanvasGroup _screenInput;
    private ModalManager _dialogs;
    private CoinCounter _coins;
    private TapToPush3D _push;
    private Image _progress;
    private RectTransform _track;
    private float _bestProgress;
    private bool _frozen;
    private bool _pushWasEnabled;
    private float _previousTimeScale;

    private void Start()
    {
        if (Services.Save == null || Services.Config == null || Services.Settings == null)
        {
            Debug.LogError("Paw Path UI requires services from the Bootstrap scene.", this);
            return;
        }

        _flow = GetComponent<ScreenFlow>();
        var canvas = new GameObject("Paw Path Canvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<RectTransform>();
        canvas.SetParent(transform, false);
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        _safeArea = SafeArea(canvas);
        _screenInput = _safeArea.gameObject.AddComponent<CanvasGroup>();
        _dialogs = new ModalManager(this, canvas, _screenInput);
        if (_goal == null)
            _coins = HomeScreen.Build(_safeArea, _flow, ShowAudio, ShowGuide, ShowLevels, ShowUpgrades);
        else
            BuildHud();
    }

    private void OnDestroy()
    {
        if (_goal != null && _goal.Result != null) _goal.Result.Finished -= ShowResult;
        if (_push != null) _push.FirstSwipePerformed -= HideTip;
        if (_push != null) _push.MidFlightActionTriggered -= OnAirMove;
        UnfreezeCourse();
        EndAirLesson();
        ClearBooster();
    }
}
