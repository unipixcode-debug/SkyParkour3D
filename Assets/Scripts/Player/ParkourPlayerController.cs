using UnityEngine;
using UnityEngine.InputSystem;

namespace SkyParkour
{
    /// <summary>
    /// Camera-relative 3D parkour controller with coyote time, jump buffer, moving-platform carry,
    /// and a kinematic Rigidbody + trigger collider so pickup/hazard triggers always fire.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ParkourPlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 7.5f;
        [SerializeField] private float acceleration = 28f;
        [SerializeField] private float airControl = 0.65f;
        [SerializeField] private float turnSpeed = 14f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpSpeed = 10.2f;
        [SerializeField] private float gravity = -24f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        [SerializeField] private float fallKillY = -12f;

        [Header("References")]
        [SerializeField] private GameLoop gameLoop;
        [SerializeField] private CharacterMotionRig motionRig;

        private CharacterController _controller;
        private Vector3 _horizontalVel;
        private float _verticalVel;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _wasGrounded = true;
        private float _invulnerableTimer;
        private MovingPlatform _standingPlatform;

        private Vector2? _overrideMove;
        private bool _overrideJump;

        public Vector3 CurrentVelocity => new Vector3(_horizontalVel.x, _verticalVel, _horizontalVel.z);
        public bool IsGrounded => _controller != null && _controller.isGrounded;

        public event System.Action Jumped;
        public event System.Action Landed;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (gameLoop == null)
            {
                gameLoop = FindAnyObjectByType<GameLoop>();
            }
            if (motionRig == null)
            {
                motionRig = GetComponent<CharacterMotionRig>();
            }

            // Ensure a kinematic Rigidbody + trigger collider exist so triggers fire reliably.
            if (!TryGetComponent<Rigidbody>(out var rb))
            {
                rb = gameObject.AddComponent<Rigidbody>();
            }
            rb.isKinematic = true;
            rb.useGravity = false;

            if (!TryGetComponent<SphereCollider>(out var triggerCol))
            {
                triggerCol = gameObject.AddComponent<SphereCollider>();
                triggerCol.center = new Vector3(0f, 0.9f, 0f);
                triggerCol.radius = 0.55f;
            }
            triggerCol.isTrigger = true;
        }

        private void Update()
        {
            if (gameLoop != null && gameLoop.State != RunState.Running)
            {
                if (motionRig != null)
                {
                    motionRig.SetLocomotion(Vector3.zero, moveSpeed, true);
                }
                return;
            }

            if (_invulnerableTimer > 0f)
            {
                _invulnerableTimer -= Time.deltaTime;
            }

            ReadInput(out Vector2 inputDir, out bool jumpPressed);

            bool grounded = _controller.isGrounded;
            if (grounded && !_wasGrounded && _verticalVel < -3f)
            {
                motionRig?.TriggerLand();
                Landed?.Invoke();
            }
            _wasGrounded = grounded;

            if (grounded)
            {
                _coyoteTimer = coyoteTime;
                if (_verticalVel < 0f)
                {
                    _verticalVel = -2f;
                }
            }
            else
            {
                _coyoteTimer -= Time.deltaTime;
                _standingPlatform = null;
            }

            if (jumpPressed)
            {
                _jumpBufferTimer = jumpBufferTime;
            }
            else
            {
                _jumpBufferTimer -= Time.deltaTime;
            }

            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                _verticalVel = jumpSpeed;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _standingPlatform = null;
                motionRig?.TriggerJump();
                Jumped?.Invoke();
            }

            Vector3 camForward = Vector3.forward;
            Vector3 camRight = Vector3.right;
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                camForward = mainCam.transform.forward;
                camForward.y = 0f;
                if (camForward.sqrMagnitude > 0.001f) camForward.Normalize();
                else camForward = Vector3.forward;

                camRight = mainCam.transform.right;
                camRight.y = 0f;
                if (camRight.sqrMagnitude > 0.001f) camRight.Normalize();
                else camRight = Vector3.right;
            }

            Vector3 moveDir = (camForward * inputDir.y + camRight * inputDir.x);
            if (moveDir.sqrMagnitude > 1f)
            {
                moveDir.Normalize();
            }

            float accelRate = grounded ? acceleration : acceleration * airControl;
            Vector3 targetHoriz = moveDir * moveSpeed;
            _horizontalVel = Vector3.MoveTowards(_horizontalVel, targetHoriz, accelRate * Time.deltaTime);

            if (moveDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
            }

            _verticalVel += gravity * Time.deltaTime;

            Vector3 platformDelta = _standingPlatform != null ? _standingPlatform.CurrentDelta : Vector3.zero;
            Vector3 motion = (_horizontalVel + new Vector3(0f, _verticalVel, 0f)) * Time.deltaTime + platformDelta;
            _controller.Move(motion);

            UpdateStandingPlatform();

            if (transform.position.y < fallKillY)
            {
                HandleFallRespawn();
            }

            if (motionRig != null)
            {
                motionRig.SetLocomotion(_horizontalVel, moveSpeed, grounded);
            }
        }

        public void SetMoveOverride(Vector2? move, bool jumpOnce = false)
        {
            _overrideMove = move;
            if (jumpOnce)
            {
                _overrideJump = true;
            }
        }

        public void ApplyHazardKnockback()
        {
            if (_invulnerableTimer > 0f || gameLoop == null || gameLoop.State != RunState.Running)
            {
                return;
            }

            _invulnerableTimer = 0.85f;
            gameLoop.DamagePlayer(transform.position);
            if (gameLoop.State == RunState.Running)
            {
                TeleportTo(gameLoop.CurrentRespawnPosition);
            }
        }

        public void TeleportTo(Vector3 targetPos)
        {
            _controller.enabled = false;
            transform.position = targetPos;
            _horizontalVel = Vector3.zero;
            _verticalVel = 0f;
            _standingPlatform = null;
            _controller.enabled = true;
        }

        private void HandleFallRespawn()
        {
            if (gameLoop == null)
            {
                TeleportTo(new Vector3(0f, 1.2f, 0f));
                return;
            }

            _invulnerableTimer = 0.85f;
            gameLoop.DamagePlayer(transform.position);
            if (gameLoop.State == RunState.Running)
            {
                TeleportTo(gameLoop.CurrentRespawnPosition);
            }
        }

        private void UpdateStandingPlatform()
        {
            if (!_controller.isGrounded)
            {
                _standingPlatform = null;
                return;
            }

            if (Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 0.8f))
            {
                _standingPlatform = hit.collider.GetComponentInParent<MovingPlatform>();
            }
            else
            {
                _standingPlatform = null;
            }
        }

        private void ReadInput(out Vector2 move, out bool jumpPressed)
        {
            if (_overrideMove.HasValue || _overrideJump)
            {
                move = _overrideMove ?? Vector2.zero;
                jumpPressed = _overrideJump;
                _overrideJump = false;
                return;
            }

            move = Vector2.zero;
            jumpPressed = false;
            var kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;

            if (move.sqrMagnitude > 1f) move.Normalize();
            jumpPressed = kb.spaceKey.wasPressedThisFrame;
        }
    }
}
