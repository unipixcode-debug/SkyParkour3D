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
        private WoodenSlide _activeSlide;
        private float _slideTickTimer;

        private Vector2? _overrideMove;
        private bool _overrideJump;
        private Vector2 _touchMove;
        private bool _touchJumpQueued;

        public Vector3 CurrentVelocity => new Vector3(_horizontalVel.x, _verticalVel, _horizontalVel.z);
        public bool IsGrounded => _controller != null && _controller.isGrounded;
        public bool IsSliding => _activeSlide != null && _verticalVel <= 2f;

        public event System.Action Jumped;
        public event System.Action Landed;
        public event System.Action<Vector3> SlideTick;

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

            if (IsSliding)
            {
                Vector3 slideDir = _activeSlide.SlideDirection;
                Vector3 slideFlat = _activeSlide.SlideFlatForward;
                Vector3 slideRight = Vector3.Cross(Vector3.up, slideFlat).normalized;
                float steer = Vector3.Dot(moveDir, slideRight) * _activeSlide.SteerSpeed;

                if (jumpPressed)
                {
                    float launchSpeed = _activeSlide.SlideSpeed;
                    _activeSlide = null;
                    _verticalVel = jumpSpeed;
                    _horizontalVel = slideFlat * launchSpeed;
                    _controller.Move((_horizontalVel + Vector3.up * _verticalVel) * Time.deltaTime);
                    motionRig?.SetSliding(false);
                    motionRig?.TriggerJump();
                    Jumped?.Invoke();
                }
                else
                {
                    Vector3 slideMotion = slideDir * _activeSlide.SlideSpeed + slideRight * steer + new Vector3(0f, -2.5f, 0f);
                    _horizontalVel = slideFlat * _activeSlide.SlideSpeed + slideRight * steer;
                    _verticalVel = slideDir.y * _activeSlide.SlideSpeed;
                    _controller.Move(slideMotion * Time.deltaTime);

                    if (slideFlat.sqrMagnitude > 0.01f)
                    {
                        Quaternion slideRot = Quaternion.LookRotation(slideFlat, Vector3.up);
                        transform.rotation = Quaternion.Slerp(transform.rotation, slideRot, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
                    }

                    _slideTickTimer += Time.deltaTime;
                    if (_slideTickTimer >= 0.18f)
                    {
                        _slideTickTimer = 0f;
                        SlideTick?.Invoke(transform.position);
                    }

                    if (motionRig != null)
                    {
                        motionRig.SetSliding(true);
                        motionRig.SetLocomotion(_horizontalVel, _activeSlide.SlideSpeed, true);
                    }
                }

                if (transform.position.y < fallKillY)
                {
                    HandleFallRespawn();
                }
                return;
            }

            motionRig?.SetSliding(false);

            float accelRate = grounded ? acceleration : acceleration * airControl;
            float mag = Mathf.Clamp01(moveDir.magnitude);
            float speedScale = mag > 0.01f ? Mathf.Lerp(0.18f, 1.18f, mag) : 0f;
            Vector3 targetHoriz = mag > 0.01f ? (moveDir / mag) * (moveSpeed * speedScale) : Vector3.zero;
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

        public void SetActiveSlide(WoodenSlide slide)
        {
            if (slide != null)
            {
                _activeSlide = slide;
                _standingPlatform = null;
            }
        }

        public void ClearActiveSlide(WoodenSlide slide)
        {
            if (_activeSlide == slide)
            {
                _activeSlide = null;
            }
        }

        public void ApplyHazardKnockback(Vector3? pushDirection = null)
        {
            if (gameLoop == null || gameLoop.State != RunState.Running)
            {
                return;
            }

            if (pushDirection.HasValue && pushDirection.Value.sqrMagnitude > 0.001f)
            {
                Vector3 dir = pushDirection.Value;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                {
                    dir.Normalize();
                    _horizontalVel = dir * 9.0f;
                    _verticalVel = Mathf.Max(_verticalVel, 4.2f);
                    _activeSlide = null;
                    _standingPlatform = null;
                    _controller.Move((dir * 0.45f + Vector3.up * 0.08f));
                }
            }

            if (_invulnerableTimer > 0f)
            {
                return;
            }

            _invulnerableTimer = 0.85f;
            gameLoop.DamagePlayer(transform.position);
            if (!pushDirection.HasValue && gameLoop.State == RunState.Running)
            {
                TeleportTo(gameLoop.CurrentRespawnPosition);
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var sweeper = hit.collider.GetComponentInParent<HazardSweeper>();
            if (sweeper != null)
            {
                Vector3 pushDir = hit.normal;
                pushDir.y = 0f;
                if (pushDir.sqrMagnitude < 0.001f)
                {
                    pushDir = (transform.position - sweeper.transform.position);
                    pushDir.y = 0f;
                }
                ApplyHazardKnockback(pushDir);
            }
        }

        public void SetTouchMove(Vector2 move) => _touchMove = move;

        public void TriggerTouchJump() => _touchJumpQueued = true;

        public void TeleportTo(Vector3 targetPos)
        {
            _controller.enabled = false;
            transform.position = targetPos;
            _horizontalVel = Vector3.zero;
            _verticalVel = 0f;
            _standingPlatform = null;
            _activeSlide = null;
            _controller.enabled = true;
        }

        private void HandleFallRespawn()
        {
            if (gameLoop == null)
            {
                TeleportTo(new Vector3(0f, 5.3f, -1.0f));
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
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                jumpPressed = kb.spaceKey.wasPressedThisFrame;
            }

            move += _touchMove;
            if (move.sqrMagnitude > 1f) move.Normalize();
            if (_touchJumpQueued)
            {
                jumpPressed = true;
                _touchJumpQueued = false;
            }
        }
    }
}
