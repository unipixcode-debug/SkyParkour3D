using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SkyParkour
{
    /// <summary>
    /// Interactive 6-level World Map overlay showing current location, completed levels (replayable),
    /// and locked future levels.
    /// </summary>
    public class WorldMapPanelController : MonoBehaviour
    {
        private static readonly string[] LevelTitles =
        {
            "B1\nGök Parkuru",
            "B2\nUzay Çamuru",
            "B3\nKafes Kurtarma",
            "B4\nKristal Kanyon",
            "B5\nVolkan & Boss",
            "B6\nUzay Kafesi"
        };

        [SerializeField] private Button titleMapButton;
        [SerializeField] private Button hudMapButton;
        [SerializeField] private Button closeMapButton;
        [SerializeField] private GameObject mapModalPanel;
        [SerializeField] private TextMeshProUGUI locationStatusText;
        [SerializeField] private Button[] levelNodeButtons;

        private GameLoop _gameLoop;
        private bool _wasPausedBeforeMap;

        public bool IsOpen => mapModalPanel != null && mapModalPanel.activeSelf;

        public void Wire(
            Button titleBtn,
            Button hudBtn,
            Button closeBtn,
            GameObject modal,
            TextMeshProUGUI statusTxt,
            Button[] nodes)
        {
            titleMapButton = titleBtn;
            hudMapButton = hudBtn;
            closeMapButton = closeBtn;
            mapModalPanel = modal;
            locationStatusText = statusTxt;
            levelNodeButtons = nodes;
        }

        private void Start()
        {
            _gameLoop = FindAnyObjectByType<GameLoop>();
            titleMapButton?.onClick.AddListener(OpenMap);
            hudMapButton?.onClick.AddListener(OpenMap);
            closeMapButton?.onClick.AddListener(CloseMap);

            if (levelNodeButtons != null)
            {
                for (int i = 0; i < levelNodeButtons.Length; i++)
                {
                    if (levelNodeButtons[i] == null) continue;
                    int idx = i;
                    levelNodeButtons[i].onClick.AddListener(() => OnNodeClicked(idx));
                }
            }

            if (mapModalPanel != null) mapModalPanel.SetActive(false);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.mKey.wasPressedThisFrame)
            {
                if (IsOpen) CloseMap();
                else OpenMap();
            }
        }

        public void OpenMap()
        {
            if (mapModalPanel == null) return;
            if (_gameLoop == null) _gameLoop = FindAnyObjectByType<GameLoop>();
            if (_gameLoop != null && _gameLoop.State == RunState.Running)
            {
                _wasPausedBeforeMap = false;
                Time.timeScale = 0f;
            }
            else
            {
                _wasPausedBeforeMap = true;
            }

            mapModalPanel.SetActive(true);
            RefreshMapNodes();
        }

        public void CloseMap()
        {
            if (mapModalPanel == null) return;
            mapModalPanel.SetActive(false);
            if (_gameLoop != null && _gameLoop.State == RunState.Running && !_wasPausedBeforeMap)
            {
                Time.timeScale = 1f;
            }
        }

        public void RefreshMapNodes()
        {
            int activeIdx = SceneManager.GetActiveScene().buildIndex;
            int highest = PlayerProgressBank.HighestUnlockedLevel;

            if (locationStatusText != null)
            {
                string title = activeIdx >= 0 && activeIdx < LevelTitles.Length
                    ? LevelTitles[activeIdx].Replace("\n", " - ")
                    : $"Bölüm {activeIdx + 1}";
                locationStatusText.text = $"ŞU AN BURADASIN: {title}   |   AÇIK BÖLÜM: {Mathf.Min(6, highest + 1)} / 6";
            }

            if (levelNodeButtons == null) return;
            for (int i = 0; i < levelNodeButtons.Length; i++)
            {
                Button btn = levelNodeButtons[i];
                if (btn == null) continue;

                bool unlocked = PlayerProgressBank.IsLevelUnlocked(i);
                bool isCurrent = (i == activeIdx);
                btn.interactable = unlocked;

                Image img = btn.GetComponent<Image>();
                if (img != null)
                {
                    if (isCurrent) img.color = Palette.Accent;
                    else if (unlocked) img.color = Palette.HealthGreen;
                    else img.color = Palette.ShadowTint;
                }

                var txt = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                if (txt != null)
                {
                    string baseName = i < LevelTitles.Length ? LevelTitles[i] : $"B{i + 1}";
                    if (isCurrent) txt.text = baseName + "\n[BURADASIN]";
                    else if (unlocked) txt.text = baseName + "\n[AÇIK]";
                    else txt.text = baseName + "\n[KİLİTLİ]";
                    txt.color = isCurrent ? Palette.SpaceVoid : Palette.UiText;
                }
            }
        }

        private void OnNodeClicked(int buildIndex)
        {
            if (!PlayerProgressBank.IsLevelUnlocked(buildIndex)) return;
            Time.timeScale = 1f;
            PlayerProgressBank.AutoStartNextScene = true;
            if (_gameLoop == null) _gameLoop = FindAnyObjectByType<GameLoop>();
            _gameLoop?.LoadLevelByIndex(buildIndex);
        }
    }
}
