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
        [SerializeField] private bool requiresSecretWeapon = false;
        [SerializeField] private int armoredMaxHealth = 12;

        private Vector3 _originPos;
        private int _health;
        private float _hitFlashTimer;
        private float _damageCooldown;
        private float _warnCooldown;
        private Vector3 _knockVel;
        private Transform _playerTf;
        private GameLoop _gameLoop;

        public bool IsAlive => _health > 0 && gameObject.activeInHierarchy;
        public bool RequiresSecretWeapon => requiresSecretWeapon;
        public int CurrentHealth => _health;

        private void Awake()
        {
            _originPos = transform.position;
            _health = requiresSecretWeapon ? Mathf.Max(maxHealth, armoredMaxHealth) : maxHealth;
        }

        public void ConfigureArmor(bool needsSecretWeapon, int armoredHp = 12)
        {
            requiresSecretWeapon = needsSecretWeapon;
            armoredMaxHealth = armoredHp;
            _health = requiresSecretWeapon ? Mathf.Max(maxHealth, armoredMaxHealth) : maxHealth;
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
            if (_warnCooldown > 0f)
            {
                _warnCooldown -= dt;
            }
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

        public void TakeStaffHit(Vector3 hitDirection, int damage = 1, bool isSecretWeapon = false)
        {
            if (_health <= 0)
            {
                return;
            }

            int appliedDamage = (requiresSecretWeapon && !isSecretWeapon) ? 1 : Mathf.Max(1, damage);
            _health -= appliedDamage;
            _hitFlashTimer = 0.25f;

            Vector3 dir = hitDirection;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                float knock = (requiresSecretWeapon && !isSecretWeapon) ? 2.5f : (isSecretWeapon ? 9.5f : 6.5f);
                _knockVel = dir.normalized * knock;
            }

            if (requiresSecretWeapon && !isSecretWeapon)
            {
                if (_warnCooldown <= 0f)
                {
                    _warnCooldown = 0.9f;
                    FloatingTextPopup.Spawn(transform.position + Vector3.up * 1.5f, "ZIRHLI! GİZLİ SİLAH BUL!", Palette.Hazard);
                }
            }
            else if (isSecretWeapon)
            {
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 1.5f, "GİZLİ SİLAH KRİTİK!", Palette.KeyGold);
            }
            else
            {
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 1.4f, "VURDU!", Palette.Accent);
            }

            if (_health <= 0)
            {
                _gameLoop?.RegisterMonsterDefeated(transform.position + Vector3.up * 0.9f);
                gameObject.SetActive(false);
            }
        }
    }
}
