using UnityEngine;
using UnityEngine.EventSystems;

public sealed class ButtonMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private float _scale = 1;
    public void OnPointerDown(PointerEventData _) => _scale = .93f;
    public void OnPointerUp(PointerEventData _) => _scale = 1;
    public void OnPointerExit(PointerEventData _) => _scale = 1;

    private void Update()
    {
        if (transform.localScale.x == _scale) return;
        transform.localScale = Vector3.one * Mathf.MoveTowards(transform.localScale.x, _scale, 1.2f * Time.unscaledDeltaTime);
    }
}
