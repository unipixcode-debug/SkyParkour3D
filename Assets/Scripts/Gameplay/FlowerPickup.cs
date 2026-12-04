using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Glowing collectible rose that Aero brings to the captive girl behind a secret/locked door.
    /// </summary>
    public class FlowerPickup : MonoBehaviour
    {
        [SerializeField] private float rotateSpeed = 72f;
        [SerializeField] private float bobAmp = 0.16f;

        private Vector3 _basePos;
        private bool _collected;

        private void Awake()
        {
            _basePos = transform.position;
            Collider col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void Update()
        {
            if (_collected) return;
            transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);
            transform.position = _basePos + Vector3.up * (Mathf.Sin(Time.time * 2.5f) * bobAmp);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            if (other.GetComponentInParent<ParkourPlayerController>() == null) return;

            var loop = FindAnyObjectByType<GameLoop>();
            if (loop == null || loop.State != RunState.Running) return;

            _collected = true;
            loop.CollectFlower(transform.position);
            gameObject.SetActive(false);
        }
    }
}
