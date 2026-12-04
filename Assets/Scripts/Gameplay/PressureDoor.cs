using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Heavy door driven by a SecretPressureButton; automatically slides closed when the button loses weight.
    /// </summary>
    public class PressureDoor : MonoBehaviour
    {
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 4.6f, 0f);
        [SerializeField] private float slideSpeed = 5.5f;

        private Vector3 _closedPos;
        private Collider _doorCollider;
        private float _openProgress;

        public bool TargetOpen { get; private set; }
        public float OpenProgress => _openProgress;
        public bool IsOpen => _openProgress >= 0.72f;

        private void Awake()
        {
            _closedPos = transform.position;
            _doorCollider = GetComponent<Collider>();
        }

        public void SetOpen(bool open)
        {
            TargetOpen = open;
        }

        private void Update()
        {
            float target = TargetOpen ? 1f : 0f;
            _openProgress = Mathf.MoveTowards(_openProgress, target, (slideSpeed / Mathf.Max(0.5f, openOffset.magnitude)) * Time.deltaTime);
            transform.position = Vector3.Lerp(_closedPos, _closedPos + openOffset, _openProgress);

            if (_doorCollider != null)
            {
                _doorCollider.enabled = _openProgress < 0.72f;
            }
        }
    }
}
