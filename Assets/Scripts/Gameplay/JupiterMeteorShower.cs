using Unity.Cinemachine;
using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Level 5 environmental hazard: triggers a dramatic explosion on Jupiter and
    /// periodically drops telegraphed, fair-to-dodge fireballs ahead of the player.
    /// </summary>
    public class JupiterMeteorShower : MonoBehaviour
    {
        private class ActiveMeteor
        {
            public GameObject Orb;
            public GameObject WarningRing;
            public Vector3 StartPos;
            public Vector3 TargetPos;
            public float Elapsed;
            public float FlightDuration;
            public float LingerRemaining;
            public bool Impacted;
            public bool Active;
        }

        [Header("References")]
        [SerializeField] private Transform jupiterTransform;
        [SerializeField] private Material flameCoreMaterial;
        [SerializeField] private Material warningRingMaterial;

        [Header("Fairness & Pacing")]
        [SerializeField] private float spawnIntervalSeconds = 2.65f;
        [SerializeField] private float telegraphFlightSeconds = 1.45f;
        [SerializeField] private float lingerBurnSeconds = 1.25f;
        [SerializeField] private float impactDamageRadius = 1.45f;
        [SerializeField] private float minForwardLead = 4.8f;
        [SerializeField] private float maxForwardLead = 11.2f;
        [SerializeField] private float lateralSpread = 2.4f;
        [SerializeField] private int poolSize = 4;

        private GameLoop _gameLoop;
        private ParkourPlayerController _player;
        private GameShellUI _shellUI;
        private SynthesizedAudioManager _audio;
        private CinemachineImpulseSource _impulse;

        private ActiveMeteor[] _pool;
        private GameObject _explosionCore;
        private GameObject _explosionShockwave;
        private float _explosionTimer = -1f;
        private float _aftershockTimer = 14f;
        private float _spawnTimer = 1.8f;
        private bool _initialExplosionTriggered;

        public bool ExplosionTriggered => _initialExplosionTriggered;
        public int ActiveMeteorCount { get; private set; }
        public int TotalImpacts { get; private set; }

        public void Configure(Transform jupiter, Material flameMat, Material ringMat)
        {
            jupiterTransform = jupiter;
            flameCoreMaterial = flameMat;
            warningRingMaterial = ringMat;
        }

        private void Awake()
        {
            _gameLoop = FindAnyObjectByType<GameLoop>();
            _player = FindAnyObjectByType<ParkourPlayerController>();
            _shellUI = FindAnyObjectByType<GameShellUI>();
            _audio = FindAnyObjectByType<SynthesizedAudioManager>();
            _impulse = FindAnyObjectByType<CinemachineImpulseSource>();

            if (jupiterTransform == null)
            {
                jupiterTransform = FindJupiterInScene();
            }

            BuildExplosionVisuals();
            BuildMeteorPool();
        }

        private Transform FindJupiterInScene()
        {
            GameObject backdrop = GameObject.Find("SpaceBackdrop");
            if (backdrop == null) return null;

            Transform best = null;
            float bestScale = 0f;
            foreach (Transform child in backdrop.transform)
            {
                string n = child.name.ToLowerInvariant();
                if (n.Contains("jupiter") || n.Contains("ring") || n.Contains("saturn"))
                {
                    return child;
                }
                float mag = child.localScale.magnitude;
                if (mag > bestScale && !n.Contains("ship"))
                {
                    bestScale = mag;
                    best = child;
                }
            }
            return best;
        }

        private void BuildExplosionVisuals()
        {
            Material mat = flameCoreMaterial != null ? flameCoreMaterial : warningRingMaterial;

            _explosionCore = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _explosionCore.name = "JupiterExplosionCore";
            _explosionCore.transform.SetParent(transform, false);
            Destroy(_explosionCore.GetComponent<Collider>());
            if (mat != null) _explosionCore.GetComponent<MeshRenderer>().sharedMaterial = mat;
            _explosionCore.SetActive(false);

            _explosionShockwave = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _explosionShockwave.name = "JupiterExplosionShockwave";
            _explosionShockwave.transform.SetParent(transform, false);
            Destroy(_explosionShockwave.GetComponent<Collider>());
            if (warningRingMaterial != null) _explosionShockwave.GetComponent<MeshRenderer>().sharedMaterial = warningRingMaterial;
            _explosionShockwave.SetActive(false);
        }

        private void BuildMeteorPool()
        {
            int count = Mathf.Clamp(poolSize, 2, 6);
            _pool = new ActiveMeteor[count];
            for (int i = 0; i < count; i++)
            {
                GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                orb.name = $"JupiterFlameOrb_{i + 1}";
                orb.transform.SetParent(transform, false);
                orb.transform.localScale = Vector3.one * 0.92f;
                Destroy(orb.GetComponent<Collider>());
                if (flameCoreMaterial != null) orb.GetComponent<MeshRenderer>().sharedMaterial = flameCoreMaterial;
                orb.SetActive(false);

                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = $"JupiterFlameWarning_{i + 1}";
                ring.transform.SetParent(transform, false);
                ring.transform.localScale = new Vector3(impactDamageRadius * 2f, 0.05f, impactDamageRadius * 2f);
                Destroy(ring.GetComponent<Collider>());
                if (warningRingMaterial != null) ring.GetComponent<MeshRenderer>().sharedMaterial = warningRingMaterial;
                ring.SetActive(false);

                _pool[i] = new ActiveMeteor
                {
                    Orb = orb,
                    WarningRing = ring,
                    Active = false
                };
            }
        }

        private void Update()
        {
            if (_gameLoop == null) _gameLoop = FindAnyObjectByType<GameLoop>();
            if (_player == null) _player = FindAnyObjectByType<ParkourPlayerController>();
            if (_gameLoop == null || _gameLoop.State != RunState.Running)
            {
                return;
            }

            float dt = Time.deltaTime;

            if (!_initialExplosionTriggered)
            {
                _initialExplosionTriggered = true;
                TriggerJupiterExplosion(showBanner: true);
            }

            UpdateExplosionVisuals(dt);

            _aftershockTimer -= dt;
            if (_aftershockTimer <= 0f)
            {
                _aftershockTimer = Random.Range(13f, 18f);
                TriggerJupiterExplosion(showBanner: false);
            }

            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = spawnIntervalSeconds;
                TrySpawnMeteorAhead();
            }

            UpdateMeteors(dt);
        }

        public void TriggerJupiterExplosion(bool showBanner)
        {
            _explosionTimer = 0f;
            Vector3 origin = GetJupiterOrigin();

            if (_explosionCore != null)
            {
                _explosionCore.transform.position = origin;
                _explosionCore.transform.localScale = Vector3.one * 2f;
                _explosionCore.SetActive(true);
            }
            if (_explosionShockwave != null)
            {
                _explosionShockwave.transform.position = origin;
                _explosionShockwave.transform.rotation = Quaternion.Euler(70f, 20f, 0f);
                _explosionShockwave.transform.localScale = new Vector3(4f, 0.35f, 4f);
                _explosionShockwave.SetActive(true);
            }

            _impulse?.GenerateImpulse(showBanner ? 0.55f : 0.25f);
            _audio?.PlayDamage();
            if (showBanner)
            {
                _shellUI?.TriggerMilestoneMoment("JÜPİTER PATLADI! ALEVLERDEN KAÇ!");
            }
        }

        private void UpdateExplosionVisuals(float dt)
        {
            if (_explosionTimer < 0f) return;

            _explosionTimer += dt;
            float duration = 2.2f;
            float t = Mathf.Clamp01(_explosionTimer / duration);
            Vector3 origin = GetJupiterOrigin();

            if (_explosionCore != null)
            {
                _explosionCore.transform.position = origin;
                float coreScale = Mathf.Lerp(4f, 32f, Mathf.Sin(t * Mathf.PI));
                _explosionCore.transform.localScale = Vector3.one * Mathf.Max(0.1f, coreScale);
                if (t >= 1f) _explosionCore.SetActive(false);
            }
            if (_explosionShockwave != null)
            {
                _explosionShockwave.transform.position = origin;
                float ringScale = Mathf.Lerp(6f, 68f, t);
                _explosionShockwave.transform.localScale = new Vector3(ringScale, 0.35f, ringScale);
                if (t >= 1f) _explosionShockwave.SetActive(false);
            }

            if (t >= 1f)
            {
                _explosionTimer = -1f;
            }
        }

        private Vector3 GetJupiterOrigin()
        {
            if (jupiterTransform != null) return jupiterTransform.position;
            if (_player != null) return _player.transform.position + new Vector3(-28f, 38f, 65f);
            return new Vector3(-28f, 38f, 65f);
        }

        private void TrySpawnMeteorAhead()
        {
            if (_player == null) return;

            // Keep Secret Garden and Finish area peaceful
            if (_player.transform.position.x < -14.5f || _player.transform.position.z > 212f)
            {
                return;
            }

            ActiveMeteor slot = null;
            for (int i = 0; i < _pool.Length; i++)
            {
                if (!_pool[i].Active)
                {
                    slot = _pool[i];
                    break;
                }
            }
            if (slot == null) return;

            Vector3 pPos = _player.transform.position;
            Vector3 fwd = _player.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

            float lead = Random.Range(minForwardLead, maxForwardLead);
            float side = Random.Range(-lateralSpread, lateralSpread);
            Vector3 probe = pPos + fwd * lead + right * side;

            // Snap target cleanly onto walkable platform surface below probe
            if (!Physics.Raycast(probe + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 22f))
            {
                // Fallback directly ahead on player's current height if probe missed a gap
                probe = pPos + fwd * minForwardLead;
                if (!Physics.Raycast(probe + Vector3.up * 8f, Vector3.down, out hit, 18f))
                {
                    return;
                }
            }

            // Never spawn directly under player's current feet so dodging is always fair
            Vector3 target = hit.point + Vector3.up * 0.06f;
            if ((target - pPos).sqrMagnitude < 3.2f * 3.2f)
            {
                return;
            }

            Vector3 jupiterDir = (GetJupiterOrigin() - target).normalized;
            slot.StartPos = target + jupiterDir * 36f + Vector3.up * 18f;
            slot.TargetPos = target;
            slot.Elapsed = 0f;
            slot.FlightDuration = telegraphFlightSeconds;
            slot.LingerRemaining = lingerBurnSeconds;
            slot.Impacted = false;
            slot.Active = true;

            slot.Orb.transform.position = slot.StartPos;
            slot.Orb.transform.localScale = Vector3.one * 0.92f;
            slot.Orb.SetActive(true);

            slot.WarningRing.transform.position = target;
            slot.WarningRing.SetActive(true);
        }

        private void UpdateMeteors(float dt)
        {
            int activeCount = 0;
            for (int i = 0; i < _pool.Length; i++)
            {
                ActiveMeteor m = _pool[i];
                if (!m.Active) continue;
                activeCount++;

                if (!m.Impacted)
                {
                    m.Elapsed += dt;
                    float t = Mathf.Clamp01(m.Elapsed / Mathf.Max(0.2f, m.FlightDuration));

                    // Smooth parabolic drop from Jupiter toward warning ring
                    Vector3 pos = Vector3.Lerp(m.StartPos, m.TargetPos + Vector3.up * 0.45f, t * t);
                    m.Orb.transform.position = pos;
                    m.Orb.transform.Rotate(210f * dt, 140f * dt, 0f, Space.Self);

                    // Pulse warning ring clearly as impact approaches
                    float pulse = 1f + 0.16f * Mathf.Sin(m.Elapsed * 14f);
                    float ringDia = impactDamageRadius * 2f * Mathf.Lerp(0.65f, 1.0f, t) * pulse;
                    m.WarningRing.transform.localScale = new Vector3(ringDia, 0.05f, ringDia);

                    if (t >= 1f)
                    {
                        m.Impacted = true;
                        TotalImpacts++;
                        m.WarningRing.SetActive(false);
                        m.Orb.transform.position = m.TargetPos + Vector3.up * 0.35f;
                        m.Orb.transform.localScale = new Vector3(1.55f, 0.75f, 1.55f);
                        CheckMeteorHit(m.TargetPos, impactDamageRadius);
                    }
                }
                else
                {
                    m.LingerRemaining -= dt;
                    float fade = Mathf.Clamp01(m.LingerRemaining / Mathf.Max(0.1f, lingerBurnSeconds));
                    m.Orb.transform.localScale = new Vector3(1.55f * fade, 0.75f * fade, 1.55f * fade);
                    CheckMeteorHit(m.TargetPos, impactDamageRadius * 0.72f);

                    if (m.LingerRemaining <= 0f)
                    {
                        m.Active = false;
                        m.Orb.SetActive(false);
                        m.WarningRing.SetActive(false);
                    }
                }
            }
            ActiveMeteorCount = activeCount;
        }

        private void CheckMeteorHit(Vector3 impactPos, float radius)
        {
            if (_player == null) return;
            Vector3 d = _player.transform.position - impactPos;
            float flatSq = d.x * d.x + d.z * d.z;
            if (flatSq <= radius * radius && Mathf.Abs(d.y) <= 1.6f)
            {
                Vector3 push = new Vector3(d.x, 0f, d.z);
                if (push.sqrMagnitude < 0.001f) push = -_player.transform.forward;
                _player.ApplyHazardKnockback(push.normalized);
            }
        }
    }
}
