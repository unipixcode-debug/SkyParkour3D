using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Collectible spinning silver coin that increments the player's silver coin count on trigger.
    /// </summary>
    public class SilverCoinPickup : MonoBehaviour
    {
        [SerializeField] private float spinSpeed = 155f;
        [SerializeField] private float bobAmp = 0.10f;

        private Vector3 _basePos;
        private bool _collected;

        private void Awake()
        {
            _basePos = transform.position;
        }

        private void Update()
        {
            if (_collected) return;
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            Vector3 p = _basePos;
            p.y += Mathf.Sin(Time.time * 3.2f + _basePos.z) * bobAmp;
            transform.position = p;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            if (other.GetComponentInParent<ParkourPlayerController>() == null) return;

            var loop = FindAnyObjectByType<GameLoop>();
            if (loop == null || loop.State != RunState.Running) return;

            _collected = true;
            Vector3 hitPos = transform.position;
            gameObject.SetActive(false);
            loop.AddSilver(hitPos);
        }
    }
}
