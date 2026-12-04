using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Coordinates game-feel responses (scale pop, camera impulse, hit-stop, VFX, popups, audio).
    /// </summary>
    public class FeelManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameLoop gameLoop;
        [SerializeField] private ParkourPlayerController playerController;
        [SerializeField] private Transform playerVisualProxy;
        [SerializeField] private VfxManager vfxManager;
        [SerializeField] private SynthesizedAudioManager audioManager;
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private GameShellUI shellUI;

        [Header("Tunables")]
        [SerializeField] private float pickupPopScale = 1.24f;
        [SerializeField] private float pickupPopDuration = 0.16f;
        [SerializeField] private float damageShakeForce = 0.45f;
        [SerializeField] private float hitStopDuration = 0.06f;

        private Vector3 _visualBaselineScale = Vector3.one;
        private Coroutine _popRoutine;
        private Coroutine _hitStopRoutine;

        private void Awake()
        {
            if (gameLoop == null) gameLoop = FindAnyObjectByType<GameLoop>();
            if (playerController == null) playerController = FindAnyObjectByType<ParkourPlayerController>();
            if (vfxManager == null) vfxManager = FindAnyObjectByType<VfxManager>();
            if (audioManager == null) audioManager = FindAnyObjectByType<SynthesizedAudioManager>();
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
            if (shellUI == null) shellUI = FindAnyObjectByType<GameShellUI>();

            if (playerVisualProxy != null)
            {
                _visualBaselineScale = playerVisualProxy.localScale;
            }
        }

        private void OnEnable()
        {
            if (gameLoop != null)
            {
                gameLoop.GemCollected += OnGemCollected;
                gameLoop.CoinCollected += OnCoinCollected;
                gameLoop.SilverCollected += OnSilverCollected;
                gameLoop.DiamondCollected += OnDiamondCollected;
                gameLoop.KeyCollected += OnKeyCollected;
                gameLoop.FlowerCollected += OnFlowerCollected;
                gameLoop.GirlRescuedEvent += OnGirlRescued;
                gameLoop.SecretWeaponCollected += OnSecretWeaponCollected;
                gameLoop.MonsterDefeated += OnMonsterDefeated;
                gameLoop.CheckpointReached += OnCheckpointReached;
                gameLoop.PlayerDamaged += OnPlayerDamaged;
                gameLoop.StateChanged += OnStateChanged;
            }
            if (playerController != null)
            {
                playerController.Jumped += OnPlayerJumped;
                playerController.Landed += OnPlayerLanded;
                playerController.SlideTick += OnSlideTick;
                playerController.StaffSwung += OnStaffSwung;
            }
        }

        private void OnDisable()
        {
            if (gameLoop != null)
            {
                gameLoop.GemCollected -= OnGemCollected;
                gameLoop.CoinCollected -= OnCoinCollected;
                gameLoop.SilverCollected -= OnSilverCollected;
                gameLoop.DiamondCollected -= OnDiamondCollected;
                gameLoop.KeyCollected -= OnKeyCollected;
                gameLoop.FlowerCollected -= OnFlowerCollected;
                gameLoop.GirlRescuedEvent -= OnGirlRescued;
                gameLoop.SecretWeaponCollected -= OnSecretWeaponCollected;
                gameLoop.MonsterDefeated -= OnMonsterDefeated;
                gameLoop.CheckpointReached -= OnCheckpointReached;
                gameLoop.PlayerDamaged -= OnPlayerDamaged;
                gameLoop.StateChanged -= OnStateChanged;
            }
            if (playerController != null)
            {
                playerController.Jumped -= OnPlayerJumped;
                playerController.Landed -= OnPlayerLanded;
                playerController.SlideTick -= OnSlideTick;
                playerController.StaffSwung -= OnStaffSwung;
            }
        }

        private void OnGemCollected(Vector3 worldPos)
        {
            TriggerCollectorPop();
            vfxManager?.PlayPickupBurst(worldPos);
            FloatingTextPopup.Spawn(worldPos, "+1 GEM", Palette.Accent);
            audioManager?.PlayPickup();
            impulseSource?.GenerateImpulse(0.12f);
        }

        private void OnCoinCollected(Vector3 worldPos)
        {
            TriggerCollectorPop();
            vfxManager?.PlayPickupBurst(worldPos);
            FloatingTextPopup.Spawn(worldPos, "+1 ALTIN", Palette.GoldCoin);
            audioManager?.PlayPickup();
        }

        private void OnSilverCollected(Vector3 worldPos)
        {
            TriggerCollectorPop();
            vfxManager?.PlayPickupBurst(worldPos);
            FloatingTextPopup.Spawn(worldPos, "+1 GÜMÜŞ", Palette.SilverCoin);
            audioManager?.PlayPickup();
        }

        private void OnDiamondCollected(Vector3 worldPos)
        {
            TriggerCollectorPop();
            vfxManager?.PlayPickupBurst(worldPos);
            FloatingTextPopup.Spawn(worldPos, "+1 ELMAS", Palette.DiamondCyan);
            audioManager?.PlayMilestone();
            impulseSource?.GenerateImpulse(0.16f);
        }

        private void OnKeyCollected(Vector3 worldPos)
        {
            TriggerCollectorPop();
            vfxManager?.PlayMilestoneConfetti(worldPos);
            FloatingTextPopup.Spawn(worldPos, "ANAHTAR ALINDI!", Palette.KeyGold);
            audioManager?.PlayMilestone();
            shellUI?.TriggerMilestoneMoment("ANAHTAR ALINDI!");
        }

        private void OnFlowerCollected(Vector3 worldPos)
        {
            TriggerCollectorPop();
            vfxManager?.PlayPickupBurst(worldPos);
            FloatingTextPopup.Spawn(worldPos, "ÇİÇEK ALINDI!", Palette.FlowerRose);
            audioManager?.PlayMilestone();
            shellUI?.TriggerMilestoneMoment("GÜL ÇİÇEĞİ ALINDI!");
        }

        private void OnGirlRescued(Vector3 worldPos)
        {
            TriggerCollectorPop();
            vfxManager?.PlayMilestoneConfetti(worldPos);
            audioManager?.PlayMilestone();
            shellUI?.TriggerMilestoneMoment(gameLoop != null && gameLoop.HasFlower ? "KIZ KURTARILDI & ÇİÇEK VERİLDİ!" : "KIZ KURTARILDI!");
        }

        private void OnSecretWeaponCollected(Vector3 worldPos, string weaponName)
        {
            TriggerCollectorPop();
            vfxManager?.PlayMilestoneConfetti(worldPos);
            FloatingTextPopup.Spawn(worldPos, $"GİZLİ SİLAH: {weaponName}!", Palette.KeyGold);
            audioManager?.PlayMilestone();
            shellUI?.TriggerMilestoneMoment($"GİZLİ SİLAH ALINDI: {weaponName}");
        }

        private void OnMonsterDefeated(Vector3 worldPos)
        {
            vfxManager?.PlayPickupBurst(worldPos);
            FloatingTextPopup.Spawn(worldPos, "CANAVAR YENİLDİ!", Palette.Accent);
            audioManager?.PlayMilestone();
            impulseSource?.GenerateImpulse(0.28f);
        }

        private void OnStaffSwung()
        {
            audioManager?.PlayJump();
        }

        private void OnCheckpointReached(Vector3 worldPos)
        {
            vfxManager?.PlayPickupBurst(worldPos);
            FloatingTextPopup.Spawn(worldPos, "CHECKPOINT!", Palette.MovingPlatform);
            audioManager?.PlayMilestone();
            shellUI?.TriggerMilestoneMoment("CHECKPOINT REACHED!");
        }

        private void OnPlayerDamaged(Vector3 worldPos)
        {
            if (gameLoop != null && gameLoop.CurrentHealth > 0 && gameLoop.CurrentHealth < gameLoop.MaxHealth)
            {
                float pct = gameLoop.HealthPercent;
                Color popColor = pct <= 0.101f ? Palette.HealthRed : (pct <= 0.201f ? Palette.HealthYellow : Palette.Hazard);
                FloatingTextPopup.Spawn(worldPos, "-10% SAĞLIK", popColor);
            }
            else
            {
                FloatingTextPopup.Spawn(worldPos, "-1 CAN!", Palette.Hazard);
            }
            audioManager?.PlayDamage();
            impulseSource?.GenerateImpulse(damageShakeForce);
            TriggerHitStop();
        }

        private void OnStateChanged(RunState state)
        {
            if (state == RunState.Won)
            {
                Vector3 pos = playerController != null ? playerController.transform.position : Vector3.zero;
                vfxManager?.PlayMilestoneConfetti(pos + Vector3.up * 1.5f);
                audioManager?.PlayMilestone();
                string winMsg = (gameLoop != null && gameLoop.LastWinAddedBonusLife)
                    ? "BÖLÜM GEÇİLDİ! +1 CAN EKLENDİ!"
                    : "BÖLÜM TAMAMLANDI!";
                shellUI?.TriggerMilestoneMoment(winMsg);
            }
            else if (state == RunState.Lost)
            {
                audioManager?.PlayDamage();
            }
        }

        private void OnPlayerJumped()
        {
            audioManager?.PlayJump();
        }

        private void OnPlayerLanded()
        {
            if (playerController != null)
            {
                vfxManager?.PlayLandPuff(playerController.transform.position);
            }
            audioManager?.PlayLand();
        }

        private void OnSlideTick(Vector3 worldPos)
        {
            vfxManager?.PlayLandPuff(worldPos);
        }

        private void TriggerCollectorPop()
        {
            if (playerVisualProxy == null)
            {
                return;
            }

            if (_popRoutine != null)
            {
                StopCoroutine(_popRoutine);
                playerVisualProxy.localScale = _visualBaselineScale;
            }
            _popRoutine = StartCoroutine(PopCoroutine());
        }

        private IEnumerator PopCoroutine()
        {
            Vector3 peak = _visualBaselineScale * pickupPopScale;
            yield return Ease.Tween(pickupPopDuration * 0.4f, t =>
            {
                if (playerVisualProxy != null)
                {
                    playerVisualProxy.localScale = Vector3.Lerp(_visualBaselineScale, peak, t);
                }
            }, Ease.OutCubic, unscaled: true);

            yield return Ease.Tween(pickupPopDuration * 0.6f, t =>
            {
                if (playerVisualProxy != null)
                {
                    playerVisualProxy.localScale = Vector3.LerpUnclamped(peak, _visualBaselineScale, t);
                }
            }, Ease.OutBack, unscaled: true);

            if (playerVisualProxy != null)
            {
                playerVisualProxy.localScale = _visualBaselineScale;
            }
            _popRoutine = null;
        }

        private void TriggerHitStop()
        {
            if (_hitStopRoutine != null)
            {
                StopCoroutine(_hitStopRoutine);
            }
            _hitStopRoutine = StartCoroutine(HitStopCoroutine());
        }

        private IEnumerator HitStopCoroutine()
        {
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(hitStopDuration);
            if (gameLoop == null || gameLoop.State == RunState.Running)
            {
                Time.timeScale = 1f;
            }
            _hitStopRoutine = null;
        }
    }
}
