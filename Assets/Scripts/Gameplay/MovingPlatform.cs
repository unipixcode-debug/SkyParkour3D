using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Smoothly oscillating sky-bridge platform that reports per-frame delta for player carry.
    /// </summary>
    public class MovingPlatform : MonoBehaviour
    {
        [SerializeField] private Vector3 moveOffset = new Vector3(4.5f, 0f, 0f);
        [SerializeField] private float speed = 1.2f;
        [SerializeField] private float phaseOffset;

        private Vector3 _startPos;
        private Vector3 _lastPos;
        private float _elapsed;

        public Vector3 CurrentDelta { get; private set; }

        private void Awake()
        {
            _startPos = transform.position;
            _lastPos = _startPos;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float wave = 0.5f - 0.5f * Mathf.Cos(_elapsed * speed + phaseOffset);
            Vector3 nextPos = _startPos + moveOffset * wave;
            CurrentDelta = nextPos - _lastPos;
            transform.position = nextPos;
            _lastPos = nextPos;
        }
    }
}
