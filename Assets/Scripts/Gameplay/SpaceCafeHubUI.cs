using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SkyParkour
{
    /// <summary>
    /// Level 6 Space Station Virtual Cafe social hub: real-time chat log with quick-chat phrases,
    /// basic profanity/spam filter, mute/block toggle, and Alliance (İttifak) invite & badge panel.
    /// </summary>
    public class SpaceCafeHubUI : MonoBehaviour
    {
        private const string AllianceKey = "SkyParkour_AllianceName";

        private static readonly string[] BlockedWords = { "aptal", "salak", "küfür", "spam", "idiot", "stupid" };

        [SerializeField] private GameObject cafePanel;
        [SerializeField] private TextMeshProUGUI chatLogText;
        [SerializeField] private TMP_InputField chatInputField;
        [SerializeField] private Button sendButton;
        [SerializeField] private Button quickHelpButton;
        [SerializeField] private Button quickAllianceButton;
        [SerializeField] private Button quickClearedButton;
        [SerializeField] private Button allianceToggleButton;
        [SerializeField] private Button muteToggleButton;
        [SerializeField] private TextMeshProUGUI allianceStatusText;
        [SerializeField] private float cafeZoneMinZ = 76f;

        private readonly List<string> _messages = new List<string>();
        private ParkourPlayerController _player;
        private GameLoop _gameLoop;
        private float _lastSendTime = -5f;
        private bool _chatMuted;
        private bool _enteredCafe;

        public bool IsCafePanelVisible => cafePanel != null && cafePanel.activeSelf;
        public string ActiveAlliance => PlayerPrefs.GetString(AllianceKey, string.Empty);

        public void Wire(
            GameObject panel,
            TextMeshProUGUI logTxt,
            TMP_InputField input,
            Button sendBtn,
            Button qHelp,
            Button qAlliance,
            Button qCleared,
            Button allianceBtn,
            Button muteBtn,
            TextMeshProUGUI allianceTxt)
        {
            cafePanel = panel;
            chatLogText = logTxt;
            chatInputField = input;
            sendButton = sendBtn;
            quickHelpButton = qHelp;
            quickAllianceButton = qAlliance;
            quickClearedButton = qCleared;
            allianceToggleButton = allianceBtn;
            muteToggleButton = muteBtn;
            allianceStatusText = allianceTxt;
        }

        private void Start()
        {
            _player = FindAnyObjectByType<ParkourPlayerController>();
            _gameLoop = FindAnyObjectByType<GameLoop>();

            sendButton?.onClick.AddListener(OnSendClicked);
            quickHelpButton?.onClick.AddListener(() => SendChatMessage("Yardım lazım!"));
            quickAllianceButton?.onClick.AddListener(() => SendChatMessage("İttifak kuralım mı?"));
            quickClearedButton?.onClick.AddListener(() => SendChatMessage("5. bölümü geçtim!"));
            allianceToggleButton?.onClick.AddListener(OnToggleAllianceClicked);
            muteToggleButton?.onClick.AddListener(OnToggleMuteClicked);

            _messages.Add("[SİSTEM] Uzay Üssü Sanal Kafe'ye hoş geldiniz!");
            _messages.Add("[NOVA_06] 5. bölümdeki dev boss çok iyiydi, ittifak kuralım mı?");
            _messages.Add("[STAR_TR] Hoş geldin! İttifak rozetini açıp katılabilirsin.");
            RefreshUI();

            if (cafePanel != null) cafePanel.SetActive(false);
        }

        private void Update()
        {
            if (_player == null) _player = FindAnyObjectByType<ParkourPlayerController>();
            if (_gameLoop == null) _gameLoop = FindAnyObjectByType<GameLoop>();
            if (_player == null || _gameLoop == null || _gameLoop.State != RunState.Running) return;

            bool inCafe = _player.transform.position.z >= cafeZoneMinZ;
            if (inCafe && !_enteredCafe)
            {
                _enteredCafe = true;
                FindAnyObjectByType<GameShellUI>()?.TriggerMilestoneMoment("UZAY ÜSSÜ SANAL KAFE'YE HOŞ GELDİN!");
            }
            if (cafePanel != null && cafePanel.activeSelf != inCafe)
            {
                cafePanel.SetActive(inCafe);
            }
        }

        public void OnSendClicked()
        {
            if (chatInputField == null) return;
            string raw = chatInputField.text;
            chatInputField.text = string.Empty;
            SendChatMessage(raw);
        }

        public void SendChatMessage(string raw)
        {
            if (_chatMuted)
            {
                AddLine("[SİSTEM] Sohbet sessize alındı.");
                return;
            }
            if (string.IsNullOrWhiteSpace(raw)) return;
            if (Time.unscaledTime - _lastSendTime < 0.8f)
            {
                AddLine("[SİSTEM] Çok hızlı mesaj gönderiyorsunuz (spam koruması).");
                return;
            }

            _lastSendTime = Time.unscaledTime;
            string clean = SanitizeMessage(raw.Trim());
            string tag = string.IsNullOrEmpty(ActiveAlliance) ? "[SEN]" : $"[{ActiveAlliance} | SEN]";
            AddLine($"{tag} {clean}");
        }

        public void OnToggleAllianceClicked()
        {
            if (string.IsNullOrEmpty(ActiveAlliance))
            {
                PlayerPrefs.SetString(AllianceKey, "SKY-ELİT");
                PlayerPrefs.Save();
                AddLine("[İTTİFAK] 'SKY-ELİT' ittifakına katıldınız! Ortak rozet aktif.");
            }
            else
            {
                PlayerPrefs.DeleteKey(AllianceKey);
                PlayerPrefs.Save();
                AddLine("[İTTİFAK] İttifaktan ayrıldınız.");
            }
            RefreshUI();
        }

        public void OnToggleMuteClicked()
        {
            _chatMuted = !_chatMuted;
            AddLine(_chatMuted ? "[SİSTEM] Sohbet sessize alındı." : "[SİSTEM] Sohbet tekrar açıldı.");
            RefreshUI();
        }

        private string SanitizeMessage(string msg)
        {
            if (msg.Length > 90) msg = msg.Substring(0, 90);
            string lower = msg.ToLowerInvariant();
            for (int i = 0; i < BlockedWords.Length; i++)
            {
                if (lower.Contains(BlockedWords[i]))
                {
                    msg = msg.Replace(BlockedWords[i], "***");
                    lower = msg.ToLowerInvariant();
                }
            }
            return msg;
        }

        private void AddLine(string line)
        {
            _messages.Add(line);
            while (_messages.Count > 7) _messages.RemoveAt(0);
            RefreshUI();
        }

        private void RefreshUI()
        {
            if (chatLogText != null)
            {
                chatLogText.text = string.Join("\n", _messages);
            }
            if (allianceStatusText != null)
            {
                string al = ActiveAlliance;
                allianceStatusText.text = string.IsNullOrEmpty(al)
                    ? "İTTİFAK: YOK"
                    : $"İTTİFAK: {al} (AKTİF)";
                allianceStatusText.color = string.IsNullOrEmpty(al) ? Palette.UiText : Palette.Accent;
            }
        }
    }
}
