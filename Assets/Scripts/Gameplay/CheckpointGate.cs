using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Midway parkour checkpoint gate that updates respawn position and lights up on reach.
    /// </summary>
    public class CheckpointGate : MonoBehaviour
    {
        [SerializeField] private Transform respawnPoint;
        [SerializeField] private Renderer beaconRenderer;
        [SerializeField] private Material activatedMaterial;

        private bool _activated;

        private void OnTriggerEnter(Collider other)
        {
            if (_activated)
            {
                return;
            }

            var player = other.GetComponentInParent<ParkourPlayerController>();
            if (player == null)
            {
                return;
            }

            var loop = FindAnyObjectByType<GameLoop>();
            if (loop == null || loop.State != RunState.Running)
            {
                return;
            }

            _activated = true;
            if (beaconRenderer != null && activatedMaterial != null)
            {
                beaconRenderer.sharedMaterial = activatedMaterial;
            }

            Vector3 spawnPos = respawnPoint != null ? respawnPoint.position : transform.position + Vector3.up * 1.2f;
            loop.ReachCheckpoint(spawnPos);
        }
    }
}
