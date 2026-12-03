using Unity.Cinemachine;
using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Tracks the player with vertical smoothing and gentle yaw damping for Cinemachine 3,
    /// and drives the scenic Title orbit camera while GameLoop is in Ready.
    /// </summary>
    public class CameraTargetFollow : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private GameLoop gameLoop;
        [SerializeField] private Transform titleOrbitPivot;
        [SerializeField] private CinemachineCamera titleCamera;
        [SerializeField] private CinemachineCamera gameplayCamera;
        [SerializeField] private float verticalSmooth = 8f;
        [SerializeField] private float yawSmooth = 2.5f;
        [SerializeField] private float titleOrbitDegPerSec = 5f;
        [SerializeField] private float touchYawSensitivity = 0.28f;
        [SerializeField] private float touchPitchSensitivity = 0.18f;
        [SerializeField] private float minOrbitPitch = -14f;
        [SerializeField] private float maxOrbitPitch = 40f;

        private float _smoothedY;
        private float _currentYaw;
        private CinemachineFollow _gameplayFollow;
        private float _baseOrbitDistance = 8.2f;
        private float _baseOrbitPitchDeg = 20f;
        private float _orbitYaw;
        private float _orbitPitchOffset;
        private bool _manualOrbitActive;

        private void Start()
        {
            if (gameLoop == null)
            {
                gameLoop = FindAnyObjectByType<GameLoop>();
            }
            if (gameplayCamera != null)
            {
                _gameplayFollow = gameplayCamera.GetComponent<CinemachineFollow>();
                if (_gameplayFollow != null)
                {
                    Vector3 off = _gameplayFollow.FollowOffset;
                    _baseOrbitDistance = Mathf.Max(2f, off.magnitude);
                    float flatDist = Mathf.Max(0.1f, Mathf.Abs(off.z));
                    _baseOrbitPitchDeg = Mathf.Clamp(Mathf.Atan2(off.y, flatDist) * Mathf.Rad2Deg, minOrbitPitch, maxOrbitPitch);
                }
            }
            if (player != null)
            {
                _smoothedY = player.position.y;
                transform.position = player.position;
                _currentYaw = 0f;
                transform.rotation = Quaternion.Euler(0f, _currentYaw, 0f);
            }
            if (gameLoop != null)
            {
                gameLoop.StateChanged += OnStateChanged;
                OnStateChanged(gameLoop.State);
            }
        }

        private void OnDestroy()
        {
            if (gameLoop != null)
            {
                gameLoop.StateChanged -= OnStateChanged;
            }
        }

        public void AddOrbitDelta(Vector2 pixelDelta)
        {
            _manualOrbitActive = true;
            _orbitYaw += pixelDelta.x * touchYawSensitivity;
            _orbitPitchOffset = Mathf.Clamp(
                _orbitPitchOffset - pixelDelta.y * touchPitchSensitivity,
                minOrbitPitch - _baseOrbitPitchDeg,
                maxOrbitPitch - _baseOrbitPitchDeg);
        }

        private void LateUpdate()
        {
            if (player != null)
            {
                float dt = Time.deltaTime;
                _smoothedY = Mathf.Lerp(_smoothedY, player.position.y, 1f - Mathf.Exp(-verticalSmooth * dt));
                transform.position = new Vector3(player.position.x, _smoothedY, player.position.z);

                if (_manualOrbitActive)
                {
                    _currentYaw = Mathf.LerpAngle(_currentYaw, _orbitYaw, 1f - Mathf.Exp(-14f * dt));
                    if (_gameplayFollow != null)
                    {
                        float totalPitch = Mathf.Clamp(_baseOrbitPitchDeg + _orbitPitchOffset, minOrbitPitch, maxOrbitPitch);
                        float rad = totalPitch * Mathf.Deg2Rad;
                        _gameplayFollow.FollowOffset = new Vector3(0f, Mathf.Sin(rad) * _baseOrbitDistance, -Mathf.Cos(rad) * _baseOrbitDistance);
                    }
                }
                else
                {
                    // Keep camera orientation generally forward along the parkour course with gentle yaw follow.
                    float targetYaw = Mathf.DeltaAngle(0f, player.eulerAngles.y) * 0.25f;
                    _currentYaw = Mathf.LerpAngle(_currentYaw, targetYaw, 1f - Mathf.Exp(-yawSmooth * dt));
                }

                transform.rotation = Quaternion.Euler(0f, _currentYaw, 0f);
            }

            if (titleOrbitPivot != null && (gameLoop == null || gameLoop.State == RunState.Ready))
            {
                titleOrbitPivot.Rotate(Vector3.up, titleOrbitDegPerSec * Time.unscaledDeltaTime, Space.World);
            }
        }

        private void OnStateChanged(RunState state)
        {
            if (state == RunState.Running)
            {
                _manualOrbitActive = false;
                _orbitYaw = 0f;
                _orbitPitchOffset = 0f;
                if (_gameplayFollow != null)
                {
                    float rad = _baseOrbitPitchDeg * Mathf.Deg2Rad;
                    _gameplayFollow.FollowOffset = new Vector3(0f, Mathf.Sin(rad) * _baseOrbitDistance, -Mathf.Cos(rad) * _baseOrbitDistance);
                }
            }

            if (titleCamera != null && gameplayCamera != null)
            {
                bool isTitle = state == RunState.Ready;
                titleCamera.Priority.Value = isTitle ? 20 : 5;
                gameplayCamera.Priority.Value = isTitle ? 10 : 20;
            }
        }
    }
}
