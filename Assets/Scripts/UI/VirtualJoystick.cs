using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SkyParkour
{
    /// <summary>
    /// Floating 360-degree analog virtual joystick whose deflection distance smoothly scales movement speed.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform touchZone;
        [SerializeField] private RectTransform joystickBase;
        [SerializeField] private RectTransform joystickKnob;
        [SerializeField] private Image knobGraphic;
        [SerializeField] private float maxRadius = 110f;
        [SerializeField] private float deadZone = 0.08f;
        [SerializeField] private bool floatingOrigin = true;
        [SerializeField] private Color idleKnobColor;
        [SerializeField] private Color activeKnobColor;
        [SerializeField] private Color sprintKnobColor;

        private int _activePointerId = -999;
        private Vector2 _restBaseAnchoredPos;
        private bool _hasRestPos;

        public Vector2 Value { get; private set; }

        public void Configure(
            RectTransform zone,
            RectTransform baseRect,
            RectTransform knobRect,
            Image knobImg,
            Color idleColor,
            Color activeColor,
            Color sprintColor)
        {
            touchZone = zone;
            joystickBase = baseRect;
            joystickKnob = knobRect;
            knobGraphic = knobImg;
            idleKnobColor = idleColor;
            activeKnobColor = activeColor;
            sprintKnobColor = sprintColor;
            if (joystickBase != null)
            {
                _restBaseAnchoredPos = joystickBase.anchoredPosition;
                _hasRestPos = true;
            }
            ResetVisuals();
        }

        private void Awake()
        {
            if (touchZone == null)
            {
                touchZone = GetComponent<RectTransform>();
            }
            if (joystickBase != null && !_hasRestPos)
            {
                _restBaseAnchoredPos = joystickBase.anchoredPosition;
                _hasRestPos = true;
            }
            ResetVisuals();
        }

        private void OnDisable()
        {
            ReleaseStick();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -999)
            {
                return;
            }

            _activePointerId = eventData.pointerId;
            if (floatingOrigin && touchZone != null && joystickBase != null)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(touchZone, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
                {
                    // Convert localPt (relative to touchZone pivot) to anchoredPosition relative to joystickBase anchors (0,0)
                    Rect r = touchZone.rect;
                    float pad = maxRadius * 0.6f;
                    float xFromLeft = Mathf.Clamp(localPt.x - r.xMin, pad, Mathf.Max(pad, r.width - pad));
                    float yFromBot = Mathf.Clamp(localPt.y - r.yMin, pad, Mathf.Max(pad, r.height - pad));
                    joystickBase.anchoredPosition = new Vector2(xFromLeft, yFromBot);
                }
            }

            UpdateStick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            UpdateStick(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId)
            {
                ReleaseStick();
            }
        }

        private void UpdateStick(PointerEventData eventData)
        {
            if (joystickBase == null || joystickKnob == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickBase, eventData.position, eventData.pressEventCamera, out Vector2 offset))
            {
                return;
            }

            float radius = Mathf.Max(10f, maxRadius);
            Vector2 clamped = Vector2.ClampMagnitude(offset, radius);
            joystickKnob.anchoredPosition = clamped;

            float rawMag = clamped.magnitude / radius;
            if (rawMag <= deadZone)
            {
                Value = Vector2.zero;
                if (knobGraphic != null)
                {
                    knobGraphic.color = activeKnobColor;
                }
            }
            else
            {
                float t = Mathf.InverseLerp(deadZone, 1f, rawMag);
                Value = clamped.normalized * t;
                if (knobGraphic != null)
                {
                    knobGraphic.color = Color.Lerp(activeKnobColor, sprintKnobColor, t);
                }
            }
        }

        private void ReleaseStick()
        {
            _activePointerId = -999;
            Value = Vector2.zero;
            ResetVisuals();
        }

        private void ResetVisuals()
        {
            if (joystickBase != null && _hasRestPos)
            {
                joystickBase.anchoredPosition = _restBaseAnchoredPos;
            }
            if (joystickKnob != null)
            {
                joystickKnob.anchoredPosition = Vector2.zero;
            }
            if (knobGraphic != null)
            {
                knobGraphic.color = idleKnobColor;
            }
        }
    }
}
