using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Long wooden slide trigger zone that glides and steers the player downhill.
    /// </summary>
    public class WoodenSlide : MonoBehaviour
    {
        [SerializeField] private float slideSpeed = 12.5f;
        [SerializeField] private float steerSpeed = 3.5f;
        [SerializeField] private Transform slideDirectionTransform;

        public float SlideSpeed => slideSpeed;
        public float SteerSpeed => steerSpeed;

        public Vector3 SlideDirection
        {
            get
            {
                Vector3 fwd = slideDirectionTransform != null ? slideDirectionTransform.forward : transform.forward;
                return fwd.sqrMagnitude > 0.0001f ? fwd.normalized : Vector3.forward;
            }
        }

        public Vector3 SlideFlatForward
        {
            get
            {
                Vector3 fwd = SlideDirection;
                fwd.y = 0f;
                return fwd.sqrMagnitude > 0.0001f ? fwd.normalized : Vector3.forward;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            other.GetComponentInParent<ParkourPlayerController>()?.SetActiveSlide(this);
        }

        private void OnTriggerStay(Collider other)
        {
            other.GetComponentInParent<ParkourPlayerController>()?.SetActiveSlide(this);
        }

        private void OnTriggerExit(Collider other)
        {
            other.GetComponentInParent<ParkourPlayerController>()?.ClearActiveSlide(this);
        }
    }
}
