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

        [Header("Spawn")]
        [SerializeField] private Vector3 initialSpawnPosition = new Vector3(0f, 5.3f, -1.0f);

        public RunState State { get; private set; } = RunState.Ready;
        public int TotalGems => totalGems;
        public float RunDurationSeconds => runDurationSeconds;
        public int MaxLives => maxLives;
        public int GemsCollected { get; private set; }
        public int CoinsCollected { get; private set; }
        public int DiamondsCollected { get; private set; }
        public bool HasKey { get; private set; }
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
        public event Action<int> CoinsChanged;
        public event Action<int> DiamondsChanged;
        public event Action<bool> KeyStatusChanged;
        public event Action<Vector3> GemCollected;
        public event Action<Vector3> CoinCollected;
        public event Action<Vector3> DiamondCollected;
        public event Action<Vector3> KeyCollected;
        public event Action<Vector3> MonsterDefeated;
        public event Action<Vector3> CheckpointReached;
        public event Action<Vector3> PlayerDamaged;

        private void Awake()
        {
            Time.timeScale = 1f;
            GemsCollected = 0;
            CoinsCollected = 0;
            DiamondsCollected = 0;
            HasKey = false;
            MonstersDefeated = 0;
            TimeRemaining = runDurationSeconds;
            Lives = maxLives;
            CurrentRespawnPosition = initialSpawnPosition;
            State = RunState.Ready;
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
            DiamondsCollected = 0;
            HasKey = false;
            MonstersDefeated = 0;
            TimeRemaining = runDurationSeconds;
            Lives = maxLives;
            CurrentRespawnPosition = initialSpawnPosition;
            SetState(RunState.Running);
            ProgressChanged?.Invoke(GemsCollected, totalGems);
            LivesChanged?.Invoke(Lives, maxLives);
            CoinsChanged?.Invoke(CoinsCollected);
            DiamondsChanged?.Invoke(DiamondsCollected);
            KeyStatusChanged?.Invoke(HasKey);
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
            CoinsChanged?.Invoke(CoinsCollected);
            CoinCollected?.Invoke(worldPosition);
        }

        public void AddDiamond(Vector3 worldPosition)
        {
            if (State != RunState.Running)
            {
                return;
            }

            DiamondsCollected++;
            GemsCollected = Mathf.Min(totalGems, GemsCollected + 1);
            DiamondsChanged?.Invoke(DiamondsCollected);
            ProgressChanged?.Invoke(GemsCollected, totalGems);
            DiamondCollected?.Invoke(worldPosition);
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

        public void LoadLevelByIndex(int buildIndex)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(buildIndex);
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

        public void DamagePlayer(Vector3 worldPosition)
        {
            if (State != RunState.Running)
            {
                return;
            }

            Lives = Mathf.Max(0, Lives - 1);
            LivesChanged?.Invoke(Lives, maxLives);
            PlayerDamaged?.Invoke(worldPosition);
            if (Lives <= 0)
            {
                Lose();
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

            SetState(RunState.Won);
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
