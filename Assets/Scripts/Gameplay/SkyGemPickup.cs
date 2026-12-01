using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Collectible sky gem that spins, bobs, and increments the run's gem progress on trigger.
    /// </summary>
    public class SkyGemPickup : MonoBehaviour
    {
        [SerializeField] private float spinSpeed = 95f;
        [SerializeField] private float bobAmplitude = 0.16f;
        [SerializeField] private float bobSpeed = 2.4f;

        private Vector3 _basePos;
        private bool _collected;

        private void Awake()
        {
            _basePos = transform.position;
        }

        private void Update()
        {
            if (_collected)
            {
                return;
            }

            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            Vector3 pos = _basePos;
            pos.y += Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.position = pos;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected)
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

            _collected = true;
            Vector3 hitPos = transform.position;
            gameObject.SetActive(false);
            loop.AddGem(hitPos);
        }
    }
}
