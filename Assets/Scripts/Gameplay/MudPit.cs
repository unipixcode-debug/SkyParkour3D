using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Sticky mud bog trigger that slows the hero until they vault out with a staff strike.
    /// </summary>
    public class MudPit : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            other.GetComponentInParent<ParkourPlayerController>()?.SetActiveMud(this);
        }

        private void OnTriggerStay(Collider other)
        {
            other.GetComponentInParent<ParkourPlayerController>()?.SetActiveMud(this);
        }

        private void OnTriggerExit(Collider other)
        {
            other.GetComponentInParent<ParkourPlayerController>()?.ClearActiveMud(this);
        }
    }
}
