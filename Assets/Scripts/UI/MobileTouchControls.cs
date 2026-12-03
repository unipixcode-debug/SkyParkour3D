using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Reads held directional touch buttons and jump presses and feeds ParkourPlayerController.
    /// </summary>
    public class MobileTouchControls : MonoBehaviour
    {
        [SerializeField] private ParkourPlayerController playerController;
        [SerializeField] private TouchHoldButton upButton;
        [SerializeField] private TouchHoldButton downButton;
        [SerializeField] private TouchHoldButton leftButton;
        [SerializeField] private TouchHoldButton rightButton;
        [SerializeField] private TouchHoldButton jumpButton;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = FindAnyObjectByType<ParkourPlayerController>();
            }
        }

        private void OnEnable()
        {
            if (jumpButton != null)
            {
                jumpButton.Pressed += OnJumpPressed;
            }
        }

        private void OnDisable()
        {
            if (jumpButton != null)
            {
                jumpButton.Pressed -= OnJumpPressed;
            }
            playerController?.SetTouchMove(Vector2.zero);
        }

        private void Update()
        {
            if (playerController == null)
            {
                return;
            }

            Vector2 move = Vector2.zero;
            if (upButton != null && upButton.IsPressed) move.y += 1f;
            if (downButton != null && downButton.IsPressed) move.y -= 1f;
            if (rightButton != null && rightButton.IsPressed) move.x += 1f;
            if (leftButton != null && leftButton.IsPressed) move.x -= 1f;
            if (move.sqrMagnitude > 1f) move.Normalize();

            playerController.SetTouchMove(move);
        }

        private void OnJumpPressed()
        {
            playerController?.TriggerTouchJump();
        }
    }
}
