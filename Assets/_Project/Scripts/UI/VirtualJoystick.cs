using MonkeyKing.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MonkeyKing.UI
{
    /// <summary>
    /// Responsive left-thumb virtual joystick for touchscreen landscape movement.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public TouchInputRouter inputRouter;
        public RectTransform background;
        public RectTransform handle;
        public float handleRange = 64f;
        public float deadzone = 0.12f;

        private Vector2 _centerScreen;

        public void OnPointerDown(PointerEventData eventData)
        {
            _centerScreen = background != null
                ? RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, background.position)
                : eventData.position;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            Vector2 delta = eventData.position - _centerScreen;
            Vector2 normalized = Vector2.ClampMagnitude(delta / Mathf.Max(1f, handleRange), 1f);
            if (normalized.magnitude < deadzone) normalized = Vector2.zero;

            if (handle != null)
            {
                handle.anchoredPosition = normalized * handleRange;
            }
            if (inputRouter != null)
            {
                inputRouter.SetTouchMoveAxis(normalized);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            if (inputRouter != null) inputRouter.SetTouchMoveAxis(Vector2.zero);
        }
    }
}
