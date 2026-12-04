using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Patrolling space monster that chases nearby players and can be defeated with staff strikes.
    /// </summary>
    public class SpaceMonster : MonoBehaviour
    {
        [SerializeField] private Vector3 patrolOffset = new Vector3(3.2f, 0f, 0f);
        [SerializeField] private float patrolSpeed = 2.6f;
        [SerializeField] private float chaseSpeed = 4.0f;
        [SerializeField] private float aggroRange = 9.0f;
        [SerializeField] private int maxHealth = 2;

        private Vector3 _originPos;
        private int _health;
        private float _hitFlashTimer;
        private float _damageCooldown;
        private Vector3 _knockVel;
        private Transform _playerTf;
        private GameLoop _gameLoop;

        public bool IsAlive => _health > 0 && gameObject.activeInHierarchy;

        private void Awake()
        {
            _originPos = transform.position;
            _health = maxHealth;
        }

        private void Start()
        {
            _gameLoop = FindAnyObjectByType<GameLoop>();
            var pc = FindAnyObjectByType<ParkourPlayerController>();
            if (pc != null)
            {
                _playerTf = pc.transform;
            }
        }

        private void Update()
        {
            if (_health <= 0)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= dt;
                transform.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(_hitFlashTimer * 35f));
            }
            else
            {
                transform.localScale = Vector3.one;
            }

            if (_damageCooldown > 0f)
            {
                _damageCooldown -= dt;
            }

            if (_knockVel.sqrMagnitude > 0.01f)
            {
                transform.position += _knockVel * dt;
                _knockVel = Vector3.MoveTowards(_knockVel, Vector3.zero, 20f * dt);
                return;
            }

            Vector3 target = _originPos + patrolOffset * Mathf.Sin(Time.time * patrolSpeed * 0.45f);
            float moveSpd = patrolSpeed;

            if (_playerTf != null && _gameLoop != null && _gameLoop.State == RunState.Running)
            {
                Vector3 toPlayer = _playerTf.position - _originPos;
                toPlayer.y = 0f;
                if (toPlayer.magnitude <= aggroRange)
                {
                    target = new Vector3(_playerTf.position.x, _originPos.y, _playerTf.position.z);
                    moveSpd = chaseSpeed;
                }

                Vector3 delta = _playerTf.position - transform.position;
                Vector3 flatDelta = new Vector3(delta.x, 0f, delta.z);
                if (flatDelta.magnitude <= 1.25f && Mathf.Abs(delta.y) <= 1.5f && _damageCooldown <= 0f)
                {
                    var player = _playerTf.GetComponent<ParkourPlayerController>();
                    if (player != null)
                    {
                        _damageCooldown = 1.0f;
                        Vector3 push = flatDelta.sqrMagnitude > 0.001f ? flatDelta.normalized : transform.forward;
                        player.ApplyHazardKnockback(push);
                    }
                }
            }

            Vector3 next = Vector3.MoveTowards(transform.position, target, moveSpd * dt);
            Vector3 look = target - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.002f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look.normalized, Vector3.up), 1f - Mathf.Exp(-8f * dt));
            }
            transform.position = next;
        }

        public void TakeStaffHit(Vector3 hitDirection, int damage = 1)
        {
            if (_health <= 0)
            {
                return;
            }

            _health -= Mathf.Max(1, damage);
            _hitFlashTimer = 0.25f;

            Vector3 dir = hitDirection;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                _knockVel = dir.normalized * 6.5f;
            }

            FloatingTextPopup.Spawn(transform.position + Vector3.up * 1.4f, "VURDU!", Palette.Accent);

            if (_health <= 0)
            {
                _gameLoop?.RegisterMonsterDefeated(transform.position + Vector3.up * 0.9f);
                gameObject.SetActive(false);
            }
        }
    }
}
