using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SkyParkour
{
    /// <summary>
    /// Multi-touch hold button for mobile on-screen directional and jump controls.
    /// </summary>
    public class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private Image targetGraphic;
        [SerializeField] private Color normalColor;
        [SerializeField] private Color pressedColor;
        [SerializeField] private float pressedScale = 0.90f;

        private int _activePointerId = -999;

        public bool IsPressed { get; private set; }
        public event Action Pressed;

        public void ConfigureVisuals(Image graphic, Color normal, Color pressed)
        {
            targetGraphic = graphic;
            normalColor = normal;
            pressedColor = pressed;
            ApplyVisualState(false);
        }

        private void Awake()
        {
            if (targetGraphic == null)
            {
                targetGraphic = GetComponent<Image>();
            }
            ApplyVisualState(false);
        }

        private void OnDisable()
        {
            ReleasePointer();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _activePointerId = eventData.pointerId;
            IsPressed = true;
            ApplyVisualState(true);
            Pressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId || _activePointerId == -999)
            {
                ReleasePointer();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId)
            {
                ReleasePointer();
            }
        }

        private void ReleasePointer()
        {
            _activePointerId = -999;
            IsPressed = false;
            ApplyVisualState(false);
        }

        private void ApplyVisualState(bool pressed)
        {
            if (targetGraphic != null)
            {
                targetGraphic.color = pressed ? pressedColor : normalColor;
            }
            transform.localScale = pressed ? Vector3.one * pressedScale : Vector3.one;
        }
    }
}
