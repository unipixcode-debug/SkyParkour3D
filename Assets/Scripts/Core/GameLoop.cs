using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SkyParkour
{
    public enum RunState
    {
        Ready,
        Running,
        Paused,
        Won,
        Lost
    }

    /// <summary>
    /// Single owner of SkyParkour3D run state, goal/pressure counters, and transitions.
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        [Header("Goal & Pressure")]
        [SerializeField] private int totalGems = 6;
        [SerializeField] private float runDurationSeconds = 90f;
        [SerializeField] private int maxLives = 3;
        [SerializeField] private int maxHealth = 100;

        [Header("Spawn")]
        [SerializeField] private Vector3 initialSpawnPosition = new Vector3(0f, 5.3f, -1.0f);

        public RunState State { get; private set; } = RunState.Ready;
        public int TotalGems => totalGems;
        public float RunDurationSeconds => runDurationSeconds;
        public int MaxLives => maxLives + PlayerProgressBank.BonusLives;
        public int MaxHealth => Mathf.Max(1, maxHealth);
        public int CurrentHealth { get; private set; }
        public float HealthPercent => MaxHealth > 0 ? Mathf.Clamp01((float)CurrentHealth / MaxHealth) : 0f;
        public int GemsCollected { get; private set; }
        public int CoinsCollected { get; private set; }
        public int SilversCollected { get; private set; }
        public int DiamondsCollected { get; private set; }
        public bool LastWinAddedBonusLife { get; private set; }
        public bool HasKey { get; private set; }
        public bool HasFlower { get; private set; }
        public bool GirlRescued { get; private set; }
        public bool HasSecretWeapon { get; private set; }
        public string SecretWeaponName { get; private set; } = "ÇELİK KILIÇ";
        public int TotalBankDiamonds => PlayerProgressBank.TotalDiamonds;
        public int MonstersDefeated { get; private set; }
        public float TimeRemaining { get; private set; }
        public float ElapsedTime => Mathf.Max(0f, runDurationSeconds - TimeRemaining);
        public int Lives { get; private set; }
        public Vector3 CurrentRespawnPosition { get; private set; }
        public float BestTime { get; set; }
        public int BestGems { get; set; }

        public event Action<RunState> StateChanged;
        public event Action<int, int> ProgressChanged;
        public event Action<int, int> LivesChanged;
        public event Action<int, int> HealthChanged;
        public event Action<int> CoinsChanged;
        public event Action<int> SilversChanged;
        public event Action<int> DiamondsChanged;
        public event Action<bool> KeyStatusChanged;
        public event Action<bool> FlowerStatusChanged;
        public event Action<bool, string> SecretWeaponStatusChanged;
        public event Action<Vector3> GemCollected;
        public event Action<Vector3> CoinCollected;
        public event Action<Vector3> SilverCollected;
        public event Action<Vector3> DiamondCollected;
        public event Action<Vector3> KeyCollected;
        public event Action<Vector3> FlowerCollected;
        public event Action<Vector3> GirlRescuedEvent;
        public event Action<Vector3, string> SecretWeaponCollected;
        public event Action<Vector3> MonsterDefeated;
        public event Action<Vector3> CheckpointReached;
        public event Action<Vector3> PlayerDamaged;

        private void Awake()
        {
            Time.timeScale = 1f;
            GemsCollected = 0;
            CoinsCollected = 0;
            SilversCollected = 0;
            DiamondsCollected = 0;
            LastWinAddedBonusLife = false;
            HasKey = false;
            HasFlower = false;
            GirlRescued = false;
            HasSecretWeapon = false;
            SecretWeaponName = "ÇELİK KILIÇ";
            MonstersDefeated = 0;
            TimeRemaining = runDurationSeconds;
            Lives = MaxLives;
            CurrentHealth = MaxHealth;
            CurrentRespawnPosition = initialSpawnPosition;
            State = RunState.Ready;
        }

        private void Start()
        {
            if (PlayerProgressBank.AutoStartNextScene)
            {
                PlayerProgressBank.AutoStartNextScene = false;
                StartRun();
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (State == RunState.Running || State == RunState.Paused)
                {
                    TogglePause();
                }
            }

            if (State != RunState.Running)
            {
                return;
            }

            TimeRemaining -= Time.deltaTime;
            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                Lose();
            }
        }

        public void StartRun()
        {
            if (State != RunState.Ready)
            {
                return;
            }

            Time.timeScale = 1f;
            GemsCollected = 0;
            CoinsCollected = 0;
            SilversCollected = 0;
            DiamondsCollected = 0;
            LastWinAddedBonusLife = false;
            HasKey = false;
            HasFlower = false;
            GirlRescued = false;
            HasSecretWeapon = false;
            SecretWeaponName = "ÇELİK KILIÇ";
            MonstersDefeated = 0;
            TimeRemaining = runDurationSeconds;
            Lives = MaxLives;
            CurrentHealth = MaxHealth;
            CurrentRespawnPosition = initialSpawnPosition;
            SetState(RunState.Running);
            ProgressChanged?.Invoke(GemsCollected, totalGems);
            LivesChanged?.Invoke(Lives, MaxLives);
            HealthChanged?.Invoke(CurrentHealth, MaxHealth);
            CoinsChanged?.Invoke(PlayerProgressBank.TotalCoins);
            SilversChanged?.Invoke(PlayerProgressBank.TotalSilvers);
            DiamondsChanged?.Invoke(PlayerProgressBank.TotalDiamonds);
            KeyStatusChanged?.Invoke(HasKey);
            FlowerStatusChanged?.Invoke(HasFlower);
            SecretWeaponStatusChanged?.Invoke(false, SecretWeaponName);
        }

        public void TogglePause()
        {
            if (State == RunState.Running)
            {
                SetPaused(true);
            }
            else if (State == RunState.Paused)
            {
                SetPaused(false);
            }
        }

        public void SetPaused(bool paused)
        {
            if (paused && State == RunState.Running)
            {
                Time.timeScale = 0f;
                SetState(RunState.Paused);
            }
            else if (!paused && State == RunState.Paused)
            {
                Time.timeScale = 1f;
                SetState(RunState.Running);
            }
        }

        public void AddGem(Vector3 worldPosition)
        {
            if (State != RunState.Running)
            {
                return;
            }

            GemsCollected = Mathf.Min(totalGems, GemsCollected + 1);
            PlayerProgressBank.AddGems(1);
            ProgressChanged?.Invoke(GemsCollected, totalGems);
            GemCollected?.Invoke(worldPosition);
        }

        public void AddCoin(Vector3 worldPosition)
        {
            if (State != RunState.Running)
            {
                return;
            }

            CoinsCollected++;
            PlayerProgressBank.AddCoins(1);
            CoinsChanged?.Invoke(PlayerProgressBank.TotalCoins);
            CoinCollected?.Invoke(worldPosition);
        }

        public void AddSilver(Vector3 worldPosition)
        {
            if (State != RunState.Running)
            {
                return;
            }

            SilversCollected++;
            PlayerProgressBank.AddSilvers(1);
            SilversChanged?.Invoke(PlayerProgressBank.TotalSilvers);
            SilverCollected?.Invoke(worldPosition);
        }

        public void AddDiamond(Vector3 worldPosition)
        {
            if (State != RunState.Running)
            {
                return;
            }

            DiamondsCollected++;
            PlayerProgressBank.AddDiamonds(1);
            GemsCollected = Mathf.Min(totalGems, GemsCollected + 1);
            DiamondsChanged?.Invoke(PlayerProgressBank.TotalDiamonds);
            ProgressChanged?.Invoke(GemsCollected, totalGems);
            DiamondCollected?.Invoke(worldPosition);
        }

        public void NotifyBankDiamondsChanged()
        {
            DiamondsChanged?.Invoke(PlayerProgressBank.TotalDiamonds);
        }

        public void NotifyBankCurrenciesChanged()
        {
            DiamondsChanged?.Invoke(PlayerProgressBank.TotalDiamonds);
            CoinsChanged?.Invoke(PlayerProgressBank.TotalCoins);
            SilversChanged?.Invoke(PlayerProgressBank.TotalSilvers);
            ProgressChanged?.Invoke(GemsCollected, totalGems);
        }

        public bool TrySpendBankDiamonds(int cost)
        {
            if (!PlayerProgressBank.TrySpendDiamonds(cost))
            {
                return false;
            }

            DiamondsChanged?.Invoke(PlayerProgressBank.TotalDiamonds);
            return true;
        }

        public void CollectFlower(Vector3 worldPosition)
        {
            if (State != RunState.Running || HasFlower)
            {
                return;
            }

            HasFlower = true;
            FlowerStatusChanged?.Invoke(true);
            FlowerCollected?.Invoke(worldPosition);
        }

        public void RescueGirl(Vector3 worldPosition)
        {
            if (State != RunState.Running)
            {
                return;
            }

            bool firstRescue = !GirlRescued;
            GirlRescued = true;
            if (HasFlower)
            {
                PlayerProgressBank.MarkFlowerGifted();
            }
            if (firstRescue || HasFlower)
            {
                GirlRescuedEvent?.Invoke(worldPosition);
            }
        }

        public void CollectSecretWeapon(string weaponName, Vector3 worldPosition)
        {
            if (State != RunState.Running)
            {
                return;
            }

            HasSecretWeapon = true;
            SecretWeaponName = string.IsNullOrEmpty(weaponName) ? "RÜNLÜ KILIÇ" : weaponName;
            SecretWeaponStatusChanged?.Invoke(true, SecretWeaponName);
            SecretWeaponCollected?.Invoke(worldPosition, SecretWeaponName);
        }

        public void CollectKey(Vector3 worldPosition)
        {
            if (State != RunState.Running || HasKey)
            {
                return;
            }

            HasKey = true;
            KeyStatusChanged?.Invoke(true);
            KeyCollected?.Invoke(worldPosition);
        }

        public void RegisterMonsterDefeated(Vector3 worldPosition)
        {
            if (State != RunState.Running)
            {
                return;
            }

            MonstersDefeated++;
            MonsterDefeated?.Invoke(worldPosition);
        }

        public bool LoadLevelByIndex(int buildIndex)
        {
            if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
            {
                return false;
            }
            if (!PlayerProgressBank.IsLevelUnlocked(buildIndex))
            {
                return false;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(buildIndex);
            return true;
        }

        public bool LoadNextLevel()
        {
            int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
            return LoadLevelByIndex(nextIndex);
        }

        public void ReachCheckpoint(Vector3 respawnPosition)
        {
            if (State != RunState.Running)
            {
                return;
            }

            CurrentRespawnPosition = respawnPosition;
            CheckpointReached?.Invoke(respawnPosition);
        }

        public bool DamageHealth(int amount, Vector3 worldPosition)
        {
            if (State != RunState.Running || amount <= 0)
            {
                return false;
            }

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            HealthChanged?.Invoke(CurrentHealth, MaxHealth);
            PlayerDamaged?.Invoke(worldPosition);
            if (CurrentHealth > 0)
            {
                return false;
            }

            Lives = Mathf.Max(0, Lives - 1);
            LivesChanged?.Invoke(Lives, MaxLives);
            if (Lives <= 0)
            {
                Lose();
            }
            else
            {
                CurrentHealth = MaxHealth;
                HealthChanged?.Invoke(CurrentHealth, MaxHealth);
            }
            return true;
        }

        public void DamagePlayer(Vector3 worldPosition)
        {
            if (State != RunState.Running)
            {
                return;
            }

            Lives = Mathf.Max(0, Lives - 1);
            LivesChanged?.Invoke(Lives, MaxLives);
            if (Lives <= 0)
            {
                CurrentHealth = 0;
                HealthChanged?.Invoke(0, MaxHealth);
                PlayerDamaged?.Invoke(worldPosition);
                Lose();
            }
            else
            {
                CurrentHealth = MaxHealth;
                HealthChanged?.Invoke(CurrentHealth, MaxHealth);
                PlayerDamaged?.Invoke(worldPosition);
            }
        }

        public void Win()
        {
            if (State != RunState.Running)
            {
                return;
            }

            Time.timeScale = 1f;
            if (BestTime <= 0f || ElapsedTime < BestTime)
            {
                BestTime = ElapsedTime;
            }
            if (GemsCollected > BestGems)
            {
                BestGems = GemsCollected;
            }

            LastWinAddedBonusLife = PlayerProgressBank.AddLevelClearBonusLife();
            if (LastWinAddedBonusLife)
            {
                Lives = Mathf.Min(MaxLives, Lives + 1);
                LivesChanged?.Invoke(Lives, MaxLives);
            }

            int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
            if (nextIndex < SceneManager.sceneCountInBuildSettings)
            {
                PlayerProgressBank.UnlockUpToLevel(nextIndex);
            }

            SetState(RunState.Won);

            if (nextIndex < SceneManager.sceneCountInBuildSettings)
            {
                StartCoroutine(AutoAdvanceNextLevelRoutine(nextIndex));
            }
        }

        private System.Collections.IEnumerator AutoAdvanceNextLevelRoutine(int nextBuildIndex)
        {
            yield return new WaitForSecondsRealtime(2.2f);
            if (State == RunState.Won)
            {
                PlayerProgressBank.AutoStartNextScene = true;
                LoadLevelByIndex(nextBuildIndex);
            }
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void Lose()
        {
            if (State != RunState.Running)
            {
                return;
            }

            Time.timeScale = 1f;
            SetState(RunState.Lost);
        }

        public void RestartRun()
        {
            Time.timeScale = 1f;
            Scene active = SceneManager.GetActiveScene();
            SceneManager.LoadScene(active.buildIndex);
        }

        public void ReturnToTitle()
        {
            RestartRun();
        }

        private void SetState(RunState next)
        {
            if (State == next)
            {
                return;
            }

            State = next;
            StateChanged?.Invoke(next);
        }
    }
}
