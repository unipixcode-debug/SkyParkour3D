using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SkyParkour
{
    /// <summary>
    /// Palette-styled uGUI shell (Title, HUD, Pause/Settings, Ended, Level Progression Selector,
    /// Diamond Wardrobe Shop, Milestone Banner, 0.3s Fade).
    /// </summary>
    public class GameShellUI : MonoBehaviour
    {
        private const int HatCost = 2;
        private const int OutfitCost = 3;
        private const int PantsCost = 2;
        private const int BootsCost = 2;

        [Header("Dependencies")]
        [SerializeField] private GameLoop gameLoop;
        [SerializeField] private SynthesizedAudioManager audioManager;
        [SerializeField] private LiveServicesManager liveManager;
        [SerializeField] private HeroWardrobe heroWardrobe;

        [Header("Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject endedPanel;
        [SerializeField] private GameObject shopPanel;

        [Header("Title Elements")]
        [SerializeField] private TextMeshProUGUI titlePromptText;
        [SerializeField] private Button playButton;

        [Header("HUD Elements")]
        [SerializeField] private TextMeshProUGUI goalText;
        [SerializeField] private TextMeshProUGUI gemCountText;
        [SerializeField] private Image gemFillBar;
        [SerializeField] private Image healthFillBar;
        [SerializeField] private TextMeshProUGUI healthBarText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI livesText;
        [SerializeField] private TextMeshProUGUI coinsText;
        [SerializeField] private TextMeshProUGUI silversText;
        [SerializeField] private TextMeshProUGUI keyStatusText;
        [SerializeField] private TextMeshProUGUI bankDiamondsText;
        [SerializeField] private TextMeshProUGUI flowerStatusText;
        [SerializeField] private TextMeshProUGUI weaponStatusText;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button shopButton;

        [Header("Quit Buttons")]
        [SerializeField] private Button titleQuitButton;
        [SerializeField] private Button pauseQuitButton;
        [SerializeField] private Button endedQuitButton;

        [Header("Level Navigation (Progression-Locked + Backtracking)")]
        [SerializeField] private Button titleLevel2Button;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private int targetOtherLevelIndex = 1;
        [SerializeField] private Button[] titleLevelButtons;
        [SerializeField] private Button[] pauseLevelButtons;

        [Header("Wardrobe Shop Elements")]
        [SerializeField] private TextMeshProUGUI shopDiamondsText;
        [SerializeField] private TextMeshProUGUI shopFeedbackText;
        [SerializeField] private Button shopCloseButton;
        [SerializeField] private Button shopHatButton;
        [SerializeField] private Button shopOutfitButton;
        [SerializeField] private Button shopPantsButton;
        [SerializeField] private Button shopBootsButton;
        [SerializeField] private Button exchangeGemButton;
        [SerializeField] private Button exchangeGoldButton;
        [SerializeField] private Button exchangeSilverButton;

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
        private bool _wasPausedBeforeShop;
        private SettingsCharacterPanelController _settingsCharacterPanel;
        private WorldMapPanelController _worldMapPanel;
        private AdminPanelController _adminPanel;

        public GameObject TitlePanel => titlePanel;
        public GameObject HudPanel => hudPanel;
        public GameObject PausePanel => pausePanel;
        public GameObject EndedPanel => endedPanel;
        public GameObject ShopPanel => shopPanel;
        public Button ShopButton => shopButton;
        public Image GemFillBar => gemFillBar;
        public float CurrentGemFill => gemFillBar != null ? gemFillBar.fillAmount : 0f;
        public Image HealthFillBar => healthFillBar;
        public TextMeshProUGUI HealthBarText => healthBarText;
        public Color CurrentHealthBarColor => healthFillBar != null ? healthFillBar.color : Palette.HealthGreen;
        public TextMeshProUGUI SilversText => silversText;
        public Button TitleQuitButton => titleQuitButton;
        public Button PauseQuitButton => pauseQuitButton;
        public Button EndedQuitButton => endedQuitButton;
        public Button ExchangeGemButton => exchangeGemButton;
        public Button ExchangeGoldButton => exchangeGoldButton;
        public Button ExchangeSilverButton => exchangeSilverButton;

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

        public void WireExpansionUI(
            HeroWardrobe wardrobe,
            TextMeshProUGUI diamondsTxt,
            TextMeshProUGUI flowerTxt,
            TextMeshProUGUI weaponTxt,
            Button[] tLevelBtns,
            Button[] pLevelBtns,
            Button shopBtn,
            GameObject sPanel,
            TextMeshProUGUI sDiamondsTxt,
            TextMeshProUGUI sFeedbackTxt,
            Button sCloseBtn,
            Button sHatBtn,
            Button sOutfitBtn,
            Button sPantsBtn,
            Button sBootsBtn,
            TextMeshProUGUI coinsTxt = null,
            TextMeshProUGUI keyTxt = null,
            Button nextLvlBtn = null)
        {
            heroWardrobe = wardrobe;
            bankDiamondsText = diamondsTxt;
            flowerStatusText = flowerTxt;
            weaponStatusText = weaponTxt;
            titleLevelButtons = tLevelBtns;
            pauseLevelButtons = pLevelBtns;
            shopButton = shopBtn;
            shopPanel = sPanel;
            shopDiamondsText = sDiamondsTxt;
            shopFeedbackText = sFeedbackTxt;
            shopCloseButton = sCloseBtn;
            shopHatButton = sHatBtn;
            shopOutfitButton = sOutfitBtn;
            shopPantsButton = sPantsBtn;
            shopBootsButton = sBootsBtn;
            if (coinsTxt != null) coinsText = coinsTxt;
            if (keyTxt != null) keyStatusText = keyTxt;
            if (nextLvlBtn != null) nextLevelButton = nextLvlBtn;
        }

        public void WireHealthBar(Image fillBar, TextMeshProUGUI labelText, TextMeshProUGUI silversTxt = null)
        {
            if (fillBar != null) healthFillBar = fillBar;
            if (labelText != null) healthBarText = labelText;
            if (silversTxt != null) silversText = silversTxt;
        }

        public void WireQuitButtons(Button titleQuit, Button pauseQuit, Button endedQuit)
        {
            if (titleQuit != null) titleQuitButton = titleQuit;
            if (pauseQuit != null) pauseQuitButton = pauseQuit;
            if (endedQuit != null) endedQuitButton = endedQuit;
        }

        public void WireExchangeButtons(Button gemExBtn, Button goldExBtn, Button silverExBtn)
        {
            if (gemExBtn != null) exchangeGemButton = gemExBtn;
            if (goldExBtn != null) exchangeGoldButton = goldExBtn;
            if (silverExBtn != null) exchangeSilverButton = silverExBtn;
        }

        private void Awake()
        {
            if (gameLoop == null) gameLoop = FindAnyObjectByType<GameLoop>();
            if (audioManager == null) audioManager = FindAnyObjectByType<SynthesizedAudioManager>();
            if (liveManager == null) liveManager = FindAnyObjectByType<LiveServicesManager>();
            if (heroWardrobe == null) heroWardrobe = FindAnyObjectByType<HeroWardrobe>();
            _settingsCharacterPanel = FindAnyObjectByType<SettingsCharacterPanelController>();
            _worldMapPanel = FindAnyObjectByType<WorldMapPanelController>();
            _adminPanel = FindAnyObjectByType<AdminPanelController>();
        }

        private void OnEnable()
        {
            if (gameLoop != null)
            {
                gameLoop.StateChanged += OnStateChanged;
                gameLoop.ProgressChanged += OnProgressChanged;
                gameLoop.LivesChanged += OnLivesChanged;
                gameLoop.HealthChanged += OnHealthChanged;
                gameLoop.CoinsChanged += OnCoinsChanged;
                gameLoop.SilversChanged += OnSilversChanged;
                gameLoop.DiamondsChanged += OnBankDiamondsChanged;
                gameLoop.KeyStatusChanged += OnKeyStatusChanged;
                gameLoop.FlowerStatusChanged += OnFlowerStatusChanged;
                gameLoop.SecretWeaponStatusChanged += OnSecretWeaponStatusChanged;
            }

            playButton?.onClick.AddListener(OnPlayClicked);
            pauseButton?.onClick.AddListener(OnPauseClicked);
            resumeButton?.onClick.AddListener(OnResumeClicked);
            pauseRestartButton?.onClick.AddListener(OnRestartClicked);
            pauseTitleButton?.onClick.AddListener(OnTitleClicked);
            restartButton?.onClick.AddListener(OnRestartClicked);
            titleButton?.onClick.AddListener(OnTitleClicked);
            titleLevel2Button?.onClick.AddListener(OnSwitchLevelClicked);
            nextLevelButton?.onClick.AddListener(OnNextLevelClicked);
            titleQuitButton?.onClick.AddListener(OnQuitClicked);
            pauseQuitButton?.onClick.AddListener(OnQuitClicked);
            endedQuitButton?.onClick.AddListener(OnQuitClicked);

            shopButton?.onClick.AddListener(OpenShop);
            shopCloseButton?.onClick.AddListener(CloseShop);
            shopHatButton?.onClick.AddListener(() => OnBuyWardrobe("hat", HatCost, "Şapka"));
            shopOutfitButton?.onClick.AddListener(() => OnBuyWardrobe("outfit", OutfitCost, "Elbise"));
            shopPantsButton?.onClick.AddListener(() => OnBuyWardrobe("pants", PantsCost, "Pantolon"));
            shopBootsButton?.onClick.AddListener(() => OnBuyWardrobe("boots", BootsCost, "Bot"));
            exchangeGemButton?.onClick.AddListener(OnExchangeGemsClicked);
            exchangeGoldButton?.onClick.AddListener(OnExchangeGoldClicked);
            exchangeSilverButton?.onClick.AddListener(OnExchangeSilverClicked);

            BindLevelButtons(titleLevelButtons);
            BindLevelButtons(pauseLevelButtons);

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

        private void BindLevelButtons(Button[] buttons)
        {
            if (buttons == null) return;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                int levelIndex = i;
                buttons[i].onClick.AddListener(() => OnLevelSelectClicked(levelIndex));
            }
        }

        private void OnDisable()
        {
            if (gameLoop != null)
            {
                gameLoop.StateChanged -= OnStateChanged;
                gameLoop.ProgressChanged -= OnProgressChanged;
                gameLoop.LivesChanged -= OnLivesChanged;
                gameLoop.HealthChanged -= OnHealthChanged;
                gameLoop.CoinsChanged -= OnCoinsChanged;
                gameLoop.SilversChanged -= OnSilversChanged;
                gameLoop.DiamondsChanged -= OnBankDiamondsChanged;
                gameLoop.KeyStatusChanged -= OnKeyStatusChanged;
                gameLoop.FlowerStatusChanged -= OnFlowerStatusChanged;
                gameLoop.SecretWeaponStatusChanged -= OnSecretWeaponStatusChanged;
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
            if (shopPanel != null)
            {
                shopPanel.SetActive(false);
            }

            if (gameLoop != null)
            {
                ApplyStatePanels(gameLoop.State, fade: false);
                UpdateProgressImmediate(gameLoop.GemsCollected, gameLoop.TotalGems);
                OnLivesChanged(gameLoop.Lives, gameLoop.MaxLives);
                OnHealthChanged(gameLoop.CurrentHealth, gameLoop.MaxHealth);
                OnKeyStatusChanged(gameLoop.HasKey);
                OnFlowerStatusChanged(gameLoop.HasFlower);
                OnSecretWeaponStatusChanged(gameLoop.HasSecretWeapon, gameLoop.SecretWeaponName);
            }
            OnCoinsChanged(PlayerProgressBank.TotalCoins);
            OnSilversChanged(PlayerProgressBank.TotalSilvers);
            OnBankDiamondsChanged(PlayerProgressBank.TotalDiamonds);
            RefreshLevelSelectButtons();
            RefreshShopUI();
        }

        private void Update()
        {
            if (gameLoop == null) return;

            if (gameLoop.State == RunState.Ready)
            {
                if (titlePromptText != null)
                {
                    float pulse = 0.5f + 0.5f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 1.6f));
                    Color c = Palette.UiText;
                    titlePromptText.color = new Color(c.r, c.g, c.b, pulse);
                }

                var kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) && !IsAnyModalOverlayOpen())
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
            if (_milestoneRoutine != null) StopCoroutine(_milestoneRoutine);
            _milestoneRoutine = StartCoroutine(MilestoneCoroutine(message));
        }

        private IEnumerator MilestoneCoroutine(string message)
        {
            if (milestoneBannerText != null) milestoneBannerText.text = message;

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
                yield return Ease.Tween(0.35f, t => milestoneBannerRect.localScale = Vector3.one * t, Ease.OutBack, unscaled: true);
                yield return new WaitForSecondsRealtime(1.1f);
                yield return Ease.Tween(0.20f, t => milestoneBannerRect.localScale = Vector3.one * (1f - t), Ease.OutCubic, unscaled: true);
                milestoneBannerRect.localScale = Vector3.zero;
            }
            _milestoneRoutine = null;
        }

        private bool IsAnyModalOverlayOpen()
        {
            if (shopPanel != null && shopPanel.activeSelf) return true;
            if (_settingsCharacterPanel != null && _settingsCharacterPanel.IsOpen) return true;
            if (_worldMapPanel != null && _worldMapPanel.IsOpen) return true;
            if (_adminPanel != null && _adminPanel.IsOpen) return true;
            return false;
        }

        private void OnPlayClicked()
        {
            audioManager?.PlayUiClick();
            if (shopPanel != null) shopPanel.SetActive(false);
            gameLoop?.StartRun();
        }

        private void OnPauseClicked()
        {
            audioManager?.PlayUiClick();
            gameLoop?.TogglePause();
            if (audioManager != null)
            {
                if (musicSlider != null) musicSlider.SetValueWithoutNotify(audioManager.MusicVolume);
                if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(audioManager.SfxVolume);
            }
            RefreshLevelSelectButtons();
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

        private void OnNextLevelClicked()
        {
            audioManager?.PlayUiClick();
            gameLoop?.LoadNextLevel();
        }

        private void OnLevelSelectClicked(int levelIndex)
        {
            audioManager?.PlayUiClick();
            if (!PlayerProgressBank.IsLevelUnlocked(levelIndex))
            {
                TriggerMilestoneMoment($"ÖNCE BÖLÜM {levelIndex} TAMAMLA!");
                return;
            }
            gameLoop?.LoadLevelByIndex(levelIndex);
        }

        public void OpenShop()
        {
            if (shopPanel == null) return;
            audioManager?.PlayUiClick();
            if (gameLoop != null && gameLoop.State == RunState.Running)
            {
                _wasPausedBeforeShop = false;
                Time.timeScale = 0f;
            }
            else
            {
                _wasPausedBeforeShop = true;
            }
            shopPanel.SetActive(true);
            RefreshShopUI();
        }

        public void CloseShop()
        {
            if (shopPanel == null) return;
            audioManager?.PlayUiClick();
            shopPanel.SetActive(false);
            if (gameLoop != null && gameLoop.State == RunState.Running && !_wasPausedBeforeShop)
            {
                Time.timeScale = 1f;
            }
        }

        public void OnBuyWardrobe(string slot, int cost, string label)
        {
            audioManager?.PlayUiClick();
            bool ok = PlayerProgressBank.BuyOrToggleWardrobe(slot, cost, out bool justBought);
            if (!ok)
            {
                if (shopFeedbackText != null)
                {
                    shopFeedbackText.text = $"{label} için {cost} elmas gerekli! (Mevcut: {PlayerProgressBank.TotalDiamonds})";
                    shopFeedbackText.color = Palette.Hazard;
                }
                return;
            }

            if (heroWardrobe == null) heroWardrobe = FindAnyObjectByType<HeroWardrobe>();
            heroWardrobe?.ApplyFromBank();
            gameLoop?.NotifyBankDiamondsChanged();
            RefreshShopUI();

            if (shopFeedbackText != null)
            {
                bool eq = PlayerProgressBank.IsWardrobeEquipped(slot);
                shopFeedbackText.text = justBought ? $"{label} satın alındı & giyildi!" : (eq ? $"{label} giyildi!" : $"{label} çıkarıldı.");
                shopFeedbackText.color = Palette.Accent;
            }
        }

        public void OnExchangeGemsClicked()
        {
            TryCurrencyExchange(
                PlayerProgressBank.TryExchangeGemsForDiamond,
                $"{PlayerProgressBank.GemExchangeCost} Gem",
                PlayerProgressBank.TotalGems);
        }

        public void OnExchangeGoldClicked()
        {
            TryCurrencyExchange(
                PlayerProgressBank.TryExchangeGoldForDiamond,
                $"{PlayerProgressBank.GoldExchangeCost} Altın",
                PlayerProgressBank.TotalCoins);
        }

        public void OnExchangeSilverClicked()
        {
            TryCurrencyExchange(
                PlayerProgressBank.TryExchangeSilverForDiamond,
                $"{PlayerProgressBank.SilverExchangeCost} Gümüş",
                PlayerProgressBank.TotalSilvers);
        }

        private void TryCurrencyExchange(System.Func<bool> exchanger, string requirementLabel, int currentAmount)
        {
            audioManager?.PlayUiClick();
            bool ok = exchanger();
            if (!ok)
            {
                if (shopFeedbackText != null)
                {
                    shopFeedbackText.text = $"Takas için {requirementLabel} gerekli! (Mevcut: {currentAmount})";
                    shopFeedbackText.color = Palette.Hazard;
                }
                RefreshShopUI();
                return;
            }

            gameLoop?.NotifyBankCurrenciesChanged();
            RefreshShopUI();
            if (shopFeedbackText != null)
            {
                shopFeedbackText.text = $"{requirementLabel} takas edildi -> +1 ELMAS!";
                shopFeedbackText.color = Palette.Accent;
            }
        }

        public void OnQuitClicked()
        {
            audioManager?.PlayUiClick();
#if UNITY_WEBGL && !UNITY_EDITOR
            TriggerMilestoneMoment("ÇIKMAK İÇİN TARAYICI SEKMESİNİ KAPAT!");
#endif
            gameLoop?.QuitGame();
        }

        public void RefreshShopUI()
        {
            int bankDiamonds = PlayerProgressBank.TotalDiamonds;
            int bankGems = PlayerProgressBank.TotalGems;
            int bankCoins = PlayerProgressBank.TotalCoins;
            int bankSilvers = PlayerProgressBank.TotalSilvers;
            bool unlocked = bankDiamonds >= 1 || bankGems >= 1 || bankCoins >= 1 || bankSilvers >= 1 || PlayerProgressBank.HasAnyWardrobeItem();

            if (shopButton != null)
            {
                shopButton.gameObject.SetActive(unlocked);
            }
            if (shopDiamondsText != null)
            {
                shopDiamondsText.text = $"ELMAS: {bankDiamonds}  |  GEM: {bankGems}  |  ALTIN: {bankCoins}  |  GÜMÜŞ: {bankSilvers}";
            }

            UpdateShopButtonText(shopHatButton, "hat", "ŞAPKA", HatCost);
            UpdateShopButtonText(shopOutfitButton, "outfit", "ELBİSE", OutfitCost);
            UpdateShopButtonText(shopPantsButton, "pants", "PANTOLON", PantsCost);
            UpdateShopButtonText(shopBootsButton, "boots", "BOT", BootsCost);

            SetButtonLabel(exchangeGemButton, $"{PlayerProgressBank.GemExchangeCost} GEM → 1 ELMAS ({bankGems})");
            SetButtonLabel(exchangeGoldButton, $"{PlayerProgressBank.GoldExchangeCost} ALTIN → 1 ELMAS ({bankCoins})");
            SetButtonLabel(exchangeSilverButton, $"{PlayerProgressBank.SilverExchangeCost} GÜMÜŞ → 1 ELMAS ({bankSilvers})");
        }

        private static void SetButtonLabel(Button btn, string label)
        {
            if (btn == null) return;
            var txt = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (txt != null)
            {
                txt.text = label;
            }
        }

        private static void UpdateShopButtonText(Button btn, string slot, string title, int cost)
        {
            if (btn == null) return;
            var txt = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (txt == null) return;

            if (!PlayerProgressBank.IsWardrobeOwned(slot))
            {
                txt.text = $"{title} ({cost} ELMAS)";
            }
            else if (PlayerProgressBank.IsWardrobeEquipped(slot))
            {
                txt.text = $"{title}: GİYİLİ";
            }
            else
            {
                txt.text = $"{title}: ÇIKARILDI";
            }
        }

        public void RefreshLevelSelectButtons()
        {
            RefreshButtonArray(titleLevelButtons);
            RefreshButtonArray(pauseLevelButtons);

            if (titleLevel2Button != null)
            {
                bool ok = PlayerProgressBank.IsLevelUnlocked(targetOtherLevelIndex);
                titleLevel2Button.interactable = ok;
            }
        }

        private static void RefreshButtonArray(Button[] buttons)
        {
            if (buttons == null) return;
            int activeIdx = SceneManager.GetActiveScene().buildIndex;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                bool unlocked = PlayerProgressBank.IsLevelUnlocked(i);
                buttons[i].interactable = unlocked;
                var txt = buttons[i].GetComponentInChildren<TextMeshProUGUI>(true);
                if (txt != null)
                {
                    if (!unlocked) txt.text = $"B{i + 1} KİLİT";
                    else if (i == activeIdx) txt.text = $"B{i + 1} (AKTİF)";
                    else txt.text = $"BÖLÜM {i + 1}";
                }
            }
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

            if (shopPanel != null && state != RunState.Running && state != RunState.Paused)
            {
                shopPanel.SetActive(false);
            }

            if (state == RunState.Ready || state == RunState.Paused)
            {
                RefreshLevelSelectButtons();
            }

            if (state == RunState.Won || state == RunState.Lost)
            {
                if (endedTitleText != null)
                {
                    endedTitleText.text = state == RunState.Won ? "BÖLÜM TAMAMLANDI!" : "BAŞARISIZ OLDU";
                    endedTitleText.color = state == RunState.Won ? Palette.Accent : Palette.Hazard;
                }
                if (nextLevelButton != null)
                {
                    int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
                    bool canAdvance = state == RunState.Won
                        && nextIndex < SceneManager.sceneCountInBuildSettings
                        && PlayerProgressBank.IsLevelUnlocked(nextIndex);
                    nextLevelButton.gameObject.SetActive(canAdvance);
                }
                UpdateEndedStatsText();
            }

            RefreshShopUI();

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

        private void OnProgressChanged(int collected, int total) => UpdateProgressImmediate(collected, total);

        private void UpdateProgressImmediate(int collected, int total)
        {
            if (gemCountText != null)
            {
                gemCountText.text = $"GEMS {collected} / {total}";
            }

            if (gemFillBar != null)
            {
                float target = total > 0 ? Mathf.Clamp01((float)collected / total) : 0f;
                if (_gemBarRoutine != null) StopCoroutine(_gemBarRoutine);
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
                if (gemFillBar != null) gemFillBar.fillAmount = _displayedGemFill;
            }, Ease.OutCubic, unscaled: true);
            _gemBarRoutine = null;
        }

        private void OnLivesChanged(int lives, int maxLives)
        {
            if (livesText != null) livesText.text = $"CAN {lives} / {maxLives}";
            if (gameLoop != null) OnHealthChanged(gameLoop.CurrentHealth, gameLoop.MaxHealth);
        }

        private void OnHealthChanged(int current, int max)
        {
            int pctInt = max > 0 ? Mathf.RoundToInt(100f * current / max) : 0;
            Color barColor = pctInt <= 10 ? Palette.HealthRed : (pctInt <= 20 ? Palette.HealthYellow : Palette.HealthGreen);

            if (healthFillBar != null)
            {
                healthFillBar.fillAmount = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
                healthFillBar.color = barColor;
            }

            if (healthBarText != null)
            {
                int lives = gameLoop != null ? gameLoop.Lives : 0;
                int maxLives = gameLoop != null ? gameLoop.MaxLives : 0;
                healthBarText.text = $"SAĞLIK %{pctInt}  |  CAN {lives}/{maxLives}";
            }
        }

        private void OnCoinsChanged(int bankCoins)
        {
            if (coinsText != null) coinsText.text = $"ALTIN {bankCoins}";
            RefreshShopUI();
        }

        private void OnSilversChanged(int bankSilvers)
        {
            if (silversText != null) silversText.text = $"GÜMÜŞ {bankSilvers}";
            RefreshShopUI();
        }

        private void OnBankDiamondsChanged(int bankDiamonds)
        {
            if (bankDiamondsText != null)
            {
                bankDiamondsText.text = $"ELMAS {bankDiamonds}";
            }
            RefreshShopUI();
        }

        private void OnKeyStatusChanged(bool hasKey)
        {
            if (keyStatusText != null)
            {
                keyStatusText.text = hasKey ? "ANAHTAR: VAR" : "ANAHTAR: YOK";
                keyStatusText.color = hasKey ? Palette.KeyGold : Palette.UiText;
            }
        }

        private void OnFlowerStatusChanged(bool hasFlower)
        {
            if (flowerStatusText != null)
            {
                flowerStatusText.text = hasFlower ? "ÇİÇEK: VAR" : "ÇİÇEK: YOK";
                flowerStatusText.color = hasFlower ? Palette.FlowerRose : Palette.UiText;
            }
        }

        private void OnSecretWeaponStatusChanged(bool hasSecret, string weaponName)
        {
            if (weaponStatusText != null)
            {
                weaponStatusText.text = $"SİLAH: {weaponName}";
                weaponStatusText.color = hasSecret ? Palette.KeyGold : Palette.SwordSteel;
            }
        }

        private void UpdateEndedStatsText()
        {
            if (endedStatsText == null || gameLoop == null) return;
            string rank = liveManager != null ? liveManager.RankDisplay : "Rank: offline";
            string best = gameLoop.BestTime > 0f ? $"{gameLoop.BestTime:0.0}s" : "--";
            string bonus = (gameLoop.State == RunState.Won && gameLoop.LastWinAddedBonusLife)
                ? "\n+1 BONUS CAN EKLENDİ!"
                : string.Empty;
            endedStatsText.text =
                $"Süre: {gameLoop.ElapsedTime:0.0}s   |   En İyi: {best}\n" +
                $"Gem: {gameLoop.GemsCollected} / {gameLoop.TotalGems}   |   Elmas Bankası: {PlayerProgressBank.TotalDiamonds}   |   {rank}{bonus}";
        }
    }
}
