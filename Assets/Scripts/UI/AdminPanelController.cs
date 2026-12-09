using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SkyParkour
{
    /// <summary>
    /// Admin Panel protected by the 'Unipixcode' access code to inspect and search registered users.
    /// </summary>
    public class AdminPanelController : MonoBehaviour
    {
        private const string AdminAccessCode = "Unipixcode";

        [Header("Buttons & Panels")]
        [SerializeField] private Button openAdminButton;
        [SerializeField] private GameObject adminModalPanel;
        [SerializeField] private GameObject loginSection;
        [SerializeField] private GameObject dashboardSection;

        [Header("Login Controls")]
        [SerializeField] private TMP_InputField codeInputField;
        [SerializeField] private Button loginSubmitButton;
        [SerializeField] private TextMeshProUGUI loginFeedbackText;

        [Header("Dashboard Controls")]
        [SerializeField] private TMP_InputField searchInputField;
        [SerializeField] private Button searchButton;
        [SerializeField] private Button refreshButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TextMeshProUGUI statsText;
        [SerializeField] private TextMeshProUGUI usersListText;

        private bool _isUnlocked;

        public bool IsOpen => adminModalPanel != null && adminModalPanel.activeSelf;
        public bool IsUnlocked => _isUnlocked;
        public string CurrentUsersDisplay => usersListText != null ? usersListText.text : string.Empty;

        public void Wire(
            Button openBtn,
            GameObject modal,
            GameObject loginSec,
            GameObject dashSec,
            TMP_InputField codeInput,
            Button loginBtn,
            TextMeshProUGUI feedbackTxt,
            TMP_InputField searchInput,
            Button searchBtn,
            Button refreshBtn,
            Button closeBtn,
            TextMeshProUGUI statsTxt,
            TextMeshProUGUI listTxt)
        {
            openAdminButton = openBtn;
            adminModalPanel = modal;
            loginSection = loginSec;
            dashboardSection = dashSec;
            codeInputField = codeInput;
            loginSubmitButton = loginBtn;
            loginFeedbackText = feedbackTxt;
            searchInputField = searchInput;
            searchButton = searchBtn;
            refreshButton = refreshBtn;
            closeButton = closeBtn;
            statsText = statsTxt;
            usersListText = listTxt;
        }

        private void Start()
        {
            RegisteredUsersRegistry.EnsureLocalPlayerRegistered();

            openAdminButton?.onClick.AddListener(OpenPanel);
            loginSubmitButton?.onClick.AddListener(OnSubmitCodeClicked);
            searchButton?.onClick.AddListener(RefreshUsersList);
            refreshButton?.onClick.AddListener(RefreshUsersList);
            closeButton?.onClick.AddListener(ClosePanel);
            if (searchInputField != null)
            {
                searchInputField.onValueChanged.AddListener(_ => RefreshUsersList());
            }

            if (adminModalPanel != null) adminModalPanel.SetActive(false);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f9Key.wasPressedThisFrame)
            {
                if (IsOpen) ClosePanel();
                else OpenPanel();
            }
        }

        public void OpenPanel()
        {
            if (adminModalPanel == null) return;
            adminModalPanel.SetActive(true);
            _isUnlocked = false;
            if (loginSection != null) loginSection.SetActive(true);
            if (dashboardSection != null) dashboardSection.SetActive(false);
            if (codeInputField != null) codeInputField.text = string.Empty;
            if (loginFeedbackText != null)
            {
                loginFeedbackText.text = "Admin erişim kodunu girin:";
                loginFeedbackText.color = Palette.UiText;
            }
        }

        public void ClosePanel()
        {
            if (adminModalPanel != null) adminModalPanel.SetActive(false);
            _isUnlocked = false;
        }

        public void OnSubmitCodeClicked()
        {
            string entered = codeInputField != null ? codeInputField.text : string.Empty;
            TryUnlockWithCode(entered);
        }

        public bool TryUnlockWithCode(string code)
        {
            if (code == AdminAccessCode)
            {
                _isUnlocked = true;
                if (loginSection != null) loginSection.SetActive(false);
                if (dashboardSection != null) dashboardSection.SetActive(true);
                RefreshUsersList();
                return true;
            }

            _isUnlocked = false;
            if (loginFeedbackText != null)
            {
                loginFeedbackText.text = "Hatalı erişim kodu!";
                loginFeedbackText.color = Palette.Hazard;
            }
            return false;
        }

        public void RefreshUsersList()
        {
            string query = searchInputField != null ? searchInputField.text : string.Empty;
            List<RegisteredUserRecord> all = RegisteredUsersRegistry.GetAllUsers();
            List<RegisteredUserRecord> filtered = RegisteredUsersRegistry.SearchUsers(query);

            if (statsText != null)
            {
                statsText.text = $"TOPLAM KAYITLI: {all.Count}   |   GÖSTERİLEN: {filtered.Count}";
            }

            if (usersListText != null)
            {
                if (filtered.Count == 0)
                {
                    usersListText.text = "Eşleşen kayıtlı kullanıcı bulunamadı.";
                }
                else
                {
                    var sb = new StringBuilder();
                    int limit = Mathf.Min(12, filtered.Count);
                    for (int i = 0; i < limit; i++)
                    {
                        var u = filtered[i];
                        sb.AppendLine($"{i + 1}. {u.Username} ({u.UserId}) | {u.Provider} | B{u.HighestLevel} | Elmas:{u.Diamonds} | İttifak:{u.Alliance} | {u.RegisteredAt}");
                    }
                    usersListText.text = sb.ToString();
                }
            }
        }
    }
}
