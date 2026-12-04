using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Captive girl NPC behind a door. Triggers the abyssal-epic WarbringerGhesh-style rescue music upon approach,
    /// celebrates rescue, and accepts the collectible rose when carried.
    /// </summary>
    public class RescuableGirl : MonoBehaviour
    {
        [SerializeField] private float musicTriggerRange = 11.0f;
        [SerializeField] private float rescueRange = 2.6f;
        [SerializeField] private Transform leftArmPivot;
        [SerializeField] private Transform rightArmPivot;
        [SerializeField] private GameObject giftedFlowerVisual;

        private GameLoop _gameLoop;
        private SynthesizedAudioManager _audioManager;
        private Transform _playerTf;
        private bool _musicTriggered;
        private bool _flowerGiven;
        private float _promptCooldown;

        public bool IsFlowerGiven => _flowerGiven;

        public void Wire(Transform leftArm, Transform rightArm, GameObject flowerVis)
        {
            leftArmPivot = leftArm;
            rightArmPivot = rightArm;
            giftedFlowerVisual = flowerVis;
            if (giftedFlowerVisual != null) giftedFlowerVisual.SetActive(false);
        }

        private void Start()
        {
            _gameLoop = FindAnyObjectByType<GameLoop>();
            _audioManager = FindAnyObjectByType<SynthesizedAudioManager>();
            var pc = FindAnyObjectByType<ParkourPlayerController>();
            if (pc != null) _playerTf = pc.transform;
            if (giftedFlowerVisual != null) giftedFlowerVisual.SetActive(false);
        }

        private void Update()
        {
            if (_promptCooldown > 0f) _promptCooldown -= Time.deltaTime;

            // Gentle pleading wave until rescued, joyous bounce afterward
            float spd = _flowerGiven ? 8f : 3.6f;
            float amp = _flowerGiven ? 32f : 22f;
            if (rightArmPivot != null)
            {
                rightArmPivot.localRotation = Quaternion.Euler(-40f + Mathf.Sin(Time.time * spd) * amp, 0f, -16f);
            }
            if (leftArmPivot != null)
            {
                leftArmPivot.localRotation = Quaternion.Euler(-15f - Mathf.Cos(Time.time * spd) * (amp * 0.5f), 0f, 16f);
            }

            if (_gameLoop == null) _gameLoop = FindAnyObjectByType<GameLoop>();
            if (_audioManager == null) _audioManager = FindAnyObjectByType<SynthesizedAudioManager>();
            if (_playerTf == null)
            {
                var pc = FindAnyObjectByType<ParkourPlayerController>();
                if (pc != null) _playerTf = pc.transform;
            }
            if (_gameLoop == null || _playerTf == null || _gameLoop.State != RunState.Running)
            {
                return;
            }

            float distSq = (_playerTf.position - transform.position).sqrMagnitude;

            // Face player softly
            Vector3 look = _playerTf.position - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f && distSq <= musicTriggerRange * musicTriggerRange)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look.normalized, Vector3.up), 1f - Mathf.Exp(-5f * Time.deltaTime));
            }

            if (!_musicTriggered && distSq <= musicTriggerRange * musicTriggerRange)
            {
                _musicTriggered = true;
                _audioManager?.TriggerGirlFoundMusic();
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.1f, "KURTAR BENİ!", Palette.GirlDress);
            }

            if (distSq <= rescueRange * rescueRange)
            {
                if (_gameLoop.HasFlower && !_flowerGiven)
                {
                    _flowerGiven = true;
                    if (giftedFlowerVisual != null) giftedFlowerVisual.SetActive(true);
                    _gameLoop.RescueGirl(transform.position + Vector3.up * 1.4f);
                    FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.2f, "ÇİÇEK VERİLDİ & KURTARILDI!", Palette.FlowerRose);
                }
                else if (!_gameLoop.GirlRescued)
                {
                    _gameLoop.RescueGirl(transform.position + Vector3.up * 1.4f);
                    FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.2f, "KIZ KURTARILDI! (ÇİÇEK BUL!)", Palette.GirlDress);
                }
                else if (!_flowerGiven && _promptCooldown <= 0f)
                {
                    _promptCooldown = 2.6f;
                    FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.2f, "KIZ KURTARILDI! ÇİÇEĞİ DE GETİR!", Palette.FlowerRose);
                }
            }
        }
    }
}
