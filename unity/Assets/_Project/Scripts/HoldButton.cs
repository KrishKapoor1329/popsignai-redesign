using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PopSign
{
    /// Calls back while a pointer is held down. Used by the "Before" rotate-arrow buttons.
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action<bool> OnHold;
        public void OnPointerDown(PointerEventData e) => OnHold?.Invoke(true);
        public void OnPointerUp(PointerEventData e) => OnHold?.Invoke(false);
        public void OnPointerExit(PointerEventData e) => OnHold?.Invoke(false);
    }
}
