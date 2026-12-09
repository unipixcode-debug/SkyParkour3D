using Unity.Cinemachine;
using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Level 5 Giant Sky Boss: multi-phase titan with telegraphed ground shockwaves,
    /// weak-point vulnerability to the Secret Weapon, and automatic Golden Key drop on defeat.
    /// </summary>
    public class GiantBossMonster : MonoBehaviour
    {
        [Header("Boss Stats")]
        [SerializeField] private int maxHealth = 18;
        [SerializeField] private float aggroRange = 22f;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float shockwaveInterval = 4.6f;
        [SerializeField] private float shockwaveMaxRadius = 8.5f;

        [Header("Visuals")]
        [SerializeField] private Renderer weakPointRenderer;
        [SerializeField] private Material shockwaveMaterial;

        private int _health;
        private Vector3 _originPos;
        private ParkourPlayerController _player;
        private GameLoop _gameLoop;
        private GameShellUI _shellUI;
        private SynthesizedAudioManager _audio;
        private CinemachineImpulseSource _impulse;

        private GameObject _shockwaveRing;
        private float _shockwaveTimer = 2.8f;
        private float _shockwaveActiveElapsed = -1f;
        private float _contactCooldown;
        private float _hitFlashTimer;
        private Vector3 _baseScale;

        public bool IsAlive => _health > 0;
        public int CurrentHealth => _health;
        public int MaxHealth => maxHealth;
        public float HealthPercent => maxHealth > 0 ? Mathf.Clamp01((float)_health / maxHealth) : 0f;

        public void Configure(Renderer weakRend, Material waveMat)
        {
            weakPointRenderer = weakRend;
            shockwaveMaterial = waveMat;
        }

        private void Awake()
        {
            _health = maxHealth;
            _originPos = transform.position;
            _baseScale = transform.localScale;
            _gameLoop = FindAnyObjectByType<GameLoop>();
            _shellUI = FindAnyObjectByType<GameShellUI>();
            _audio = FindAnyObjectByType<SynthesizedAudioManager>();
            _impulse = FindAnyObjectByType<CinemachineImpulseSource>();

            BuildShockwaveRing();
        }

        private void BuildShockwaveRing()
        {
            _shockwaveRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _shockwaveRing.name = "BossShockwaveRing";
            _shockwaveRing.transform.SetParent(transform.parent, false);
            Destroy(_shockwaveRing.GetComponent<Collider>());
            if (shockwaveMaterial != null)
            {
                _shockwaveRing.GetComponent<MeshRenderer>().sharedMaterial = shockwaveMaterial;
            }
            _shockwaveRing.SetActive(false);
        }

        private void Update()
        {
            if (_health <= 0) return;

            float dt = Time.deltaTime;
            if (_contactCooldown > 0f) _contactCooldown -= dt;
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= dt;
                transform.localScale = _baseScale * (1f + 0.08f * Mathf.Sin(_hitFlashTimer * 45f));
            }
            else
            {
                transform.localScale = _baseScale;
            }

            if (_player == null) _player = FindAnyObjectByType<ParkourPlayerController>();
            if (_gameLoop == null) _gameLoop = FindAnyObjectByType<GameLoop>();
            if (_player == null || _gameLoop == null || _gameLoop.State != RunState.Running) return;

            Vector3 toPlayer = _player.transform.position - transform.position;
            Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float dist = flat.magnitude;

            if (dist <= aggroRange)
            {
                // Phase speed scaling
                float phaseMult = HealthPercent < 0.35f ? 1.38f : (HealthPercent < 0.68f ? 1.18f : 1f);
                if (flat.sqrMagnitude > 0.01f)
                {
                    Quaternion look = Quaternion.LookRotation(flat.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-5f * dt));
                }

                // Stay within citadel bounds around origin
                Vector3 nextPos = Vector3.MoveTowards(transform.position, new Vector3(_player.transform.position.x, _originPos.y, _player.transform.position.z), moveSpeed * phaseMult * dt);
                if ((nextPos - _originPos).magnitude <= 11.5f)
                {
                    transform.position = nextPos;
                }

                // Direct body contact hit
                if (dist <= 2.35f && Mathf.Abs(toPlayer.y) <= 2.6f && _contactCooldown <= 0f)
                {
                    _contactCooldown = 1.15f;
                    Vector3 push = flat.sqrMagnitude > 0.001f ? flat.normalized : transform.forward;
                    _player.ApplyHazardKnockback(push);
                }

                // Periodic Ground Shockwave (jump over it!)
                _shockwaveTimer -= dt * phaseMult;
                if (_shockwaveTimer <= 0f && _shockwaveActiveElapsed < 0f)
                {
                    _shockwaveTimer = shockwaveInterval;
                    _shockwaveActiveElapsed = 0f;
                    _shockwaveRing.transform.position = transform.position + Vector3.up * 0.18f;
                    _shockwaveRing.transform.localScale = new Vector3(2.2f, 0.14f, 2.2f);
                    _shockwaveRing.SetActive(true);
                    _impulse?.GenerateImpulse(0.4f);
                    FloatingTextPopup.Spawn(transform.position + Vector3.up * 4.2f, "ŞOK DALGASI! ZIPLA!", Palette.Hazard);
                }
            }

            UpdateShockwave(dt);
        }

        private void UpdateShockwave(float dt)
        {
            if (_shockwaveActiveElapsed < 0f) return;

            _shockwaveActiveElapsed += dt;
            float duration = 1.15f;
            float t = Mathf.Clamp01(_shockwaveActiveElapsed / duration);
            float radius = Mathf.Lerp(1.6f, shockwaveMaxRadius, t);

            if (_shockwaveRing != null)
            {
                _shockwaveRing.transform.localScale = new Vector3(radius * 2f, 0.14f, radius * 2f);
            }

            if (_player != null && _contactCooldown <= 0f)
            {
                Vector3 d = _player.transform.position - _shockwaveRing.transform.position;
                float flatDist = new Vector2(d.x, d.z).magnitude;
                bool playerLow = d.y < 1.05f && d.y > -0.8f;
                if (Mathf.Abs(flatDist - radius) <= 0.85f && playerLow)
                {
                    _contactCooldown = 0.95f;
                    Vector3 push = new Vector3(d.x, 0f, d.z);
                    if (push.sqrMagnitude < 0.001f) push = Vector3.back;
                    _player.ApplyHazardKnockback(push.normalized);
                }
            }

            if (t >= 1f)
            {
                _shockwaveActiveElapsed = -1f;
                if (_shockwaveRing != null) _shockwaveRing.SetActive(false);
            }
        }

        public void TakeBossHit(Vector3 hitDir, int damage, bool isSecretWeapon)
        {
            if (_health <= 0) return;

            int applied = isSecretWeapon ? Mathf.Max(3, damage * 2) : Mathf.Max(1, damage);
            _health = Mathf.Max(0, _health - applied);
            _hitFlashTimer = 0.25f;

            int pct = Mathf.RoundToInt(HealthPercent * 100f);
            FloatingTextPopup.Spawn(
                transform.position + Vector3.up * 4.0f,
                isSecretWeapon ? $"DEV BOSS KRİTİK! %{pct}" : $"DEV BOSS %{pct}",
                isSecretWeapon ? Palette.KeyGold : Palette.Accent);

            if (_health <= 0)
            {
                if (_shockwaveRing != null) _shockwaveRing.SetActive(false);
                PlayerProgressBank.AddDiamonds(5);
                _gameLoop?.NotifyBankCurrenciesChanged();
                _gameLoop?.CollectKey(transform.position + Vector3.up * 2.0f);
                _gameLoop?.RegisterMonsterDefeated(transform.position + Vector3.up * 2.2f);
                _shellUI?.TriggerMilestoneMoment("DEV CANAVAR YENİLDİ! +5 ELMAS & ANAHTAR!");
                _audio?.PlayMilestone();
                gameObject.SetActive(false);
            }
        }
    }
}
