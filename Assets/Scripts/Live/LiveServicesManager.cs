using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using UnityEngine;

namespace SkyParkour
{
    [Serializable]
    public class ParkourProgressData
    {
        public float bestTimeSeconds;
        public int bestGems;
        public int runsCompleted;
    }

    /// <summary>
    /// Live Floor integration: verifies anonymous PlayerId, fetches Remote Config kill switch
    /// at boot and on focus/interval, syncs Cloud Save progress, and submits leaderboard score.
    /// </summary>
    public class LiveServicesManager : MonoBehaviour
    {
        private const string LeaderboardId = "skyparkour_best_score";
        private const float RefetchIntervalSeconds = 60f;

        [SerializeField] private GameLoop gameLoop;

        public bool LiveOpsEnabled { get; private set; } = true;
        public bool IdentityVerified { get; private set; }
        public string PlayerId { get; private set; } = string.Empty;
        public string RankDisplay { get; private set; } = "Rank: pending";
        public bool CloudSaveVerified { get; private set; }
        public ParkourProgressData Progress { get; private set; } = new ParkourProgressData();

        private float _refetchTimer;
        private bool _initialized;

        private async void Start()
        {
            if (gameLoop == null)
            {
                gameLoop = FindAnyObjectByType<GameLoop>();
            }
            if (gameLoop != null)
            {
                gameLoop.StateChanged += OnStateChanged;
            }

            await InitializeLiveFloorAsync();
        }

        private void OnDestroy()
        {
            if (gameLoop != null)
            {
                gameLoop.StateChanged -= OnStateChanged;
            }
        }

        private void Update()
        {
            if (!_initialized)
            {
                return;
            }

            _refetchTimer += Time.unscaledDeltaTime;
            if (_refetchTimer >= RefetchIntervalSeconds)
            {
                _refetchTimer = 0f;
                _ = RefreshKillSwitchAsync();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && _initialized)
            {
                _ = RefreshKillSwitchAsync();
            }
        }

        private async void OnApplicationQuit()
        {
            if (LiveOpsEnabled && IdentityVerified)
            {
                await SaveProgressAsync();
            }
        }

        public async Task InitializeLiveFloorAsync()
        {
            bool signedIn = await PlayerAuthentication.SignedIn;
            IdentityVerified = signedIn
                && UnityServices.State == ServicesInitializationState.Initialized
                && AuthenticationService.Instance.IsSignedIn
                && !string.IsNullOrEmpty(AuthenticationService.Instance.PlayerId);

            if (!IdentityVerified)
            {
                RankDisplay = "Rank: offline";
                _initialized = true;
                return;
            }

            PlayerId = AuthenticationService.Instance.PlayerId;
            await RefreshKillSwitchAsync();
            if (LiveOpsEnabled)
            {
                string json = await PlayerSave.LoadAsync<string>(string.Empty);
                if (!string.IsNullOrEmpty(json))
                {
                    var loaded = JsonUtility.FromJson<ParkourProgressData>(json);
                    if (loaded != null)
                    {
                        Progress = loaded;
                    }
                }
                if (gameLoop != null && Progress != null)
                {
                    gameLoop.BestTime = Progress.bestTimeSeconds;
                    gameLoop.BestGems = Progress.bestGems;
                }
            }
            else
            {
                RankDisplay = "Rank: disabled";
            }

            _initialized = true;
        }

        public async Task RefreshKillSwitchAsync()
        {
            LiveOpsEnabled = await LiveOps.IsEnabledAsync();
        }

        public async Task<bool> SaveProgressAsync()
        {
            if (!LiveOpsEnabled || !IdentityVerified)
            {
                return false;
            }

            if (gameLoop != null)
            {
                if (gameLoop.BestTime > 0f && (Progress.bestTimeSeconds <= 0f || gameLoop.BestTime < Progress.bestTimeSeconds))
                {
                    Progress.bestTimeSeconds = gameLoop.BestTime;
                }
                Progress.bestGems = Mathf.Max(Progress.bestGems, gameLoop.BestGems);
            }

            string json = JsonUtility.ToJson(Progress);
            CloudSaveVerified = await PlayerSave.SaveAsync(json);
            return CloudSaveVerified;
        }

        private async void OnStateChanged(RunState state)
        {
            if (state != RunState.Won)
            {
                return;
            }

            Progress.runsCompleted += 1;
            await RefreshKillSwitchAsync();
            if (!LiveOpsEnabled || !IdentityVerified)
            {
                RankDisplay = LiveOpsEnabled ? "Rank: offline" : "Rank: disabled";
                return;
            }

            await SaveProgressAsync();

            try
            {
                double score = ComputeRunScore();
                await LeaderboardsService.Instance.AddPlayerScoreAsync(LeaderboardId, score);
                var playerScore = await LeaderboardsService.Instance.GetPlayerScoreAsync(LeaderboardId);
                RankDisplay = $"Rank #{playerScore.Rank + 1}";
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Leaderboard unavailable (not yet deployed or offline): {e.Message}");
                RankDisplay = "Rank: unavailable";
            }
        }

        private double ComputeRunScore()
        {
            if (gameLoop == null)
            {
                return 0;
            }

            int timeBonus = Mathf.RoundToInt(gameLoop.TimeRemaining * 10f);
            int gemBonus = gameLoop.GemsCollected * 250;
            int lifeBonus = gameLoop.Lives * 100;
            return timeBonus + gemBonus + lifeBonus;
        }
    }
}
