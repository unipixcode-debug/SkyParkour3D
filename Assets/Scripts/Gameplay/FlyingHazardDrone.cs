using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Flying attacker drone patrolling at head height (~1.45m). Hits standing players,
    /// while crouching or crouch-sliding players pass cleanly underneath!
    /// </summary>
    public class FlyingHazardDrone : MonoBehaviour
    {
        [SerializeField] private Vector3 patrolOffset = new Vector3(0f, 0f, 8.0f);
        [SerializeField] private float patrolSpeed = 5.4f;
        [SerializeField] private float hitRadius = 1.15f;
        [SerializeField] private Transform rotorRing;

        private Vector3 _originPos;
        private ParkourPlayerController _player;
        private float _phase;
        private float _hitCooldown;
        private float _dodgePopupCooldown;

        private void Awake()
        {
            _originPos = transform.position;
        }

        public void Configure(Vector3 offset, float speed, Transform ring = null)
        {
            patrolOffset = offset;
            patrolSpeed = speed;
            rotorRing = ring;
            _originPos = transform.position;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_hitCooldown > 0f) _hitCooldown -= dt;
            if (_dodgePopupCooldown > 0f) _dodgePopupCooldown -= dt;

            float dist = Mathf.Max(0.5f, patrolOffset.magnitude);
            _phase += (patrolSpeed / dist) * dt;
            float ping = Mathf.Sin(_phase);
            float hover = Mathf.Sin(_phase * 2.3f) * 0.08f;
            transform.position = _originPos + patrolOffset * (0.5f * ping) + Vector3.up * hover;

            if (rotorRing != null)
            {
                rotorRing.Rotate(0f, 360f * dt, 0f, Space.Self);
            }

            if (_player == null)
            {
                _player = FindAnyObjectByType<ParkourPlayerController>();
            }
            if (_player == null) return;

            Vector3 pPos = _player.transform.position;
            Vector3 dPos = transform.position;
            float flatDistSq = (pPos.x - dPos.x) * (pPos.x - dPos.x) + (pPos.z - dPos.z) * (pPos.z - dPos.z);
            if (flatDistSq > hitRadius * hitRadius)
            {
                return;
            }

            float playerBottom = pPos.y;
            float playerTop = pPos.y + ((_player.IsCrouching || _player.IsCrouchSliding) ? 0.90f : 1.80f);
            float droneBottom = dPos.y - 0.28f;
            float droneTop = dPos.y + 0.34f;

            // Player overlaps vertically only when NOT low enough below droneBottom
            if (playerTop >= droneBottom && playerBottom <= droneTop)
            {
                if (_hitCooldown <= 0f)
                {
                    _hitCooldown = 0.95f;
                    Vector3 push = new Vector3(pPos.x - dPos.x, 0f, pPos.z - dPos.z);
                    if (push.sqrMagnitude < 0.001f) push = Vector3.back;
                    _player.ApplyHazardKnockback(push.normalized);
                    FloatingTextPopup.Spawn(dPos + Vector3.up * 0.7f, "DRONE ÇARPTI! EĞİL!", Palette.DroneCore);
                }
            }
            else if ((_player.IsCrouching || _player.IsCrouchSliding) && playerBottom <= dPos.y && _dodgePopupCooldown <= 0f)
            {
                _dodgePopupCooldown = 1.4f;
                FloatingTextPopup.Spawn(pPos + Vector3.up * 1.4f, "EĞİLEREK KURTULDU!", Palette.SpaceNebulaCyan);
            }
        }
    }
}
