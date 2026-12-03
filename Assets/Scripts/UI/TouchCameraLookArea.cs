using UnityEngine;
using UnityEngine.EventSystems;

namespace SkyParkour
{
    /// <summary>
    /// Full-screen touch/mouse drag surface behind HUD controls for orbiting the camera 360 degrees around the hero.
    /// </summary>
    public class TouchCameraLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private CameraTargetFollow cameraTargetFollow;

        private int _activePointerId = -999;

        private void Awake()
        {
            if (cameraTargetFollow == null)
            {
                cameraTargetFollow = FindAnyObjectByType<CameraTargetFollow>();
            }
        }

        private void OnDisable()
        {
            _activePointerId = -999;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId == -999)
            {
                _activePointerId = eventData.pointerId;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_activePointerId == -999)
            {
                _activePointerId = eventData.pointerId;
            }

            if (eventData.pointerId == _activePointerId)
            {
                cameraTargetFollow?.AddOrbitDelta(eventData.delta);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId)
            {
                _activePointerId = -999;
            }
        }
    }
}
