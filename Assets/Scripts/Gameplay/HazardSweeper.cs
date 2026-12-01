using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Rotating hazard sweeper beam that knocks back and damages the player on trigger contact.
    /// </summary>
    public class HazardSweeper : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 110f;

        private void Update()
        {
            transform.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime, Space.Self);
        }

        private void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<ParkourPlayerController>();
            if (player != null)
            {
                player.ApplyHazardKnockback();
            }
        }
    }
}
