using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SkyParkour
{
    /// <summary>
    /// Tracks the player with vertical smoothing, follows the player's facing yaw smoothly,
    /// and supports full horizontal/vertical (up & down) camera pitch via touch drag,
    /// right-mouse drag, mouse wheel, or R/T / PageUp/PageDown keys.
    /// </summary>
    public class CameraTargetFollow : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private GameLoop gameLoop;
        [SerializeField] private Transform titleOrbitPivot;
        [SerializeField] private CinemachineCamera titleCamera;
        [SerializeField] private CinemachineCamera gameplayCamera;
        [SerializeField] private float verticalSmooth = 8f;
        [SerializeField] private float yawSmooth = 1.6f;
        [SerializeField] private float maxAutoYawOffset = 30f;
        [SerializeField] private float yawDeadzoneDeg = 16f;
        [SerializeField] private float pitchSmooth = 12f;
        [SerializeField] private float titleOrbitDegPerSec = 5f;
        [SerializeField] private float touchYawSensitivity = 0.28f;
        [SerializeField] private float touchPitchSensitivity = 0.22f;
        [SerializeField] private float keyPitchSpeed = 55f;
        [SerializeField] private float defaultPitch = 14f;
        [SerializeField] private float minOrbitPitch = -24f;
        [SerializeField] private float maxOrbitPitch = 56f;
        [SerializeField] private float manualYawHoldSeconds = 1.6f;

        private float _smoothedY;
        private float _currentYaw;
        private float _targetYaw;
        private float _currentPitch;
        private float _targetPitch;
        private float _manualYawTimer;

        public float CurrentYaw => _currentYaw;
        public float CurrentPitch => _currentPitch;

        private void Start()
        {
            if (gameLoop == null)
            {
                gameLoop = FindAnyObjectByType<GameLoop>();
            }
            if (player == null)
            {
                var pc = FindAnyObjectByType<ParkourPlayerController>();
                if (pc != null) player = pc.transform;
            }

            _currentPitch = Mathf.Clamp(defaultPitch, minOrbitPitch, maxOrbitPitch);
            _targetPitch = _currentPitch;

            if (player != null)
            {
                _smoothedY = player.position.y;
                transform.position = player.position;
                _currentYaw = player.eulerAngles.y;
                _targetYaw = _currentYaw;
                transform.rotation = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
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
            float sens = PlayerSettingsBank.CameraSensitivity;
            float ySign = PlayerSettingsBank.InvertCameraY ? 1f : -1f;

            if (Mathf.Abs(pixelDelta.x) > 0.001f)
            {
                _targetYaw += pixelDelta.x * touchYawSensitivity * sens;
                _manualYawTimer = manualYawHoldSeconds;
            }
            if (Mathf.Abs(pixelDelta.y) > 0.001f)
            {
                _targetPitch = Mathf.Clamp(
                    _targetPitch + ySign * pixelDelta.y * touchPitchSensitivity * sens,
                    minOrbitPitch,
                    maxOrbitPitch);
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;

            if (gameLoop == null || gameLoop.State == RunState.Running)
            {
                ReadDesktopCameraInput(dt);
            }

            if (player != null)
            {
                _smoothedY = Mathf.Lerp(_smoothedY, player.position.y, 1f - Mathf.Exp(-verticalSmooth * dt));
                transform.position = new Vector3(player.position.x, _smoothedY, player.position.z);

                if (_manualYawTimer > 0f)
                {
                    _manualYawTimer = Mathf.Max(0f, _manualYawTimer - dt);
                    _currentYaw = Mathf.LerpAngle(_currentYaw, _targetYaw, 1f - Mathf.Exp(-14f * dt));
                }
                else
                {
                    // Keep a calm, wide forward view: gently lean up to +-30 deg toward player heading
                    // instead of whipping 90-180 deg during side-dodges or combat.
                    float signedHeading = Mathf.DeltaAngle(0f, player.eulerAngles.y);
                    float absHeading = Mathf.Abs(signedHeading);
                    float desiredYaw = absHeading <= yawDeadzoneDeg
                        ? 0f
                        : Mathf.Clamp(signedHeading * 0.35f, -maxAutoYawOffset, maxAutoYawOffset);
                    _targetYaw = desiredYaw;
                    _currentYaw = Mathf.LerpAngle(_currentYaw, _targetYaw, 1f - Mathf.Exp(-yawSmooth * dt));
                }

                _currentPitch = Mathf.Lerp(_currentPitch, _targetPitch, 1f - Mathf.Exp(-pitchSmooth * dt));
                transform.rotation = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            }

            if (titleOrbitPivot != null && (gameLoop == null || gameLoop.State == RunState.Ready))
            {
                titleOrbitPivot.Rotate(Vector3.up, titleOrbitDegPerSec * Time.unscaledDeltaTime, Space.World);
            }
        }

        private void ReadDesktopCameraInput(float dt)
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    if (delta.sqrMagnitude > 0.0001f)
                    {
                        AddOrbitDelta(delta);
                    }
                }

                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    _targetPitch = Mathf.Clamp(
                        _targetPitch - Mathf.Sign(scrollY) * 4.5f,
                        minOrbitPitch,
                        maxOrbitPitch);
                }
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.pageUpKey.isPressed || kb.rKey.isPressed)
                {
                    _targetPitch = Mathf.Clamp(_targetPitch - keyPitchSpeed * dt, minOrbitPitch, maxOrbitPitch);
                }
                if (kb.pageDownKey.isPressed || kb.tKey.isPressed)
                {
                    _targetPitch = Mathf.Clamp(_targetPitch + keyPitchSpeed * dt, minOrbitPitch, maxOrbitPitch);
                }
            }
        }

        private void OnStateChanged(RunState state)
        {
            if (state == RunState.Running)
            {
                _manualYawTimer = 0f;
                _targetPitch = Mathf.Clamp(defaultPitch, minOrbitPitch, maxOrbitPitch);
                _currentPitch = _targetPitch;
                if (player != null)
                {
                    _targetYaw = player.eulerAngles.y;
                    _currentYaw = _targetYaw;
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
