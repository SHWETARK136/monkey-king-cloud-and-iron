using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MonkeyKing.UI
{
    /// <summary>
    /// Forwards press and release events cleanly for touch combat buttons (e.g. Light Hold deflect).
    /// </summary>
    public class HoldConfirmButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Action onDown;
        public Action onUp;

        public void OnPointerDown(PointerEventData eventData) => onDown?.Invoke();
        public void OnPointerUp(PointerEventData eventData) => onUp?.Invoke();
    }
}
