using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SkyParkour
{
    /// <summary>
    /// Palette-styled uGUI shell (Title, HUD, Pause/Settings, Ended, Milestone Banner, 0.3s Fade).
    /// </summary>
    public class GameShellUI : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private GameLoop gameLoop;
        [SerializeField] private SynthesizedAudioManager audioManager;
        [SerializeField] private LiveServicesManager liveManager;

        [Header("Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject endedPanel;

        [Header("Title Elements")]
        [SerializeField] private TextMeshProUGUI titlePromptText;
        [SerializeField] private Button playButton;

        [Header("HUD Elements")]
        [SerializeField] private TextMeshProUGUI goalText;
        [SerializeField] private TextMeshProUGUI gemCountText;
        [SerializeField] private Image gemFillBar;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI livesText;
        [SerializeField] private TextMeshProUGUI coinsText;
        [SerializeField] private TextMeshProUGUI keyStatusText;
        [SerializeField] private Button pauseButton;

        [Header("Level Navigation")]
        [SerializeField] private Button titleLevel2Button;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private int targetOtherLevelIndex = 1;

        [Header("Pause / Settings Elements")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseTitleButton;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;

        [Header("Ended Elements")]
        [SerializeField] private TextMeshProUGUI endedTitleText;
        [SerializeField] private TextMeshProUGUI endedStatsText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button titleButton;

        [Header("Milestone & Fade Overlays")]
        [SerializeField] private Image milestoneFlashImage;
        [SerializeField] private RectTransform milestoneBannerRect;
        [SerializeField] private TextMeshProUGUI milestoneBannerText;
        [SerializeField] private Image fadeOverlayImage;

        private Coroutine _gemBarRoutine;
        private Coroutine _milestoneRoutine;
        private Coroutine _fadeRoutine;
        private float _displayedGemFill;

        public GameObject TitlePanel => titlePanel;
        public GameObject HudPanel => hudPanel;
        public GameObject PausePanel => pausePanel;
        public GameObject EndedPanel => endedPanel;
        public Image GemFillBar => gemFillBar;
        public float CurrentGemFill => gemFillBar != null ? gemFillBar.fillAmount : 0f;

        public void WireReferences(
            GameLoop loop,
            SynthesizedAudioManager audio,
            LiveServicesManager live,
            GameObject title,
            GameObject hud,
            GameObject pause,
            GameObject ended,
            TextMeshProUGUI promptTxt,
            Button playBtn,
            TextMeshProUGUI goalTxt,
            TextMeshProUGUI gemTxt,
            Image gemBar,
            TextMeshProUGUI timerTxt,
            TextMeshProUGUI livesTxt,
            Button pauseBtn,
            Button resumeBtn,
            Button pauseRestartBtn,
            Button pauseTitleBtn,
            Slider mSlider,
            Slider sSlider,
            TextMeshProUGUI endTitleTxt,
            TextMeshProUGUI endStatsTxt,
            Button restartBtn,
            Button titleBtn,
            Image flashImg,
            RectTransform bannerRect,
            TextMeshProUGUI bannerTxt,
            Image fadeImg)
        {
            gameLoop = loop;
            audioManager = audio;
            liveManager = live;
            titlePanel = title;
            hudPanel = hud;
            pausePanel = pause;
            endedPanel = ended;
            titlePromptText = promptTxt;
            playButton = playBtn;
            goalText = goalTxt;
            gemCountText = gemTxt;
            gemFillBar = gemBar;
            timerText = timerTxt;
            livesText = livesTxt;
            pauseButton = pauseBtn;
            resumeButton = resumeBtn;
            pauseRestartButton = pauseRestartBtn;
            pauseTitleButton = pauseTitleBtn;
            musicSlider = mSlider;
            sfxSlider = sSlider;
            endedTitleText = endTitleTxt;
            endedStatsText = endStatsTxt;
            restartButton = restartBtn;
            titleButton = titleBtn;
            milestoneFlashImage = flashImg;
            milestoneBannerRect = bannerRect;
            milestoneBannerText = bannerTxt;
            fadeOverlayImage = fadeImg;
        }

        private void Awake()
        {
            if (gameLoop == null) gameLoop = FindAnyObjectByType<GameLoop>();
            if (audioManager == null) audioManager = FindAnyObjectByType<SynthesizedAudioManager>();
            if (liveManager == null) liveManager = FindAnyObjectByType<LiveServicesManager>();
        }

        private void OnEnable()
        {
            if (gameLoop != null)
            {
                gameLoop.StateChanged += OnStateChanged;
                gameLoop.ProgressChanged += OnProgressChanged;
                gameLoop.LivesChanged += OnLivesChanged;
                gameLoop.CoinsChanged += OnCoinsChanged;
                gameLoop.KeyStatusChanged += OnKeyStatusChanged;
            }

            playButton?.onClick.AddListener(OnPlayClicked);
            pauseButton?.onClick.AddListener(OnPauseClicked);
            resumeButton?.onClick.AddListener(OnResumeClicked);
            pauseRestartButton?.onClick.AddListener(OnRestartClicked);
            pauseTitleButton?.onClick.AddListener(OnTitleClicked);
            restartButton?.onClick.AddListener(OnRestartClicked);
            titleButton?.onClick.AddListener(OnTitleClicked);
            titleLevel2Button?.onClick.AddListener(OnSwitchLevelClicked);
            nextLevelButton?.onClick.AddListener(OnSwitchLevelClicked);

            if (musicSlider != null && audioManager != null)
            {
                musicSlider.value = audioManager.MusicVolume;
                musicSlider.onValueChanged.AddListener(v => audioManager.MusicVolume = v);
            }
            if (sfxSlider != null && audioManager != null)
            {
                sfxSlider.value = audioManager.SfxVolume;
                sfxSlider.onValueChanged.AddListener(v => audioManager.SfxVolume = v);
            }
        }

        private void OnDisable()
        {
            if (gameLoop != null)
            {
                gameLoop.StateChanged -= OnStateChanged;
                gameLoop.ProgressChanged -= OnProgressChanged;
                gameLoop.LivesChanged -= OnLivesChanged;
                gameLoop.CoinsChanged -= OnCoinsChanged;
                gameLoop.KeyStatusChanged -= OnKeyStatusChanged;
            }
        }

        private void Start()
        {
            if (milestoneBannerRect != null)
            {
                milestoneBannerRect.localScale = Vector3.zero;
            }
            if (milestoneFlashImage != null)
            {
                Color c = Palette.Accent;
                milestoneFlashImage.color = new Color(c.r, c.g, c.b, 0f);
            }
            if (gemFillBar != null)
            {
                gemFillBar.fillAmount = 0f;
                _displayedGemFill = 0f;
            }

            if (gameLoop != null)
            {
                ApplyStatePanels(gameLoop.State, fade: false);
                UpdateProgressImmediate(gameLoop.GemsCollected, gameLoop.TotalGems);
                OnLivesChanged(gameLoop.Lives, gameLoop.MaxLives);
                OnCoinsChanged(gameLoop.CoinsCollected);
                OnKeyStatusChanged(gameLoop.HasKey);
            }
        }

        private void Update()
        {
            if (gameLoop == null)
            {
                return;
            }

            if (gameLoop.State == RunState.Ready)
            {
                if (titlePromptText != null)
                {
                    float pulse = 0.5f + 0.5f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 1.6f));
                    Color c = Palette.UiText;
                    titlePromptText.color = new Color(c.r, c.g, c.b, pulse);
                }

                var kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                {
                    OnPlayClicked();
                }
            }
            else if (gameLoop.State == RunState.Running)
            {
                if (timerText != null)
                {
                    int sec = Mathf.CeilToInt(gameLoop.TimeRemaining);
                    int mins = sec / 60;
                    int rem = sec % 60;
                    timerText.text = $"{mins:00}:{rem:00}";
                }
            }
            else if ((gameLoop.State == RunState.Won || gameLoop.State == RunState.Lost) && endedStatsText != null && liveManager != null)
            {
                UpdateEndedStatsText();
            }
        }

        public void TriggerMilestoneMoment(string message)
        {
            if (_milestoneRoutine != null)
            {
                StopCoroutine(_milestoneRoutine);
            }
            _milestoneRoutine = StartCoroutine(MilestoneCoroutine(message));
        }

        private IEnumerator MilestoneCoroutine(string message)
        {
            if (milestoneBannerText != null)
            {
                milestoneBannerText.text = message;
            }

            if (milestoneFlashImage != null)
            {
                Color accent = Palette.Accent;
                StartCoroutine(Ease.Tween(0.10f, t =>
                {
                    float a = Mathf.Lerp(0.55f, 0f, t);
                    milestoneFlashImage.color = new Color(accent.r, accent.g, accent.b, a);
                }, Ease.OutCubic, unscaled: true));
            }

            yield return new WaitForSecondsRealtime(0.05f);

            if (milestoneBannerRect != null)
            {
                yield return Ease.Tween(0.35f, t =>
                {
                    milestoneBannerRect.localScale = Vector3.one * t;
                }, Ease.OutBack, unscaled: true);

                yield return new WaitForSecondsRealtime(1.1f);

                yield return Ease.Tween(0.20f, t =>
                {
                    milestoneBannerRect.localScale = Vector3.one * (1f - t);
                }, Ease.OutCubic, unscaled: true);
                milestoneBannerRect.localScale = Vector3.zero;
            }

            _milestoneRoutine = null;
        }

        private void OnPlayClicked()
        {
            audioManager?.PlayUiClick();
            gameLoop?.StartRun();
        }

        private void OnPauseClicked()
        {
            audioManager?.PlayUiClick();
            gameLoop?.TogglePause();
        }

        private void OnResumeClicked()
        {
            audioManager?.PlayUiClick();
            gameLoop?.SetPaused(false);
        }

        private void OnRestartClicked()
        {
            audioManager?.PlayUiClick();
            gameLoop?.RestartRun();
        }

        private void OnTitleClicked()
        {
            audioManager?.PlayUiClick();
            gameLoop?.ReturnToTitle();
        }

        private void OnSwitchLevelClicked()
        {
            audioManager?.PlayUiClick();
            gameLoop?.LoadLevelByIndex(targetOtherLevelIndex);
        }

        private void OnStateChanged(RunState state)
        {
            ApplyStatePanels(state, fade: true);
        }

        private void ApplyStatePanels(RunState state, bool fade)
        {
            if (titlePanel != null) titlePanel.SetActive(state == RunState.Ready);
            if (hudPanel != null) hudPanel.SetActive(state == RunState.Running);
            if (pausePanel != null) pausePanel.SetActive(state == RunState.Paused);
            if (endedPanel != null) endedPanel.SetActive(state == RunState.Won || state == RunState.Lost);

            if (state == RunState.Won || state == RunState.Lost)
            {
                if (endedTitleText != null)
                {
                    endedTitleText.text = state == RunState.Won ? "COURSE COMPLETE!" : "RUN FAILED";
                    endedTitleText.color = state == RunState.Won ? Palette.Accent : Palette.Hazard;
                }
                UpdateEndedStatsText();
            }

            if (fade && fadeOverlayImage != null)
            {
                if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
                _fadeRoutine = StartCoroutine(FadeTransitionCoroutine());
            }
        }

        private IEnumerator FadeTransitionCoroutine()
        {
            Color bg = Palette.ShadowTint;
            yield return Ease.Tween(0.30f, t =>
            {
                if (fadeOverlayImage != null)
                {
                    fadeOverlayImage.color = new Color(bg.r, bg.g, bg.b, Mathf.Lerp(0.45f, 0f, t));
                }
            }, Ease.OutCubic, unscaled: true);
            _fadeRoutine = null;
        }

        private void OnProgressChanged(int collected, int total)
        {
            UpdateProgressImmediate(collected, total);
        }

        private void UpdateProgressImmediate(int collected, int total)
        {
            if (gemCountText != null)
            {
                gemCountText.text = $"GEMS {collected} / {total}";
            }

            if (gemFillBar != null)
            {
                float target = total > 0 ? Mathf.Clamp01((float)collected / total) : 0f;
                if (_gemBarRoutine != null)
                {
                    StopCoroutine(_gemBarRoutine);
                }
                if (gameObject.activeInHierarchy)
                {
                    _gemBarRoutine = StartCoroutine(TweenGemBarCoroutine(_displayedGemFill, target));
                }
                else
                {
                    _displayedGemFill = target;
                    gemFillBar.fillAmount = target;
                }
            }
        }

        private IEnumerator TweenGemBarCoroutine(float from, float to)
        {
            yield return Ease.Tween(0.30f, t =>
            {
                _displayedGemFill = Mathf.Lerp(from, to, t);
                if (gemFillBar != null)
                {
                    gemFillBar.fillAmount = _displayedGemFill;
                }
            }, Ease.OutCubic, unscaled: true);
            _gemBarRoutine = null;
        }

        private void OnLivesChanged(int lives, int maxLives)
        {
            if (livesText != null)
            {
                livesText.text = $"HEARTS {lives} / {maxLives}";
            }
        }

        private void OnCoinsChanged(int coins)
        {
            if (coinsText != null)
            {
                coinsText.text = $"ALTIN {coins}";
            }
        }

        private void OnKeyStatusChanged(bool hasKey)
        {
            if (keyStatusText != null)
            {
                keyStatusText.text = hasKey ? "ANAHTAR: VAR" : "ANAHTAR: YOK";
                keyStatusText.color = hasKey ? Palette.KeyGold : Palette.UiText;
            }
        }

        private void UpdateEndedStatsText()
        {
            if (endedStatsText == null || gameLoop == null)
            {
                return;
            }

            string rank = liveManager != null ? liveManager.RankDisplay : "Rank: offline";
            string best = gameLoop.BestTime > 0f ? $"{gameLoop.BestTime:0.0}s" : "--";
            endedStatsText.text =
                $"Time: {gameLoop.ElapsedTime:0.0}s   |   Best: {best}\n" +
                $"Gems: {gameLoop.GemsCollected} / {gameLoop.TotalGems}   |   {rank}";
        }
    }
}
