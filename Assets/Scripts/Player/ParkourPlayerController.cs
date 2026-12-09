using UnityEngine;
using UnityEngine.EventSystems;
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
        private SecretElevator _standingElevator;
        private WoodenSlide _activeSlide;
        private MudPit _activeMud;
        private CarryableRock _carriedRock;
        private float _slideTickTimer;
        private float _crouchSlideTimer;
        private float _attackCooldownTimer;
        private float _mudEscapeTimer;
        private float _mudHintCooldown;
        private Vector3 _crouchSlideDir;

        private Vector2? _overrideMove;
        private bool _overrideJump;
        private bool? _overrideCrouch;
        private Vector2 _touchMove;
        private bool _touchJumpQueued;
        private bool _touchCrouchHeld;
        private bool _touchAttackQueued;
        private bool _touchCarryQueued;
        private bool _wasCrouchHeld;

        public Vector3 CurrentVelocity => new Vector3(_horizontalVel.x, _verticalVel, _horizontalVel.z);
        public bool IsGrounded => _controller != null && _controller.isGrounded;
        public bool IsSliding => _activeSlide != null && _verticalVel <= 2f;
        public bool IsCrouching { get; private set; }
        public bool IsCrouchSliding => _crouchSlideTimer > 0f;
        public CarryableRock CarriedRock => _carriedRock;
        public bool HasSecretWeapon { get; private set; }
        public string EquippedWeaponName { get; private set; } = "ÇELİK KILIÇ";
        public int CurrentAttackDamage { get; private set; } = 1;
        public bool IsInMud => _activeMud != null && _mudEscapeTimer <= 0f;

        public event System.Action Jumped;
        public event System.Action Landed;
        public event System.Action<Vector3> SlideTick;
        public event System.Action StaffSwung;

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
            if (_attackCooldownTimer > 0f)
            {
                _attackCooldownTimer -= Time.deltaTime;
            }
            if (_mudEscapeTimer > 0f)
            {
                _mudEscapeTimer -= Time.deltaTime;
            }
            if (_mudHintCooldown > 0f)
            {
                _mudHintCooldown -= Time.deltaTime;
            }
            if (_crouchSlideTimer > 0f)
            {
                _crouchSlideTimer -= Time.deltaTime;
            }

            ReadInput(out Vector2 inputDir, out bool jumpPressed, out bool crouchHeld, out bool attackPressed, out bool carryPressed);
            if (attackPressed)
            {
                ExecuteStaffAttack();
            }
            if (carryPressed)
            {
                HandleCarryToggle();
            }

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
                _standingElevator = null;
            }

            // Crouch & slide-under transition (with overhead clearance guard before standing up)
            float flatMag = new Vector3(_horizontalVel.x, 0f, _horizontalVel.z).magnitude;
            if (crouchHeld && !_wasCrouchHeld && grounded && !IsSliding && !IsInMud && flatMag >= 2.2f)
            {
                _crouchSlideTimer = 0.62f;
                Vector3 f = new Vector3(_horizontalVel.x, 0f, _horizontalVel.z);
                _crouchSlideDir = f.sqrMagnitude > 0.01f ? f.normalized : transform.forward;
            }
            _wasCrouchHeld = crouchHeld;

            bool wantsCrouch = crouchHeld || _crouchSlideTimer > 0f;
            if (!wantsCrouch && IsCrouching && HasLowCeilingOverhead())
            {
                wantsCrouch = true;
            }
            IsCrouching = wantsCrouch;
            _controller.height = IsCrouching ? 0.90f : 1.80f;
            _controller.center = new Vector3(0f, IsCrouching ? 0.45f : 0.90f, 0f);

            if (IsInMud && _mudHintCooldown <= 0f)
            {
                _mudHintCooldown = 2.4f;
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.0f, "ÇAMURA BATTIN! KILIÇLA (VUR) KURTUL!", Palette.Accent);
            }

            if (jumpPressed && !IsInMud)
            {
                _jumpBufferTimer = jumpBufferTime;
            }
            else
            {
                _jumpBufferTimer -= Time.deltaTime;
            }

            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f && !IsInMud)
            {
                _verticalVel = jumpSpeed;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _standingPlatform = null;
                _standingElevator = null;
                _crouchSlideTimer = 0f;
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
            motionRig?.SetCrouching(IsCrouching, IsCrouchSliding);
            motionRig?.SetInMud(IsInMud);

            float speedMultiplier = 1f;
            if (IsInMud) speedMultiplier = 0.22f;
            else if (IsCrouching && !IsCrouchSliding) speedMultiplier = 0.58f;

            float accelRate = grounded ? acceleration : acceleration * airControl;
            Vector3 targetHoriz = IsCrouchSliding ? _crouchSlideDir * 8.2f : moveDir * (moveSpeed * speedMultiplier);
            if (_mudEscapeTimer > 0f && targetHoriz.sqrMagnitude < 0.1f)
            {
                targetHoriz = new Vector3(_horizontalVel.x, 0f, _horizontalVel.z);
            }
            _horizontalVel = Vector3.MoveTowards(_horizontalVel, targetHoriz, accelRate * Time.deltaTime);

            if (IsCrouchSliding)
            {
                _slideTickTimer += Time.deltaTime;
                if (_slideTickTimer >= 0.14f)
                {
                    _slideTickTimer = 0f;
                    SlideTick?.Invoke(transform.position);
                }
            }

            if (moveDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
            }

            _verticalVel += gravity * Time.deltaTime;
            if (_standingElevator != null && _standingElevator.IsMoving && !_overrideJump && !jumpPressed)
            {
                _verticalVel = Mathf.Min(_verticalVel, -4.5f);
            }

            Vector3 platformDelta = (_standingPlatform != null ? _standingPlatform.CurrentDelta : Vector3.zero)
                + (_standingElevator != null ? _standingElevator.CurrentDelta : Vector3.zero);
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

        public void SetMoveOverride(Vector2? move, bool jumpOnce = false, bool? crouchOverride = null)
        {
            _overrideMove = move;
            _overrideCrouch = crouchOverride;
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
                    _standingElevator = null;
                    _controller.Move((dir * 0.45f + Vector3.up * 0.08f));
                }
            }

            if (_invulnerableTimer > 0f)
            {
                return;
            }

            _invulnerableTimer = 0.85f;
            bool lifeLost = gameLoop.DamageHealth(10, transform.position);
            if ((lifeLost || !pushDirection.HasValue) && gameLoop.State == RunState.Running)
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

        public void SetTouchCrouch(bool held) => _touchCrouchHeld = held;

        public void TriggerTouchAttack() => _touchAttackQueued = true;

        public void TriggerTouchCarry() => _touchCarryQueued = true;

        public void EquipSecretWeapon(string weaponName, int damage = 6)
        {
            HasSecretWeapon = true;
            EquippedWeaponName = string.IsNullOrEmpty(weaponName) ? "RÜNLÜ KILIÇ" : weaponName;
            CurrentAttackDamage = Mathf.Max(6, damage);

            Transform aura = null;
            Transform[] children = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == "SecretWeaponAura")
                {
                    aura = children[i];
                }
                else if (children[i].name == "HeroSword")
                {
                    children[i].localScale = new Vector3(1.18f, 1.18f, 1.24f);
                }
            }
            if (aura != null)
            {
                aura.gameObject.SetActive(true);
            }
        }

        public void SetActiveMud(MudPit mud)
        {
            if (mud != null) _activeMud = mud;
        }

        public void ClearActiveMud(MudPit mud)
        {
            if (_activeMud == mud) _activeMud = null;
        }

        private bool HasLowCeilingOverhead()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 1.52f, 0.28f);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null && !hits[i].isTrigger && !hits[i].transform.IsChildOf(transform))
                {
                    return true;
                }
            }
            return false;
        }

        private void ExecuteStaffAttack()
        {
            if (_attackCooldownTimer > 0f)
            {
                return;
            }
            _attackCooldownTimer = 0.40f;
            motionRig?.TriggerStaffSwing();
            StaffSwung?.Invoke();

            if (_activeMud != null)
            {
                _mudEscapeTimer = 0.72f;
                _activeMud = null;
                _horizontalVel = transform.forward * 7.5f;
                _verticalVel = 7.4f;
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 1.8f, "KILIÇLA KURTULDU!", Palette.SpaceNebulaCyan);
            }

            float hitRadius = HasSecretWeapon ? 2.45f : 2.10f;
            Vector3 hitCenter = transform.position + Vector3.up * 0.95f + transform.forward * 1.35f;
            Collider[] hits = Physics.OverlapSphere(hitCenter, hitRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null) continue;
                var monster = hits[i].GetComponentInParent<SpaceMonster>();
                if (monster != null && monster.IsAlive)
                {
                    monster.TakeStaffHit(transform.forward, CurrentAttackDamage, HasSecretWeapon);
                }
                var boss = hits[i].GetComponentInParent<GiantBossMonster>();
                if (boss != null && boss.IsAlive)
                {
                    boss.TakeBossHit(transform.forward, CurrentAttackDamage, HasSecretWeapon);
                    break;
                }
            }
        }

        private void HandleCarryToggle()
        {
            if (_carriedRock != null)
            {
                SecretPressureButton[] buttons = FindObjectsByType<SecretPressureButton>(FindObjectsSortMode.None);
                SecretPressureButton nearestBtn = null;
                float bestBtnDistSq = 2.2f * 2.2f;
                for (int i = 0; i < buttons.Length; i++)
                {
                    if (buttons[i] == null) continue;
                    Vector3 d = buttons[i].transform.position - transform.position;
                    float flatSq = d.x * d.x + d.z * d.z;
                    if (flatSq < bestBtnDistSq && Mathf.Abs(d.y) < 1.8f)
                    {
                        bestBtnDistSq = flatSq;
                        nearestBtn = buttons[i];
                    }
                }

                CarryableRock rock = _carriedRock;
                _carriedRock = null;
                motionRig?.SetCarryingRock(false);
                if (nearestBtn != null)
                {
                    rock.DropOnButton(nearestBtn);
                }
                else
                {
                    rock.DropFree(transform.position + transform.forward * 1.15f + Vector3.up * 0.25f);
                }
                return;
            }

            CarryableRock[] rocks = FindObjectsByType<CarryableRock>(FindObjectsSortMode.None);
            CarryableRock bestRock = null;
            float bestDistSq = 2.6f * 2.6f;
            for (int i = 0; i < rocks.Length; i++)
            {
                if (rocks[i] == null || !rocks[i].gameObject.activeInHierarchy) continue;
                float dSq = (rocks[i].transform.position - transform.position).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestRock = rocks[i];
                }
            }

            if (bestRock != null)
            {
                _carriedRock = bestRock;
                _carriedRock.PickUp(this);
                motionRig?.SetCarryingRock(true);
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.1f, "KAYA ALINDI!", Palette.RockGray);
            }
        }

        public void TeleportTo(Vector3 targetPos)
        {
            _controller.enabled = false;
            transform.position = targetPos;
            _horizontalVel = Vector3.zero;
            _verticalVel = 0f;
            _standingPlatform = null;
            _standingElevator = null;
            _activeSlide = null;
            _activeMud = null;
            _crouchSlideTimer = 0f;
            IsCrouching = false;
            _controller.height = 1.80f;
            _controller.center = new Vector3(0f, 0.90f, 0f);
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
                _standingElevator = null;
                return;
            }

            if (Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 0.85f))
            {
                _standingPlatform = hit.collider.GetComponentInParent<MovingPlatform>();
                _standingElevator = hit.collider.GetComponentInParent<SecretElevator>();
            }
            else
            {
                _standingPlatform = null;
                _standingElevator = null;
            }
        }

        private void ReadInput(out Vector2 move, out bool jumpPressed, out bool crouchHeld, out bool attackPressed, out bool carryPressed)
        {
            if (_overrideMove.HasValue || _overrideJump || _overrideCrouch.HasValue)
            {
                move = _overrideMove ?? Vector2.zero;
                jumpPressed = _overrideJump;
                _overrideJump = false;
                crouchHeld = _overrideCrouch ?? _touchCrouchHeld;
                attackPressed = _touchAttackQueued;
                _touchAttackQueued = false;
                carryPressed = _touchCarryQueued;
                _touchCarryQueued = false;
                return;
            }

            move = Vector2.zero;
            jumpPressed = false;
            crouchHeld = _touchCrouchHeld;
            attackPressed = _touchAttackQueued;
            _touchAttackQueued = false;
            carryPressed = _touchCarryQueued;
            _touchCarryQueued = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                if (kb.leftShiftKey.isPressed && move.sqrMagnitude > 0.001f)
                {
                    move = move.normalized * 0.50f;
                }
                jumpPressed = kb.spaceKey.wasPressedThisFrame;
                if (kb.cKey.isPressed || kb.leftCtrlKey.isPressed) crouchHeld = true;
                if (kb.fKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) attackPressed = true;
                if (kb.qKey.wasPressedThisFrame || kb.gKey.wasPressedThisFrame) carryPressed = true;
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (!overUi) attackPressed = true;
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
