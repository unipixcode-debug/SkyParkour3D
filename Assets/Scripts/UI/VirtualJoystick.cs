using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SkyParkour
{
    /// <summary>
    /// Floating 360-degree stepped virtual joystick (%30, %50, %75, %90 speed tiers across a wide drag throw).
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("References")]
        [SerializeField] private RectTransform touchZone;
        [SerializeField] private RectTransform joystickBase;
        [SerializeField] private RectTransform joystickKnob;
        [SerializeField] private Image knobGraphic;
        [SerializeField] private TextMeshProUGUI speedLabel;

        [Header("Stepped Speed Throw")]
        [SerializeField] private float visualRadius = 115f;
        [SerializeField] private float fullSpeedRadius = 260f;
        [SerializeField] private float deadZone = 0.10f;
        [SerializeField] private bool floatingOrigin = true;

        [Header("Tier Colors")]
        [SerializeField] private Color idleKnobColor;
        [SerializeField] private Color tier1Color;
        [SerializeField] private Color tier2Color;
        [SerializeField] private Color tier3Color;
        [SerializeField] private Color tier4Color;

        private int _activePointerId = -999;
        private Vector2 _restBaseAnchoredPos;
        private bool _hasRestPos;

        public Vector2 Value { get; private set; }
        public int CurrentSpeedPercent => Mathf.RoundToInt(Value.magnitude * 100f);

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
            EnsureDefaultColors();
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
                    Rect r = touchZone.rect;
                    float pad = visualRadius * 0.6f;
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

            float vRadius = Mathf.Max(20f, visualRadius);
            joystickKnob.anchoredPosition = Vector2.ClampMagnitude(offset, vRadius);

            float fRadius = Mathf.Max(40f, fullSpeedRadius);
            float normDist = offset.magnitude / fRadius;

            float gear;
            string tierText;
            Color tierColor;

            if (normDist < deadZone)
            {
                gear = 0f;
                tierText = string.Empty;
                tierColor = idleKnobColor;
            }
            else if (normDist < 0.35f)
            {
                gear = 0.30f;
                tierText = "%30";
                tierColor = tier1Color;
            }
            else if (normDist < 0.62f)
            {
                gear = 0.50f;
                tierText = "%50";
                tierColor = tier2Color;
            }
            else if (normDist < 0.88f)
            {
                gear = 0.75f;
                tierText = "%75";
                tierColor = tier3Color;
            }
            else
            {
                gear = 0.90f;
                tierText = "%90";
                tierColor = tier4Color;
            }

            Value = gear > 0f && offset.sqrMagnitude > 0.0001f ? offset.normalized * gear : Vector2.zero;
            if (knobGraphic != null)
            {
                knobGraphic.color = tierColor;
            }
            if (speedLabel != null)
            {
                speedLabel.text = tierText;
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
            if (speedLabel != null)
            {
                speedLabel.text = string.Empty;
            }
        }

        private void EnsureDefaultColors()
        {
            if (idleKnobColor.a < 0.01f)
            {
                idleKnobColor = Palette.SpaceNebulaCyan;
                idleKnobColor.a = 0.80f;
            }
            if (tier1Color.a < 0.01f) tier1Color = Palette.SpaceNebulaCyan;
            if (tier2Color.a < 0.01f) tier2Color = Palette.MovingPlatform;
            if (tier3Color.a < 0.01f) tier3Color = Palette.Accent;
            if (tier4Color.a < 0.01f) tier4Color = Palette.PlayerPrimary;
        }
    }
}
