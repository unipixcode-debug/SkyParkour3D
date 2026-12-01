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

        private float _smoothedY;
        private float _currentYaw;

        private void Start()
        {
            if (gameLoop == null)
            {
                gameLoop = FindAnyObjectByType<GameLoop>();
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

        private void LateUpdate()
        {
            if (player != null)
            {
                float dt = Time.deltaTime;
                _smoothedY = Mathf.Lerp(_smoothedY, player.position.y, 1f - Mathf.Exp(-verticalSmooth * dt));
                transform.position = new Vector3(player.position.x, _smoothedY, player.position.z);

                // Keep camera orientation generally forward along the parkour course with gentle yaw follow.
                float targetYaw = Mathf.DeltaAngle(0f, player.eulerAngles.y) * 0.25f;
                _currentYaw = Mathf.LerpAngle(_currentYaw, targetYaw, 1f - Mathf.Exp(-yawSmooth * dt));
                transform.rotation = Quaternion.Euler(0f, _currentYaw, 0f);
            }

            if (titleOrbitPivot != null && (gameLoop == null || gameLoop.State == RunState.Ready))
            {
                titleOrbitPivot.Rotate(Vector3.up, titleOrbitDegPerSec * Time.unscaledDeltaTime, Space.World);
            }
        }

        private void OnStateChanged(RunState state)
        {
            if (titleCamera != null && gameplayCamera != null)
            {
                bool isTitle = state == RunState.Ready;
                titleCamera.Priority.Value = isTitle ? 20 : 5;
                gameplayCamera.Priority.Value = isTitle ? 10 : 20;
            }
        }
    }
}
