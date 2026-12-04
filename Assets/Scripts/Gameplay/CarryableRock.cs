using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Liftable boulder that Aero can pick up, carry forward/overhead, and set onto a SecretPressureButton.
    /// </summary>
    public class CarryableRock : MonoBehaviour
    {
        private Collider _rockCollider;
        private ParkourPlayerController _carrier;
        private SecretPressureButton _restingButton;

        public bool IsCarried => _carrier != null;
        public SecretPressureButton RestingButton => _restingButton;

        private void Awake()
        {
            _rockCollider = GetComponent<Collider>();
        }

        private void LateUpdate()
        {
            if (_carrier == null)
            {
                return;
            }

            Vector3 target = _carrier.transform.position + Vector3.up * 1.92f + _carrier.transform.forward * 0.56f;
            transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
        }

        public void PickUp(ParkourPlayerController carrier)
        {
            _carrier = carrier;
            if (_restingButton != null)
            {
                _restingButton.SetRockWeight(false);
                _restingButton = null;
            }
            if (_rockCollider != null)
            {
                _rockCollider.enabled = false;
            }
        }

        public void DropOnButton(SecretPressureButton button)
        {
            _carrier = null;
            _restingButton = button;
            if (button != null)
            {
                transform.position = button.RockSnapPosition;
                button.SetRockWeight(true);
            }
            if (_rockCollider != null)
            {
                _rockCollider.enabled = true;
            }
        }

        public void DropFree(Vector3 worldPos)
        {
            _carrier = null;
            _restingButton = null;

            if (Physics.Raycast(worldPos + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 6f))
            {
                transform.position = hit.point + Vector3.up * 0.36f;
            }
            else
            {
                transform.position = worldPos;
            }

            if (_rockCollider != null)
            {
                _rockCollider.enabled = true;
            }
        }
    }
}
