using UnityEngine;
using UnityEngine.UI;
using static PawPathUIFactory;

internal sealed class ModalManager
{
    private readonly MonoBehaviour _host;
    private readonly RectTransform _canvas;
    private readonly CanvasGroup _screenInput;
    private RectTransform _modal;

    public bool IsOpen => _modal != null;

    public ModalManager(MonoBehaviour host, RectTransform canvas, CanvasGroup screenInput)
    {
        _host = host;
        _canvas = canvas;
        _screenInput = screenInput;
    }

    public RectTransform Overlay(string title, float opacity, bool keepHud = false)
    {
        CloseModal();
        _screenInput.blocksRaycasts = false;
        _screenInput.alpha = keepHud ? 1 : 0;
        _modal = Stretch(title + " Overlay", _canvas);
        var modalCanvas = _modal.gameObject.AddComponent<Canvas>();
        modalCanvas.overrideSorting = true;
        modalCanvas.sortingOrder = 10;
        _modal.gameObject.AddComponent<GraphicRaycaster>();
        Picture(Stretch("Dimmer", _modal), null, PawArt.ColorOf(0x190D46, opacity)).raycastTarget = true;
        return SafeArea(_modal);
    }

    public RectTransform Modal(string title, float height)
    {
        var card = Box(title, Overlay(title, .67f), Center, 0, -10, 892, height);
        Banner(card, title.ToUpperInvariant(), Top, 0, -26, Mathf.Clamp(title.Length * 58, 445, 758), 114, 4);
        _host.StartCoroutine(Pop(card));
        return card;
    }

    public void CloseModal()
    {
        if (_modal == null) return;
        _modal.gameObject.SetActive(false);
        Object.Destroy(_modal.gameObject);
        _modal = null;
        _screenInput.blocksRaycasts = true;
        _screenInput.alpha = 1;
    }
}
