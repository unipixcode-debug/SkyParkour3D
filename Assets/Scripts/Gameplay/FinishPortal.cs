using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Final sky shrine portal that rotates and completes the run when reached.
    /// </summary>
    public class FinishPortal : MonoBehaviour
    {
        [SerializeField] private Transform portalRing;
        [SerializeField] private float ringSpinSpeed = 55f;

        private void Update()
        {
            if (portalRing != null)
            {
                portalRing.Rotate(Vector3.forward, ringSpinSpeed * Time.deltaTime, Space.Self);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<ParkourPlayerController>();
            if (player == null)
            {
                return;
            }

            var loop = FindAnyObjectByType<GameLoop>();
            if (loop != null && loop.State == RunState.Running)
            {
                loop.Win();
            }
        }
    }
}
