using UnityEngine;

namespace SkyParkour
{
    public enum MusicMood
    {
        Exploration,
        Tension,
        GirlRescue
    }

    /// <summary>
    /// Procedural PCM SFX synthesizer and adaptive 3-state crossfading music controller
    /// (Exploration, Tension/Combat, GirlRescue) with pause ducking and WebGL-safe volume control.
    /// </summary>
    public class SynthesizedAudioManager : MonoBehaviour
    {
        private const int SampleRate = 44100;
        private const float CrossfadeSeconds = 1.1f;
        private const float TensionHoldSeconds = 4.5f;

        [SerializeField] private GameLoop gameLoop;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.65f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;

        [Header("Music Tracks (Optional Inspector Overrides; else loads Resources/Music/*)")]
        [SerializeField] private AudioClip explorationMusicClip;
        [SerializeField] private AudioClip tensionMusicClip;
        [SerializeField] private AudioClip girlRescueMusicClip;

        private AudioSource _musicSourceA;
        private AudioSource _musicSourceB;
        private AudioSource _activeMusicSource;
        private AudioSource _sfxSource;
        private AudioSource _milestoneSource;

        private AudioClip _pickupClip;
        private AudioClip _jumpClip;
        private AudioClip _landClip;
        private AudioClip _damageClip;
        private AudioClip _milestoneClip;
        private AudioClip _uiClickClip;
        private AudioClip _ambientClip;

        private float _crossfadeAlpha = 1f;
        private float _scanTimer;
        private float _tensionHoldTimer;
        private bool _girlMusicLocked;

        private ParkourPlayerController _player;
        private SpaceMonster[] _monsters;
        private FlyingHazardDrone[] _drones;
        private HazardSweeper[] _sweepers;

        public float MusicVolume
        {
            get => musicVolume;
            set
            {
                musicVolume = Mathf.Clamp01(value);
                if (Mathf.Abs(PlayerSettingsBank.MusicVolume - musicVolume) > 0.001f)
                {
                    PlayerSettingsBank.MusicVolume = musicVolume;
                }
                ApplyVolumes();
            }
        }

        public float SfxVolume
        {
            get => sfxVolume;
            set
            {
                sfxVolume = Mathf.Clamp01(value);
                if (Mathf.Abs(PlayerSettingsBank.SfxVolume - sfxVolume) > 0.001f)
                {
                    PlayerSettingsBank.SfxVolume = sfxVolume;
                }
                ApplyVolumes();
            }
        }

        public MusicMood CurrentMood { get; private set; } = MusicMood.Exploration;
        public AudioSource AmbientSource => _activeMusicSource != null ? _activeMusicSource : _musicSourceA;
        public AudioSource SfxSource => _sfxSource;
        public AudioClip ActiveMusicClip => _activeMusicSource != null ? _activeMusicSource.clip : null;
        public AudioClip PickupClip => _pickupClip;
        public AudioClip MilestoneClip => _milestoneClip;

        private void Awake()
        {
            if (gameLoop == null)
            {
                gameLoop = FindAnyObjectByType<GameLoop>();
            }

            _musicSourceA = CreateLoopSource();
            _musicSourceB = CreateLoopSource();
            _activeMusicSource = _musicSourceA;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _milestoneSource = gameObject.AddComponent<AudioSource>();
            _milestoneSource.loop = false;
            _milestoneSource.playOnAwake = false;
            _milestoneSource.spatialBlend = 0f;

            BuildAllClips();
            ResolveMusicClips();

            musicVolume = PlayerSettingsBank.MusicVolume;
            sfxVolume = PlayerSettingsBank.SfxVolume;

            SetMusicMood(MusicMood.Exploration, immediate: true);
            ApplyVolumes();
        }

        private AudioSource CreateLoopSource()
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        private void ResolveMusicClips()
        {
            if (explorationMusicClip == null)
            {
                explorationMusicClip = Resources.Load<AudioClip>("Music/ExplorationMusic");
            }
            if (tensionMusicClip == null)
            {
                tensionMusicClip = Resources.Load<AudioClip>("Music/TensionMusic");
            }
            if (girlRescueMusicClip == null)
            {
                girlRescueMusicClip = Resources.Load<AudioClip>("Music/GirlRescueMusic");
            }

            if (explorationMusicClip == null) explorationMusicClip = _ambientClip;
            if (tensionMusicClip == null) tensionMusicClip = _ambientClip;
            if (girlRescueMusicClip == null) girlRescueMusicClip = _ambientClip;
        }

        private void OnEnable()
        {
            if (gameLoop != null)
            {
                gameLoop.StateChanged += OnStateChanged;
            }
        }

        private void OnDisable()
        {
            if (gameLoop != null)
            {
                gameLoop.StateChanged -= OnStateChanged;
            }
        }

        private void Update()
        {
            if (_crossfadeAlpha < 1f)
            {
                _crossfadeAlpha = Mathf.Min(1f, _crossfadeAlpha + Time.unscaledDeltaTime / Mathf.Max(0.05f, CrossfadeSeconds));
                ApplyVolumes();
            }

            if (gameLoop == null || gameLoop.State != RunState.Running || _girlMusicLocked)
            {
                return;
            }

            _scanTimer -= Time.unscaledDeltaTime;
            if (_tensionHoldTimer > 0f)
            {
                _tensionHoldTimer = Mathf.Max(0f, _tensionHoldTimer - Time.unscaledDeltaTime);
            }

            if (_scanTimer > 0f)
            {
                return;
            }
            _scanTimer = 0.25f;

            if (DetectTensionThreat())
            {
                _tensionHoldTimer = TensionHoldSeconds;
                if (CurrentMood != MusicMood.Tension)
                {
                    SetMusicMood(MusicMood.Tension);
                }
            }
            else if (_tensionHoldTimer <= 0f && CurrentMood == MusicMood.Tension)
            {
                SetMusicMood(MusicMood.Exploration);
            }
        }

        private bool DetectTensionThreat()
        {
            if (gameLoop != null && (gameLoop.Lives <= 1 || gameLoop.HealthPercent <= 0.201f))
            {
                return true;
            }

            if (_player == null)
            {
                _player = FindAnyObjectByType<ParkourPlayerController>();
            }
            if (_player == null)
            {
                return false;
            }
            if (_player.IsInMud)
            {
                return true;
            }

            Vector3 p = _player.transform.position;

            if (_monsters == null) _monsters = FindObjectsByType<SpaceMonster>(FindObjectsSortMode.None);
            for (int i = 0; i < _monsters.Length; i++)
            {
                if (_monsters[i] != null && _monsters[i].IsAlive && (_monsters[i].transform.position - p).sqrMagnitude <= 17f * 17f)
                {
                    return true;
                }
            }

            if (_drones == null) _drones = FindObjectsByType<FlyingHazardDrone>(FindObjectsSortMode.None);
            for (int i = 0; i < _drones.Length; i++)
            {
                if (_drones[i] != null && _drones[i].gameObject.activeInHierarchy && (_drones[i].transform.position - p).sqrMagnitude <= 15f * 15f)
                {
                    return true;
                }
            }

            if (_sweepers == null) _sweepers = FindObjectsByType<HazardSweeper>(FindObjectsSortMode.None);
            for (int i = 0; i < _sweepers.Length; i++)
            {
                if (_sweepers[i] != null && _sweepers[i].gameObject.activeInHierarchy && (_sweepers[i].transform.position - p).sqrMagnitude <= 10f * 10f)
                {
                    return true;
                }
            }

            return false;
        }

        public void TriggerGirlFoundMusic()
        {
            _girlMusicLocked = true;
            SetMusicMood(MusicMood.GirlRescue);
        }

        public void SetMusicMood(MusicMood mood, bool immediate = false)
        {
            AudioClip targetClip = mood switch
            {
                MusicMood.Tension => tensionMusicClip,
                MusicMood.GirlRescue => girlRescueMusicClip,
                _ => explorationMusicClip
            };
            if (targetClip == null) targetClip = _ambientClip;

            if (_activeMusicSource != null && _activeMusicSource.clip == targetClip && _activeMusicSource.isPlaying && CurrentMood == mood)
            {
                return;
            }

            CurrentMood = mood;
            AudioSource nextSource = _activeMusicSource == _musicSourceA ? _musicSourceB : _musicSourceA;
            if (nextSource == null)
            {
                return;
            }

            nextSource.clip = targetClip;
            if (!nextSource.isPlaying)
            {
                nextSource.time = 0f;
                nextSource.Play();
            }

            _activeMusicSource = nextSource;
            _crossfadeAlpha = immediate ? 1f : 0f;
            if (immediate)
            {
                AudioSource prevSource = _activeMusicSource == _musicSourceA ? _musicSourceB : _musicSourceA;
                if (prevSource != null) prevSource.Stop();
            }
            ApplyVolumes();
        }

        public void PlayPickup()
        {
            if (_sfxSource == null || _pickupClip == null) return;
            _sfxSource.pitch = Random.Range(0.92f, 1.08f);
            _sfxSource.clip = _pickupClip;
            _sfxSource.Play();
        }

        public void PlayJump()
        {
            if (_sfxSource == null || _jumpClip == null) return;
            _sfxSource.pitch = Random.Range(0.96f, 1.04f);
            _sfxSource.PlayOneShot(_jumpClip, sfxVolume);
        }

        public void PlayLand()
        {
            if (_sfxSource == null || _landClip == null) return;
            _sfxSource.pitch = Random.Range(0.94f, 1.06f);
            _sfxSource.PlayOneShot(_landClip, sfxVolume * 0.7f);
        }

        public void PlayDamage()
        {
            if (_sfxSource == null || _damageClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_damageClip, sfxVolume);
        }

        public void PlayMilestone()
        {
            if (_milestoneSource == null || _milestoneClip == null) return;
            _milestoneSource.pitch = 1f;
            _milestoneSource.clip = _milestoneClip;
            _milestoneSource.Play();
        }

        public void PlayUiClick()
        {
            if (_sfxSource == null || _uiClickClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_uiClickClip, sfxVolume * 0.8f);
        }

        private void OnStateChanged(RunState state)
        {
            if (state == RunState.Ready)
            {
                _girlMusicLocked = false;
                _tensionHoldTimer = 0f;
                _monsters = null;
                _drones = null;
                _sweepers = null;
                SetMusicMood(MusicMood.Exploration, immediate: false);
            }
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            float duck = (gameLoop != null && gameLoop.State == RunState.Paused) ? 0.45f : 1f;
            float targetMusic = musicVolume * 0.48f * duck;

            AudioSource prevSource = _activeMusicSource == _musicSourceA ? _musicSourceB : _musicSourceA;
            if (_activeMusicSource != null)
            {
                _activeMusicSource.volume = targetMusic * _crossfadeAlpha;
            }
            if (prevSource != null)
            {
                float prevVol = targetMusic * (1f - _crossfadeAlpha);
                prevSource.volume = prevVol;
                if (_crossfadeAlpha >= 0.999f && prevSource.isPlaying)
                {
                    prevSource.Stop();
                }
            }

            if (_sfxSource != null)
            {
                _sfxSource.volume = sfxVolume;
            }
            if (_milestoneSource != null)
            {
                _milestoneSource.volume = sfxVolume * 0.9f;
            }
        }

        private void BuildAllClips()
        {
            _pickupClip = CreateSweepClip("SFX_Pickup", 0.09f, 880f, 1320f, 0.55f);
            _jumpClip = CreateSweepClip("SFX_Jump", 0.095f, 320f, 560f, 0.4f);
            _landClip = CreateSweepClip("SFX_Land", 0.07f, 140f, 70f, 0.45f);
            _damageClip = CreateSweepClip("SFX_Damage", 0.14f, 220f, 110f, 0.55f);
            _milestoneClip = CreateTriadClip("SFX_Milestone", 0.12f, new[] { 523.25f, 659.25f, 783.99f }, 0.45f);
            _uiClickClip = CreateNoiseClickClip("SFX_UiClick", 0.02f, 0.35f);
            _ambientClip = CreateAmbientBedClip("AMB_SkyBreeze", 6.0f, 0.22f);
        }

        private static AudioClip CreateSweepClip(string clipName, float duration, float startHz, float endHz, float amplitude)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float decay = 1f - t;
                data[i] = Mathf.Sin(phase) * amplitude * decay * FadeEnvelope(i, samples);
            }

            return BuildClip(clipName, data);
        }

        private static AudioClip CreateTriadClip(string clipName, float noteDur, float[] freqs, float amplitude)
        {
            int noteSamples = Mathf.RoundToInt(noteDur * SampleRate);
            int stepSamples = Mathf.RoundToInt(noteDur * 0.85f * SampleRate);
            int totalSamples = stepSamples * (freqs.Length - 1) + noteSamples;
            float[] data = new float[totalSamples];

            for (int n = 0; n < freqs.Length; n++)
            {
                int offset = n * stepSamples;
                float phase = 0f;
                for (int i = 0; i < noteSamples && (offset + i) < totalSamples; i++)
                {
                    float t = (float)i / noteSamples;
                    phase += (2f * Mathf.PI * freqs[n]) / SampleRate;
                    float env = FadeEnvelope(i, noteSamples) * (1f - t * 0.4f);
                    float wave = (Mathf.Sin(phase) * 0.8f + Mathf.Sign(Mathf.Sin(phase)) * 0.2f);
                    data[offset + i] = Mathf.Clamp(data[offset + i] + wave * amplitude * env, -1f, 1f);
                }
            }

            return BuildClip(clipName, data);
        }

        private static AudioClip CreateNoiseClickClip(string clipName, float duration, float amplitude)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[samples];
            var rng = new System.Random(1337);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.35f);
                float t = (float)i / samples;
                data[i] = lp * amplitude * (1f - t) * FadeEnvelope(i, samples);
            }

            return BuildClip(clipName, data);
        }

        private static AudioClip CreateAmbientBedClip(string clipName, float duration, float amplitude)
        {
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random(42);
            float brown = 0f;
            for (int i = 0; i < samples; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown + white * 0.025f, -0.8f, 0.8f);
                float tSec = (float)i / SampleRate;
                float pad = Mathf.Sin(2f * Mathf.PI * 196f * tSec) * 0.12f
                          + Mathf.Sin(2f * Mathf.PI * 293.66f * tSec) * 0.08f;
                float swell = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * (tSec / duration));
                data[i] = Mathf.Clamp((brown * 0.45f + pad) * amplitude * swell * FadeEnvelope(i, samples), -1f, 1f);
            }

            return BuildClip(clipName, data);
        }

        private static float FadeEnvelope(int index, int totalSamples)
        {
            int fadeSamples = Mathf.Min(totalSamples / 3, Mathf.RoundToInt(0.005f * SampleRate));
            if (fadeSamples <= 0)
            {
                return 1f;
            }

            if (index < fadeSamples)
            {
                return (float)index / fadeSamples;
            }
            if (index > totalSamples - fadeSamples)
            {
                return Mathf.Max(0f, (float)(totalSamples - index) / fadeSamples);
            }
            return 1f;
        }

        private static AudioClip BuildClip(string clipName, float[] data)
        {
            var clip = AudioClip.Create(clipName, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
