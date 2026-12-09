using UnityEngine;

namespace SkyParkour
{
    public enum GirlState
    {
        CaptiveInCage,
        StandingUp,
        FollowingHero
    }

    /// <summary>
    /// 12-bone rigged captive girl sitting in a barred cage hugging her knees;
    /// upon rescue she stands up, receives the rose if collected, holds Aero's hand,
    /// and follows Aero all the way to the FinishPortal.
    /// </summary>
    public class RescuableGirl : MonoBehaviour
    {
        [SerializeField] private float musicTriggerRange = 12.0f;
        [SerializeField] private float rescueRange = 3.1f;

        [Header("Cage & Hand-Hold Links")]
        [SerializeField] private Transform cageDoorPivot;
        [SerializeField] private GameObject cageLockVisual;
        [SerializeField] private GameObject giftedFlowerVisual;
        [SerializeField] private Transform handHoldLinkVisual;

        [Header("12-Bone Rig Transforms")]
        [SerializeField] private Transform hips;
        [SerializeField] private Transform spine;
        [SerializeField] private Transform chest;
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform leftLowerArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform rightLowerArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform leftLowerLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform rightLowerLeg;

        private GameLoop _gameLoop;
        private SynthesizedAudioManager _audioManager;
        private ParkourPlayerController _player;
        private CharacterMotionRig _heroRig;

        private Vector3 _hipsBasePos;
        private Quaternion _hipsBaseRot, _spineBaseRot, _chestBaseRot, _headBaseRot;
        private Quaternion _lArmBaseRot, _lElbowBaseRot, _rArmBaseRot, _rElbowBaseRot;
        private Quaternion _lLegBaseRot, _lKneeBaseRot, _rLegBaseRot, _rKneeBaseRot;
        private Quaternion _cageDoorBaseRot;

        private bool _musicTriggered;
        private bool _flowerGiven;
        private float _standUpBlend;
        private float _gaitPhase;
        private float _gaitWeight;
        private float _cageDoorOpenAlpha;
        private float _promptCooldown;
        private Vector3 _prevPos;

        public GirlState CurrentState { get; private set; } = GirlState.CaptiveInCage;
        public bool IsFlowerGiven => _flowerGiven;
        public bool IsFollowingHero => CurrentState == GirlState.FollowingHero;
        public bool IsHoldingHands { get; private set; }
        public float CurrentKneeAngle { get; private set; }
        public float CageDoorAngle => _cageDoorOpenAlpha * 115f;

        private bool _isAbducted;

        public void StartAsEscortCompanion(Vector3 startPos)
        {
            _isAbducted = false;
            transform.position = startPos;
            _prevPos = startPos;
            CurrentState = GirlState.FollowingHero;
            _standUpBlend = 1f;
            ApplyStandBlend(1f);
        }

        public void SetAbductedPose(Vector3 worldPos)
        {
            _isAbducted = true;
            IsHoldingHands = false;
            _heroRig?.SetHoldingGirlHand(false);
            if (handHoldLinkVisual != null) handHoldLinkVisual.gameObject.SetActive(false);
            transform.position = worldPos;
            _prevPos = worldPos;
            ApplyCaptiveSeatedPose(Time.time);
        }

        public void SetAbductedWaitingAt(Vector3 sanctuaryPos)
        {
            _isAbducted = true;
            IsHoldingHands = false;
            _heroRig?.SetHoldingGirlHand(false);
            if (handHoldLinkVisual != null) handHoldLinkVisual.gameObject.SetActive(false);
            transform.position = sanctuaryPos;
            _prevPos = sanctuaryPos;
            CurrentState = GirlState.CaptiveInCage;
            ApplyCaptiveSeatedPose(Time.time);
        }

        public void RejoinAfterAbduction()
        {
            _isAbducted = false;
            CurrentState = GirlState.FollowingHero;
            _standUpBlend = 1f;
            ApplyStandBlend(1f);
            _prevPos = transform.position;
        }

        public void WireRigAndCage(
            Transform hipsTf, Transform spineTf, Transform chestTf, Transform headTf,
            Transform lArm, Transform lLowArm, Transform rArm, Transform rLowArm,
            Transform lLeg, Transform lLowLeg, Transform rLeg, Transform rLowLeg,
            Transform doorPivot, GameObject lockVis, GameObject flowerVis, Transform handLink)
        {
            hips = hipsTf;
            spine = spineTf;
            chest = chestTf;
            head = headTf;
            leftArm = lArm;
            leftLowerArm = lLowArm;
            rightArm = rArm;
            rightLowerArm = rLowArm;
            leftLeg = lLeg;
            leftLowerLeg = lLowLeg;
            rightLeg = rLeg;
            rightLowerLeg = rLowLeg;
            cageDoorPivot = doorPivot;
            cageLockVisual = lockVis;
            giftedFlowerVisual = flowerVis;
            handHoldLinkVisual = handLink;
        }

        private void Awake()
        {
            CaptureBasePose();
            _prevPos = transform.position;
        }

        private void CaptureBasePose()
        {
            if (hips != null)
            {
                _hipsBasePos = hips.localPosition;
                _hipsBaseRot = hips.localRotation;
            }
            _spineBaseRot = CapRot(spine);
            _chestBaseRot = CapRot(chest);
            _headBaseRot = CapRot(head);
            _lArmBaseRot = CapRot(leftArm);
            _lElbowBaseRot = CapRot(leftLowerArm);
            _rArmBaseRot = CapRot(rightArm);
            _rElbowBaseRot = CapRot(rightLowerArm);
            _lLegBaseRot = CapRot(leftLeg);
            _lKneeBaseRot = CapRot(leftLowerLeg);
            _rLegBaseRot = CapRot(rightLeg);
            _rKneeBaseRot = CapRot(rightLowerLeg);
            if (cageDoorPivot != null) _cageDoorBaseRot = cageDoorPivot.localRotation;
        }

        private static Quaternion CapRot(Transform t) => t != null ? t.localRotation : Quaternion.identity;

        private void Start()
        {
            _gameLoop = FindAnyObjectByType<GameLoop>();
            _audioManager = FindAnyObjectByType<SynthesizedAudioManager>();
            _player = FindAnyObjectByType<ParkourPlayerController>();
            if (_player != null) _heroRig = _player.GetComponent<CharacterMotionRig>();

            if (giftedFlowerVisual != null) giftedFlowerVisual.SetActive(false);
            if (handHoldLinkVisual != null) handHoldLinkVisual.gameObject.SetActive(false);
            ApplyCaptiveSeatedPose(0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0.00001f) return;

            if (_promptCooldown > 0f) _promptCooldown -= dt;
            if (_gameLoop == null) _gameLoop = FindAnyObjectByType<GameLoop>();
            if (_audioManager == null) _audioManager = FindAnyObjectByType<SynthesizedAudioManager>();
            if (_player == null)
            {
                _player = FindAnyObjectByType<ParkourPlayerController>();
                if (_player != null) _heroRig = _player.GetComponent<CharacterMotionRig>();
            }

            // Animate cage door opening smoothly once rescued
            if (CurrentState != GirlState.CaptiveInCage && _cageDoorOpenAlpha < 1f)
            {
                _cageDoorOpenAlpha = Mathf.MoveTowards(_cageDoorOpenAlpha, 1f, dt / 0.55f);
                if (cageDoorPivot != null)
                {
                    cageDoorPivot.localRotation = _cageDoorBaseRot * Quaternion.Euler(0f, -115f * _cageDoorOpenAlpha, 0f);
                }
            }

            if (_player == null || _gameLoop == null || _gameLoop.State != RunState.Running)
            {
                if (CurrentState == GirlState.CaptiveInCage) ApplyCaptiveSeatedPose(Time.time);
                return;
            }
            if (_isAbducted)
            {
                ApplyCaptiveSeatedPose(Time.time);
                return;
            }

            Vector3 pPos = _player.transform.position;
            float dist = Vector3.Distance(pPos, transform.position);

            if (CurrentState == GirlState.CaptiveInCage)
            {
                ApplyCaptiveSeatedPose(Time.time);

                if (!_musicTriggered && dist <= musicTriggerRange)
                {
                    _musicTriggered = true;
                    _audioManager?.TriggerGirlFoundMusic();
                    FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.1f, "KAFESTE! KURTAR BENİ!", Palette.GirlDress);
                }

                if (dist <= rescueRange)
                {
                    BeginRescue();
                }
                return;
            }

            // Check delayed flower delivery if flower is picked up later
            if (_gameLoop.HasFlower && !_flowerGiven)
            {
                _flowerGiven = true;
                if (giftedFlowerVisual != null) giftedFlowerVisual.SetActive(true);
                _gameLoop.RescueGirl(transform.position + Vector3.up * 1.4f);
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.1f, "ÇİÇEK VERİLDİ!", Palette.FlowerRose);
            }

            if (CurrentState == GirlState.StandingUp)
            {
                _standUpBlend = Mathf.MoveTowards(_standUpBlend, 1f, dt / 0.55f);
                ApplyStandBlend(_standUpBlend);
                if (_standUpBlend >= 1f)
                {
                    CurrentState = GirlState.FollowingHero;
                    _prevPos = transform.position;
                }
                return;
            }

            // GirlState.FollowingHero: travel beside Aero holding hands toward FinishPortal
            FollowHeroAndAnimate(dt, pPos);
        }

        private void BeginRescue()
        {
            if (!_musicTriggered)
            {
                _musicTriggered = true;
                _audioManager?.TriggerGirlFoundMusic();
            }

            CurrentState = GirlState.StandingUp;
            _standUpBlend = 0f;
            if (cageLockVisual != null) cageLockVisual.SetActive(false);

            if (_gameLoop.HasFlower && !_flowerGiven)
            {
                _flowerGiven = true;
                if (giftedFlowerVisual != null) giftedFlowerVisual.SetActive(true);
            }
            _gameLoop.RescueGirl(transform.position + Vector3.up * 1.4f);

            string msg = _flowerGiven
                ? "KURTARILDI & ÇİÇEK VERİLDİ! EL ELE ÇIKIŞA!"
                : "KURTARILDI! ELİNDEN TUTUP ÇIKIŞA GİDİN!";
            FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.3f, msg, Palette.GirlDress);
        }

        private void FollowHeroAndAnimate(float dt, Vector3 playerPos)
        {
            Transform pTf = _player.transform;
            Vector3 desiredTarget = playerPos - pTf.forward * 0.72f - pTf.right * 0.74f;

            // Snap ground height onto walkable floor under desired target (or fall back to playerPos.y)
            if (Physics.Raycast(desiredTarget + Vector3.up * 2.5f, Vector3.down, out RaycastHit hit, 6.0f))
            {
                desiredTarget.y = hit.point.y;
            }
            else
            {
                desiredTarget.y = playerPos.y;
            }

            float gap = Vector3.Distance(transform.position, desiredTarget);
            if (gap > 7.5f)
            {
                // Keep synced safely after large parkour jumps
                transform.position = desiredTarget;
                _prevPos = desiredTarget;
            }
            else if (gap > 0.12f)
            {
                float followSpeed = Mathf.Lerp(4.8f, 9.8f, Mathf.Clamp01((gap - 0.5f) / 3.5f));
                transform.position = Vector3.MoveTowards(transform.position, desiredTarget, followSpeed * dt);
            }

            Vector3 moveDelta = (transform.position - _prevPos) / dt;
            _prevPos = transform.position;
            float speed = new Vector2(moveDelta.x, moveDelta.z).magnitude;

            Vector3 lookDir = speed > 0.35f
                ? new Vector3(moveDelta.x, 0f, moveDelta.z).normalized
                : pTf.forward;
            if (lookDir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir, Vector3.up), 1f - Mathf.Exp(-10f * dt));
            }

            float heroDist = Vector3.Distance(playerPos, transform.position);
            IsHoldingHands = heroDist <= 2.65f;
            _heroRig?.SetHoldingGirlHand(IsHoldingHands);

            UpdateHandHoldLinkVisual();
            ApplyFollowingGait(dt, speed);
        }

        private void UpdateHandHoldLinkVisual()
        {
            if (handHoldLinkVisual == null) return;
            if (!IsHoldingHands)
            {
                if (handHoldLinkVisual.gameObject.activeSelf) handHoldLinkVisual.gameObject.SetActive(false);
                return;
            }

            Vector3 pHand = _heroRig != null && _heroRig.leftLowerArm != null
                ? _heroRig.leftLowerArm.position + Vector3.down * 0.14f
                : _player.transform.position + Vector3.up * 0.95f - _player.transform.right * 0.32f;
            Vector3 gHand = rightLowerArm != null
                ? rightLowerArm.position + Vector3.down * 0.14f
                : transform.position + Vector3.up * 0.95f + transform.right * 0.32f;

            Vector3 mid = (pHand + gHand) * 0.5f;
            Vector3 diff = gHand - pHand;
            float len = Mathf.Max(0.05f, diff.magnitude);
            handHoldLinkVisual.gameObject.SetActive(true);
            handHoldLinkVisual.position = mid;
            handHoldLinkVisual.rotation = Quaternion.LookRotation(diff.normalized, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
            handHoldLinkVisual.localScale = new Vector3(0.055f, len * 0.5f, 0.055f);
        }

        private void ApplyCaptiveSeatedPose(float timeSec)
        {
            float breathe = Mathf.Sin(timeSec * 1.9f) * 1.8f;
            if (hips != null)
            {
                hips.localPosition = _hipsBasePos + new Vector3(0f, -0.48f, 0f);
                hips.localRotation = _hipsBaseRot * Quaternion.Euler(-4f, 0f, 0f);
            }
            if (spine != null) spine.localRotation = _spineBaseRot * Quaternion.Euler(8f + breathe * 0.4f, 0f, 0f);
            if (chest != null) chest.localRotation = _chestBaseRot * Quaternion.Euler(6f + breathe * 0.4f, 0f, 0f);
            if (head != null) head.localRotation = _headBaseRot * Quaternion.Euler(-16f + breathe, Mathf.Sin(timeSec * 0.8f) * 9f, 0f);

            // Hugging knees tightly inside cage
            CurrentKneeAngle = 118f;
            if (leftLeg != null) leftLeg.localRotation = _lLegBaseRot * Quaternion.Euler(-106f, 6f, -5f);
            if (rightLeg != null) rightLeg.localRotation = _rLegBaseRot * Quaternion.Euler(-106f, -6f, 5f);
            if (leftLowerLeg != null) leftLowerLeg.localRotation = _lKneeBaseRot * Quaternion.Euler(118f, 0f, 0f);
            if (rightLowerLeg != null) rightLowerLeg.localRotation = _rKneeBaseRot * Quaternion.Euler(118f, 0f, 0f);

            if (leftArm != null) leftArm.localRotation = _lArmBaseRot * Quaternion.Euler(-58f, 22f, 6f);
            if (rightArm != null) rightArm.localRotation = _rArmBaseRot * Quaternion.Euler(-58f, -22f, -6f);
            if (leftLowerArm != null) leftLowerArm.localRotation = _lElbowBaseRot * Quaternion.Euler(-64f, 0f, 0f);
            if (rightLowerArm != null) rightLowerArm.localRotation = _rElbowBaseRot * Quaternion.Euler(-64f, 0f, 0f);
        }

        private void ApplyStandBlend(float t)
        {
            float s = 1f - Mathf.SmoothStep(0f, 1f, t);
            if (hips != null)
            {
                hips.localPosition = _hipsBasePos + new Vector3(0f, -0.48f * s, 0f);
                hips.localRotation = _hipsBaseRot * Quaternion.Euler(-4f * s, 0f, 0f);
            }
            if (spine != null) spine.localRotation = _spineBaseRot * Quaternion.Euler(8f * s, 0f, 0f);
            if (chest != null) chest.localRotation = _chestBaseRot * Quaternion.Euler(6f * s, 0f, 0f);
            if (head != null) head.localRotation = _headBaseRot * Quaternion.Euler(-16f * s, 0f, 0f);
            CurrentKneeAngle = 118f * s;
            if (leftLeg != null) leftLeg.localRotation = _lLegBaseRot * Quaternion.Euler(-106f * s, 6f * s, -5f * s);
            if (rightLeg != null) rightLeg.localRotation = _rLegBaseRot * Quaternion.Euler(-106f * s, -6f * s, 5f * s);
            if (leftLowerLeg != null) leftLowerLeg.localRotation = _lKneeBaseRot * Quaternion.Euler(118f * s, 0f, 0f);
            if (rightLowerLeg != null) rightLowerLeg.localRotation = _rKneeBaseRot * Quaternion.Euler(118f * s, 0f, 0f);
            if (leftArm != null) leftArm.localRotation = _lArmBaseRot * Quaternion.Euler(-58f * s, 22f * s, 6f * s);
            if (rightArm != null) rightArm.localRotation = _rArmBaseRot * Quaternion.Euler(-58f * s, -22f * s, -6f * s);
            if (leftLowerArm != null) leftLowerArm.localRotation = _lElbowBaseRot * Quaternion.Euler(-64f * s, 0f, 0f);
            if (rightLowerArm != null) rightLowerArm.localRotation = _rElbowBaseRot * Quaternion.Euler(-64f * s, 0f, 0f);
        }

        private void ApplyFollowingGait(float dt, float speed)
        {
            float speedN = Mathf.Clamp01(speed / 7.5f);
            float runBlend = Mathf.InverseLerp(0.48f, 0.62f, speedN);
            _gaitWeight = Mathf.MoveTowards(_gaitWeight, speedN > 0.08f ? 1f : 0f, dt / 0.16f);
            if (speedN > 0.08f)
            {
                float freq = Mathf.Lerp(1.55f, 2.85f, runBlend);
                _gaitPhase += dt * freq * Mathf.PI * 2f;
            }

            if (hips != null)
            {
                float bob = Mathf.Abs(Mathf.Sin(_gaitPhase)) * Mathf.Lerp(0.025f, 0.07f, runBlend) * _gaitWeight;
                hips.localPosition = _hipsBasePos + new Vector3(0f, bob, 0f);
                hips.localRotation = _hipsBaseRot * Quaternion.Euler(Mathf.Lerp(3f, 11f, runBlend) * _gaitWeight, 0f, 0f);
            }

            float lHip = Mathf.Lerp(22f, 46f, runBlend) * Mathf.Sin(_gaitPhase) * _gaitWeight;
            float rHip = Mathf.Lerp(22f, 46f, runBlend) * Mathf.Sin(_gaitPhase + Mathf.PI) * _gaitWeight;
            float lKnee = Mathf.Lerp(45f, 92f, runBlend) * Mathf.Pow(Mathf.Clamp01(-Mathf.Cos(_gaitPhase - 0.45f)), 1.2f) * _gaitWeight;
            float rKnee = Mathf.Lerp(45f, 92f, runBlend) * Mathf.Pow(Mathf.Clamp01(-Mathf.Cos(_gaitPhase + Mathf.PI - 0.45f)), 1.2f) * _gaitWeight;
            CurrentKneeAngle = Mathf.Max(lKnee, rKnee);

            if (leftLeg != null) leftLeg.localRotation = _lLegBaseRot * Quaternion.Euler(lHip, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = _rLegBaseRot * Quaternion.Euler(rHip, 0f, 0f);
            if (leftLowerLeg != null) leftLowerLeg.localRotation = _lKneeBaseRot * Quaternion.Euler(lKnee, 0f, 0f);
            if (rightLowerLeg != null) rightLowerLeg.localRotation = _rKneeBaseRot * Quaternion.Euler(rKnee, 0f, 0f);

            float swing = Mathf.Sin(_gaitPhase) * Mathf.Lerp(20f, 40f, runBlend) * _gaitWeight;
            if (leftArm != null) leftArm.localRotation = _lArmBaseRot * Quaternion.Euler(-swing, 0f, 4f);
            if (leftLowerArm != null) leftLowerArm.localRotation = _lElbowBaseRot * Quaternion.Euler(-22f * _gaitWeight, 0f, 0f);

            // Right arm reaches warmly to hold Aero's left hand when nearby
            if (IsHoldingHands)
            {
                if (rightArm != null) rightArm.localRotation = _rArmBaseRot * Quaternion.Euler(-38f, -18f, 14f);
                if (rightLowerArm != null) rightLowerArm.localRotation = _rElbowBaseRot * Quaternion.Euler(-24f, 0f, 0f);
            }
            else
            {
                if (rightArm != null) rightArm.localRotation = _rArmBaseRot * Quaternion.Euler(swing, 0f, -4f);
                if (rightLowerArm != null) rightLowerArm.localRotation = _rElbowBaseRot * Quaternion.Euler(-22f * _gaitWeight, 0f, 0f);
            }

            if (spine != null) spine.localRotation = _spineBaseRot;
            if (chest != null) chest.localRotation = _chestBaseRot;
            if (head != null) head.localRotation = _headBaseRot;
        }
    }
}
