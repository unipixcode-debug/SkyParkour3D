using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SkyParkour
{
    public enum SettingsPanelTab
    {
        Character = 0,
        Settings = 1
    }

    /// <summary>
    /// Interactive modal panel with two tabs: Male/Female Character Selection and Audio/Camera/Quality Settings.
    /// </summary>
    public class SettingsCharacterPanelController : MonoBehaviour
    {
        private static readonly string[] QualityLabels = { "DÜŞÜK", "ORTA", "YÜKSEK" };

        [Header("Entry & Modal")]
        [SerializeField] private Button titleCharacterButton;
        [SerializeField] private Button titleSettingsButton;
        [SerializeField] private Button hudSettingsButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private GameObject modalPanel;

        [Header("Tabs")]
        [SerializeField] private Button tabCharacterButton;
        [SerializeField] private Button tabSettingsButton;
        [SerializeField] private GameObject characterTabSection;
        [SerializeField] private GameObject settingsTabSection;

        [Header("Character Tab")]
        [SerializeField] private Button filterAllButton;
        [SerializeField] private Button filterMaleButton;
        [SerializeField] private Button filterFemaleButton;
        [SerializeField] private TextMeshProUGUI selectedSummaryText;
        [SerializeField] private Button[] characterCardButtons;
        [SerializeField] private TextMeshProUGUI[] characterCardStatusTexts;

        [Header("Settings Tab")]
        [SerializeField] private Slider musicSlider;
        [SerializeField] private TextMeshProUGUI musicValueText;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TextMeshProUGUI sfxValueText;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TextMeshProUGUI sensitivityValueText;
        [SerializeField] private Button invertYButton;
        [SerializeField] private TextMeshProUGUI invertYButtonText;
        [SerializeField] private Button qualityButton;
        [SerializeField] private TextMeshProUGUI qualityButtonText;
        [SerializeField] private Button resetSettingsButton;
        [SerializeField] private TextMeshProUGUI settingsFeedbackText;

        private GameLoop _gameLoop;
        private SynthesizedAudioManager _audioManager;
        private PlayerCharacterAppearance _characterAppearance;
        private bool _wasPausedBeforeOpen;
        private int _genderFilter = -1; // -1: All, 0: Male, 1: Female
        private SettingsPanelTab _activeTab = SettingsPanelTab.Character;

        public bool IsOpen => modalPanel != null && modalPanel.activeSelf;
        public SettingsPanelTab ActiveTab => _activeTab;
        public Button FilterAllButton => filterAllButton;
        public Button FilterMaleButton => filterMaleButton;
        public Button FilterFemaleButton => filterFemaleButton;
        public Button[] CharacterCardButtons => characterCardButtons;
        public Slider MusicSlider => musicSlider;
        public Slider SfxSlider => sfxSlider;
        public Slider SensitivitySlider => sensitivitySlider;
        public Button InvertYButton => invertYButton;
        public Button QualityButton => qualityButton;
        public Button ResetSettingsButton => resetSettingsButton;

        public int VisibleCardCount
        {
            get
            {
                if (characterCardButtons == null) return 0;
                int count = 0;
                for (int i = 0; i < characterCardButtons.Length; i++)
                {
                    if (characterCardButtons[i] != null && characterCardButtons[i].gameObject.activeSelf)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public void Wire(
            Button titleCharBtn,
            Button titleSetBtn,
            Button hudSetBtn,
            Button closeBtn,
            GameObject modal,
            Button tabCharBtn,
            Button tabSetBtn,
            GameObject charSection,
            GameObject setSection,
            Button allBtn,
            Button maleBtn,
            Button femaleBtn,
            TextMeshProUGUI summaryTxt,
            Button[] cardBtns,
            TextMeshProUGUI[] cardStatusTxts,
            Slider mSlider,
            TextMeshProUGUI mValTxt,
            Slider sSlider,
            TextMeshProUGUI sValTxt,
            Slider sensSlider,
            TextMeshProUGUI sensValTxt,
            Button invBtn,
            TextMeshProUGUI invTxt,
            Button qualBtn,
            TextMeshProUGUI qualTxt,
            Button resetBtn,
            TextMeshProUGUI feedbackTxt)
        {
            titleCharacterButton = titleCharBtn;
            titleSettingsButton = titleSetBtn;
            hudSettingsButton = hudSetBtn;
            closeButton = closeBtn;
            modalPanel = modal;
            tabCharacterButton = tabCharBtn;
            tabSettingsButton = tabSetBtn;
            characterTabSection = charSection;
            settingsTabSection = setSection;
            filterAllButton = allBtn;
            filterMaleButton = maleBtn;
            filterFemaleButton = femaleBtn;
            selectedSummaryText = summaryTxt;
            characterCardButtons = cardBtns;
            characterCardStatusTexts = cardStatusTxts;
            musicSlider = mSlider;
            musicValueText = mValTxt;
            sfxSlider = sSlider;
            sfxValueText = sValTxt;
            sensitivitySlider = sensSlider;
            sensitivityValueText = sensValTxt;
            invertYButton = invBtn;
            invertYButtonText = invTxt;
            qualityButton = qualBtn;
            qualityButtonText = qualTxt;
            resetSettingsButton = resetBtn;
            settingsFeedbackText = feedbackTxt;
        }

        private void Start()
        {
            _gameLoop = FindAnyObjectByType<GameLoop>();
            _audioManager = FindAnyObjectByType<SynthesizedAudioManager>();
            _characterAppearance = FindAnyObjectByType<PlayerCharacterAppearance>();

            ApplyQualityLevel(PlayerSettingsBank.QualityLevelIndex);

            titleCharacterButton?.onClick.AddListener(OpenCharacterTab);
            titleSettingsButton?.onClick.AddListener(OpenSettingsTab);
            hudSettingsButton?.onClick.AddListener(OpenSettingsTab);
            closeButton?.onClick.AddListener(ClosePanel);

            tabCharacterButton?.onClick.AddListener(() => SwitchTab(SettingsPanelTab.Character));
            tabSettingsButton?.onClick.AddListener(() => SwitchTab(SettingsPanelTab.Settings));

            filterAllButton?.onClick.AddListener(() => SetGenderFilter(-1));
            filterMaleButton?.onClick.AddListener(() => SetGenderFilter(0));
            filterFemaleButton?.onClick.AddListener(() => SetGenderFilter(1));

            if (characterCardButtons != null)
            {
                for (int i = 0; i < characterCardButtons.Length; i++)
                {
                    if (characterCardButtons[i] == null) continue;
                    int idx = i;
                    characterCardButtons[i].onClick.AddListener(() => OnCharacterCardClicked(idx));
                }
            }

            if (musicSlider != null)
            {
                musicSlider.minValue = 0f;
                musicSlider.maxValue = 1f;
                musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
            }
            if (sfxSlider != null)
            {
                sfxSlider.minValue = 0f;
                sfxSlider.maxValue = 1f;
                sfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);
            }
            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = 0.4f;
                sensitivitySlider.maxValue = 2.0f;
                sensitivitySlider.onValueChanged.AddListener(OnSensitivitySliderChanged);
            }

            invertYButton?.onClick.AddListener(OnInvertYClicked);
            qualityButton?.onClick.AddListener(OnQualityClicked);
            resetSettingsButton?.onClick.AddListener(OnResetSettingsClicked);

            if (modalPanel != null) modalPanel.SetActive(false);
        }

        private void Update()
        {
            if (IsInputFieldFocused()) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.cKey.wasPressedThisFrame)
            {
                if (IsOpen && _activeTab == SettingsPanelTab.Character) ClosePanel();
                else OpenCharacterTab();
            }
            else if (kb.oKey.wasPressedThisFrame)
            {
                if (IsOpen && _activeTab == SettingsPanelTab.Settings) ClosePanel();
                else OpenSettingsTab();
            }
        }

        private static bool IsInputFieldFocused()
        {
            if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null) return false;
            return EventSystem.current.currentSelectedGameObject.GetComponent<TMP_InputField>() != null;
        }

        public void OpenCharacterTab()
        {
            OpenWithTab(SettingsPanelTab.Character);
        }

        public void OpenSettingsTab()
        {
            OpenWithTab(SettingsPanelTab.Settings);
        }

        private void OpenWithTab(SettingsPanelTab tab)
        {
            if (modalPanel == null) return;
            _audioManager?.PlayUiClick();

            if (!IsOpen)
            {
                if (_gameLoop == null) _gameLoop = FindAnyObjectByType<GameLoop>();
                if (_gameLoop != null && _gameLoop.State == RunState.Running)
                {
                    _wasPausedBeforeOpen = false;
                    Time.timeScale = 0f;
                }
                else
                {
                    _wasPausedBeforeOpen = true;
                }
                modalPanel.SetActive(true);
            }

            SwitchTab(tab, playSound: false);
        }

        public void ClosePanel()
        {
            if (modalPanel == null || !modalPanel.activeSelf) return;
            _audioManager?.PlayUiClick();
            modalPanel.SetActive(false);
            if (_gameLoop != null && _gameLoop.State == RunState.Running && !_wasPausedBeforeOpen)
            {
                Time.timeScale = 1f;
            }
        }

        public void SwitchTab(SettingsPanelTab tab, bool playSound = true)
        {
            if (playSound) _audioManager?.PlayUiClick();
            _activeTab = tab;

            bool isChar = tab == SettingsPanelTab.Character;
            if (characterTabSection != null) characterTabSection.SetActive(isChar);
            if (settingsTabSection != null) settingsTabSection.SetActive(!isChar);

            SetButtonBg(tabCharacterButton, isChar ? Palette.TabActiveBg : Palette.TabInactiveBg);
            SetButtonBg(tabSettingsButton, !isChar ? Palette.TabActiveBg : Palette.TabInactiveBg);

            if (isChar) RefreshCharacterTab();
            else RefreshSettingsTab();
        }

        public void SetGenderFilter(int filter)
        {
            _audioManager?.PlayUiClick();
            _genderFilter = filter;
            RefreshCharacterTab();
        }

        private void OnCharacterCardClicked(int index)
        {
            if (index < 0 || index >= PlayerSettingsBank.Presets.Length) return;
            _audioManager?.PlayUiClick();
            PlayerSettingsBank.SelectedCharacter = (CharacterPresetId)index;

            if (_characterAppearance == null)
            {
                _characterAppearance = FindAnyObjectByType<PlayerCharacterAppearance>();
            }
            _characterAppearance?.ApplySelectedCharacter();

            RefreshCharacterTab();
        }

        public void RefreshCharacterTab()
        {
            CharacterPresetId selected = PlayerSettingsBank.SelectedCharacter;
            CharacterPresetInfo selectedInfo = PlayerSettingsBank.GetPreset(selected);
            string genderLabel = selectedInfo.Gender == CharacterGender.Female ? "KADIN" : "ERKEK";

            if (selectedSummaryText != null)
            {
                selectedSummaryText.text = $"SEÇİLİ KARAKTER: {selectedInfo.DisplayName} ({genderLabel} - {selectedInfo.RoleTitle})";
            }

            SetButtonBg(filterAllButton, _genderFilter == -1 ? Palette.TabActiveBg : Palette.TabInactiveBg);
            SetButtonBg(filterMaleButton, _genderFilter == 0 ? Palette.TabActiveBg : Palette.TabInactiveBg);
            SetButtonBg(filterFemaleButton, _genderFilter == 1 ? Palette.TabActiveBg : Palette.TabInactiveBg);

            if (characterCardButtons == null) return;
            for (int i = 0; i < characterCardButtons.Length && i < PlayerSettingsBank.Presets.Length; i++)
            {
                Button card = characterCardButtons[i];
                if (card == null) continue;

                CharacterPresetInfo preset = PlayerSettingsBank.Presets[i];
                bool matchesFilter = _genderFilter == -1 || (int)preset.Gender == _genderFilter;
                card.gameObject.SetActive(matchesFilter);

                bool isSelected = preset.Id == selected;
                SetButtonBg(card, isSelected ? Palette.CardSelectedBg : Palette.CardIdleBg);

                if (characterCardStatusTexts != null && i < characterCardStatusTexts.Length && characterCardStatusTexts[i] != null)
                {
                    characterCardStatusTexts[i].text = isSelected ? "[SEÇİLİ]" : "SEÇ";
                    characterCardStatusTexts[i].color = isSelected ? Palette.Accent : Palette.UiText;
                }
            }
        }

        public void RefreshSettingsTab()
        {
            float m = PlayerSettingsBank.MusicVolume;
            float s = PlayerSettingsBank.SfxVolume;
            float sens = PlayerSettingsBank.CameraSensitivity;
            bool inv = PlayerSettingsBank.InvertCameraY;
            int q = PlayerSettingsBank.QualityLevelIndex;

            if (musicSlider != null) musicSlider.SetValueWithoutNotify(m);
            if (musicValueText != null) musicValueText.text = $"{Mathf.RoundToInt(m * 100f)}%";

            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(s);
            if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(s * 100f)}%";

            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(sens);
            if (sensitivityValueText != null) sensitivityValueText.text = $"{Mathf.RoundToInt(sens * 100f)}%";

            if (invertYButtonText != null) invertYButtonText.text = inv ? "AÇIK" : "KAPALI";
            SetButtonBg(invertYButton, inv ? Palette.HealthGreen : Palette.TabInactiveBg);

            if (qualityButtonText != null)
            {
                int labelIdx = Mathf.Clamp(q, 0, QualityLabels.Length - 1);
                qualityButtonText.text = QualityLabels[labelIdx];
            }
        }

        private void OnMusicSliderChanged(float value)
        {
            PlayerSettingsBank.MusicVolume = value;
            if (_audioManager == null) _audioManager = FindAnyObjectByType<SynthesizedAudioManager>();
            if (_audioManager != null) _audioManager.MusicVolume = value;
            if (musicValueText != null) musicValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        private void OnSfxSliderChanged(float value)
        {
            PlayerSettingsBank.SfxVolume = value;
            if (_audioManager == null) _audioManager = FindAnyObjectByType<SynthesizedAudioManager>();
            if (_audioManager != null) _audioManager.SfxVolume = value;
            if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        private void OnSensitivitySliderChanged(float value)
        {
            PlayerSettingsBank.CameraSensitivity = value;
            if (sensitivityValueText != null) sensitivityValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        private void OnInvertYClicked()
        {
            _audioManager?.PlayUiClick();
            PlayerSettingsBank.InvertCameraY = !PlayerSettingsBank.InvertCameraY;
            RefreshSettingsTab();
        }

        private void OnQualityClicked()
        {
            _audioManager?.PlayUiClick();
            int next = (PlayerSettingsBank.QualityLevelIndex + 1) % QualityLabels.Length;
            PlayerSettingsBank.QualityLevelIndex = next;
            ApplyQualityLevel(next);
            RefreshSettingsTab();
        }

        private void OnResetSettingsClicked()
        {
            _audioManager?.PlayUiClick();
            PlayerSettingsBank.ResetSettingsToDefaults();

            if (_audioManager == null) _audioManager = FindAnyObjectByType<SynthesizedAudioManager>();
            if (_audioManager != null)
            {
                _audioManager.MusicVolume = PlayerSettingsBank.MusicVolume;
                _audioManager.SfxVolume = PlayerSettingsBank.SfxVolume;
            }
            ApplyQualityLevel(PlayerSettingsBank.QualityLevelIndex);
            RefreshSettingsTab();

            if (settingsFeedbackText != null)
            {
                settingsFeedbackText.text = "Ayarlar varsayılana sıfırlandı.";
                settingsFeedbackText.color = Palette.HealthGreen;
            }
        }

        private static void ApplyQualityLevel(int index)
        {
            string[] names = QualitySettings.names;
            if (names == null || names.Length == 0) return;
            int clamped = Mathf.Clamp(index, 0, names.Length - 1);
            QualitySettings.SetQualityLevel(clamped, false);
        }

        private static void SetButtonBg(Button btn, Color color)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null) img.color = color;
        }
    }
}
