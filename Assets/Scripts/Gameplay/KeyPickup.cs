using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Collectible golden key required to open the locked space gate.
    /// </summary>
    public class KeyPickup : MonoBehaviour
    {
        [SerializeField] private float spinSpeed = 95f;
        [SerializeField] private float bobAmp = 0.18f;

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
            p.y += Mathf.Sin(Time.time * 2.6f) * bobAmp;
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
            loop.CollectKey(hitPos);
        }
    }
}
