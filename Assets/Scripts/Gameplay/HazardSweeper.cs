using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Rotating solid obstacle bar with a kinematic Rigidbody and OBB sweep check so players cannot pass through.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class HazardSweeper : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 110f;
        [SerializeField] private Transform armTransform;
        [SerializeField] private BoxCollider armCollider;

        private Rigidbody _rb;
        private readonly Collider[] _overlapHits = new Collider[12];

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;

            if (armCollider == null)
            {
                armCollider = GetComponentInChildren<BoxCollider>();
            }
            if (armTransform == null && armCollider != null)
            {
                armTransform = armCollider.transform;
            }
            if (armCollider != null)
            {
                armCollider.isTrigger = false;
            }
        }

        private void FixedUpdate()
        {
            Quaternion deltaRot = Quaternion.Euler(0f, degreesPerSecond * Time.fixedDeltaTime, 0f);
            Quaternion nextRot = _rb.rotation * deltaRot;
            _rb.MoveRotation(nextRot);

            if (armCollider == null || armTransform == null)
            {
                return;
            }

            Vector3 center = armTransform.TransformPoint(armCollider.center);
            Vector3 halfExtents = Vector3.Scale(armCollider.size, armTransform.lossyScale) * 0.5f;
            int hitCount = Physics.OverlapBoxNonAlloc(center, halfExtents, _overlapHits, armTransform.rotation);
            for (int i = 0; i < hitCount; i++)
            {
                var player = _overlapHits[i].GetComponentInParent<ParkourPlayerController>();
                if (player == null)
                {
                    continue;
                }

                Vector3 radial = player.transform.position - transform.position;
                radial.y = 0f;
                Vector3 tangent = Vector3.Cross(Vector3.up, radial).normalized * Mathf.Sign(degreesPerSecond);
                Vector3 pushDir = (tangent * 0.85f + radial.normalized * 0.45f).normalized;
                if (pushDir.sqrMagnitude < 0.001f)
                {
                    pushDir = armTransform.forward;
                }
                player.ApplyHazardKnockback(pushDir);
                break;
            }
        }
    }
}
