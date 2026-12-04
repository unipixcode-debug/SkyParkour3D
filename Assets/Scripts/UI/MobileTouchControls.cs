using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Reads floating virtual joystick deflection (or fallback touch buttons), jump, crouch, and staff attack presses.
    /// </summary>
    public class MobileTouchControls : MonoBehaviour
    {
        [SerializeField] private ParkourPlayerController playerController;
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private TouchHoldButton upButton;
        [SerializeField] private TouchHoldButton downButton;
        [SerializeField] private TouchHoldButton leftButton;
        [SerializeField] private TouchHoldButton rightButton;
        [SerializeField] private TouchHoldButton jumpButton;
        [SerializeField] private TouchHoldButton crouchButton;
        [SerializeField] private TouchHoldButton attackButton;
        [SerializeField] private TouchHoldButton carryButton;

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
            if (attackButton != null)
            {
                attackButton.Pressed += OnAttackPressed;
            }
            if (carryButton != null)
            {
                carryButton.Pressed += OnCarryPressed;
            }
        }

        private void OnDisable()
        {
            if (jumpButton != null)
            {
                jumpButton.Pressed -= OnJumpPressed;
            }
            if (attackButton != null)
            {
                attackButton.Pressed -= OnAttackPressed;
            }
            if (carryButton != null)
            {
                carryButton.Pressed -= OnCarryPressed;
            }
            playerController?.SetTouchMove(Vector2.zero);
            playerController?.SetTouchCrouch(false);
        }

        private void Update()
        {
            if (playerController == null)
            {
                return;
            }

            Vector2 move;
            if (joystick != null)
            {
                move = joystick.Value;
            }
            else
            {
                move = Vector2.zero;
                if (upButton != null && upButton.IsPressed) move.y += 1f;
                if (downButton != null && downButton.IsPressed) move.y -= 1f;
                if (rightButton != null && rightButton.IsPressed) move.x += 1f;
                if (leftButton != null && leftButton.IsPressed) move.x -= 1f;
                if (move.sqrMagnitude > 1f) move.Normalize();
            }

            playerController.SetTouchMove(move);
            if (crouchButton != null)
            {
                playerController.SetTouchCrouch(crouchButton.IsPressed);
            }
        }

        private void OnJumpPressed()
        {
            playerController?.TriggerTouchJump();
        }

        private void OnAttackPressed()
        {
            playerController?.TriggerTouchAttack();
        }

        private void OnCarryPressed()
        {
            playerController?.TriggerTouchCarry();
        }
    }
}
