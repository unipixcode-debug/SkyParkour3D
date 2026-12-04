using System.Collections;
using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Procedural locomotion, idle breathing, lean/bank, and jump/land squash-stretch for Aero.
    /// </summary>
    public class CharacterMotionRig : MonoBehaviour
    {
        [Header("Rig Transforms")]
        public Transform visualRoot;
        public Transform bodyRoot;
        public Transform spine;
        public Transform chest;
        public Transform head;
        public Transform leftArm;
        public Transform leftLowerArm;
        public Transform rightArm;
        public Transform rightLowerArm;
        public Transform leftLeg;
        public Transform leftLowerLeg;
        public Transform rightLeg;
        public Transform rightLowerLeg;
        public Transform scarfLeft;
        public Transform scarfRight;

        [Header("Motion Tunables")]
        [SerializeField] private float bobAmp = 0.06f;
        [SerializeField] private float stepFreq = 2.6f;
        [SerializeField] private float leanAngle = 9f;
        [SerializeField] private float bankAngle = 6f;
        [SerializeField] private float limbSwingAngle = 38f;
        [SerializeField] private float idleBobAmp = 0.025f;
        [SerializeField] private float idleFreq = 0.6f;

        private Vector3 _bodyBaseLocalPos;
        private Quaternion _bodyBaseRot;
        private Quaternion _spineBaseRot;
        private Quaternion _chestBaseRot;
        private Quaternion _headBaseRot;
        private Quaternion _leftUpperArmBaseRot;
        private Quaternion _leftLowerArmBaseRot;
        private Quaternion _rightUpperArmBaseRot;
        private Quaternion _rightLowerArmBaseRot;
        private Quaternion _leftUpperLegBaseRot;
        private Quaternion _leftLowerLegBaseRot;
        private Quaternion _rightUpperLegBaseRot;
        private Quaternion _rightLowerLegBaseRot;
        private Vector3 _visualBaseScale;
        private float _gaitPhase;
        private float _gaitWeight;
        private float _slideWeight;
        private float _crouchWeight;
        private float _crouchSlideWeight;
        private float _mudWeight;
        private float _swingAlpha;
        private float _idleTime;
        private float _currentPitch;
        private float _currentBank;
        private Vector3 _prevVelocity;
        private bool _isSliding;
        private bool _isCrouching;
        private bool _isSlidingUnder;
        private bool _isInMud;
        private Coroutine _squashRoutine;
        private Coroutine _swingRoutine;

        private void Awake()
        {
            if (bodyRoot != null)
            {
                _bodyBaseLocalPos = bodyRoot.localPosition;
                _bodyBaseRot = bodyRoot.localRotation;
            }
            _spineBaseRot = CaptureRot(spine);
            _chestBaseRot = CaptureRot(chest);
            _headBaseRot = CaptureRot(head);
            _leftUpperArmBaseRot = CaptureRot(leftArm);
            _leftLowerArmBaseRot = CaptureRot(leftLowerArm);
            _rightUpperArmBaseRot = CaptureRot(rightArm);
            _rightLowerArmBaseRot = CaptureRot(rightLowerArm);
            _leftUpperLegBaseRot = CaptureRot(leftLeg);
            _leftLowerLegBaseRot = CaptureRot(leftLowerLeg);
            _rightUpperLegBaseRot = CaptureRot(rightLeg);
            _rightLowerLegBaseRot = CaptureRot(rightLowerLeg);
            if (visualRoot != null)
            {
                _visualBaseScale = visualRoot.localScale;
            }
        }

        private static Quaternion CaptureRot(Transform t) => t != null ? t.localRotation : Quaternion.identity;

        public void SetSliding(bool sliding)
        {
            _isSliding = sliding;
        }

        public void SetCrouching(bool crouching, bool slidingUnder)
        {
            _isCrouching = crouching;
            _isSlidingUnder = slidingUnder;
        }

        public void SetInMud(bool inMud)
        {
            _isInMud = inMud;
        }

        public void TriggerStaffSwing()
        {
            if (_swingRoutine != null)
            {
                StopCoroutine(_swingRoutine);
            }
            _swingRoutine = StartCoroutine(StaffSwingCoroutine());
        }

        public void SetLocomotion(Vector3 worldVelocity, float maxSpeed, bool grounded)
        {
            float dt = Time.deltaTime;
            if (dt <= 0.00001f)
            {
                return;
            }

            Vector3 flatVel = new Vector3(worldVelocity.x, 0f, worldVelocity.z);
            float speed = flatVel.magnitude;
            float speedN = maxSpeed > 0.01f ? Mathf.Clamp01(speed / maxSpeed) : 0f;

            _slideWeight = Mathf.MoveTowards(_slideWeight, _isSliding ? 1f : 0f, dt / 0.14f);
            _crouchWeight = Mathf.MoveTowards(_crouchWeight, _isCrouching ? 1f : 0f, dt / 0.10f);
            _crouchSlideWeight = Mathf.MoveTowards(_crouchSlideWeight, _isSlidingUnder ? 1f : 0f, dt / 0.10f);
            _mudWeight = Mathf.MoveTowards(_mudWeight, _isInMud ? 1f : 0f, dt / 0.18f);

            float crouchOrSlide = Mathf.Max(_slideWeight, Mathf.Max(_crouchWeight, _crouchSlideWeight));
            float targetWeight = (!_isSliding && !_isSlidingUnder && grounded && speedN > 0.05f) ? speedN : 0f;
            _gaitWeight = Mathf.MoveTowards(_gaitWeight, targetWeight, dt / 0.20f);

            if (!_isSliding && !_isSlidingUnder && speedN > 0.05f)
            {
                _gaitPhase += dt * stepFreq * Mathf.PI * 2f * Mathf.Lerp(0.6f, 1.15f, speedN);
            }
            _idleTime += dt;

            // Body vertical bob + idle breathe + crouch/slide drop + mud sink
            if (bodyRoot != null)
            {
                float runBob = Mathf.Abs(Mathf.Sin(_gaitPhase)) * bobAmp * _gaitWeight * (1f - 0.5f * _crouchWeight);
                float idleBob = Mathf.Sin(_idleTime * idleFreq * Mathf.PI * 2f) * idleBobAmp * (1f - _gaitWeight) * (1f - crouchOrSlide);
                Vector3 pos = _bodyBaseLocalPos;
                pos.y += runBob + idleBob - 0.14f * _slideWeight - 0.42f * _crouchWeight * (1f - _crouchSlideWeight) - 0.54f * _crouchSlideWeight - 0.24f * _mudWeight;
                bodyRoot.localPosition = pos;

                Vector3 localVel = transform.InverseTransformDirection(flatVel);
                Vector3 localAccel = transform.InverseTransformDirection((flatVel - _prevVelocity) / dt);
                float walkPitch = Mathf.Clamp(localVel.z / Mathf.Max(0.1f, maxSpeed), -1f, 1f) * leanAngle
                                + Mathf.Clamp(localAccel.z * 0.12f, -3f, 3f);
                float targetPitch = walkPitch;
                targetPitch = Mathf.Lerp(targetPitch, -14f, _slideWeight);
                targetPitch = Mathf.Lerp(targetPitch, 22f, _crouchWeight * (1f - _crouchSlideWeight));
                targetPitch = Mathf.Lerp(targetPitch, -34f, _crouchSlideWeight);

                float targetBank = -Mathf.Clamp(localAccel.x * 0.25f, -1f, 1f) * bankAngle
                                 + Mathf.Cos(_gaitPhase * 0.5f) * 2.2f * _gaitWeight;
                _currentPitch = Mathf.Lerp(_currentPitch, targetPitch, 1f - Mathf.Exp(-10f * dt));
                _currentBank = Mathf.Lerp(_currentBank, targetBank, 1f - Mathf.Exp(-10f * dt));
                bodyRoot.localRotation = _bodyBaseRot * Quaternion.Euler(_currentPitch, 0f, _currentBank);
            }
            _prevVelocity = flatVel;

            float swingWave = Mathf.Sin(_swingAlpha * Mathf.PI);
            if (spine != null)
            {
                float spinePitch = Mathf.Lerp(0f, -8f, _slideWeight) + _crouchWeight * (1f - _crouchSlideWeight) * 14f - _crouchSlideWeight * 12f;
                spine.localRotation = _spineBaseRot * Quaternion.Euler(spinePitch, Mathf.Sin(_gaitPhase) * 3f * _gaitWeight + swingWave * 24f, 0f);
            }
            if (chest != null)
            {
                float breath = Mathf.Sin(_idleTime * idleFreq * Mathf.PI * 2f) * 1.5f * (1f - _gaitWeight);
                chest.localRotation = _chestBaseRot * Quaternion.Euler(breath - _slideWeight * 6f, -Mathf.Sin(_gaitPhase) * 4f * _gaitWeight + swingWave * 28f, 0f);
            }

            // Limb swings blended cleanly with slide, crouch, and low-slide poses
            float swing = Mathf.Sin(_gaitPhase) * limbSwingAngle * _gaitWeight * (1f - 0.35f * _crouchWeight);
            float airborneTuck = grounded ? 0f : -18f;
            float lLegX = swing + airborneTuck;
            float rLegX = -swing - airborneTuck * 0.5f;
            float lKneeX = Mathf.Max(0f, Mathf.Sin(_gaitPhase)) * 44f * _gaitWeight + (grounded ? 0f : 28f);
            float rKneeX = Mathf.Max(0f, -Mathf.Sin(_gaitPhase)) * 44f * _gaitWeight + (grounded ? 0f : 28f);

            lLegX = Mathf.Lerp(lLegX, -56f, _slideWeight);
            rLegX = Mathf.Lerp(rLegX, -52f, _slideWeight);
            lKneeX = Mathf.Lerp(lKneeX, 50f, _slideWeight);
            rKneeX = Mathf.Lerp(rKneeX, 46f, _slideWeight);

            float crouchHip = _crouchWeight * (1f - _crouchSlideWeight);
            lLegX = Mathf.Lerp(lLegX, -66f + swing * 0.45f, crouchHip);
            rLegX = Mathf.Lerp(rLegX, -64f - swing * 0.45f, crouchHip);
            lKneeX = Mathf.Lerp(lKneeX, 82f, crouchHip);
            rKneeX = Mathf.Lerp(rKneeX, 80f, crouchHip);

            lLegX = Mathf.Lerp(lLegX, -52f, _crouchSlideWeight);
            rLegX = Mathf.Lerp(rLegX, -28f, _crouchSlideWeight);
            lKneeX = Mathf.Lerp(lKneeX, 34f, _crouchSlideWeight);
            rKneeX = Mathf.Lerp(rKneeX, 68f, _crouchSlideWeight);

            if (leftLeg != null) leftLeg.localRotation = _leftUpperLegBaseRot * Quaternion.Euler(lLegX, 0f, -3f * crouchOrSlide);
            if (rightLeg != null) rightLeg.localRotation = _rightUpperLegBaseRot * Quaternion.Euler(rLegX, 0f, 3f * crouchOrSlide);
            if (leftLowerLeg != null) leftLowerLeg.localRotation = _leftLowerLegBaseRot * Quaternion.Euler(lKneeX, 0f, 0f);
            if (rightLowerLeg != null) rightLowerLeg.localRotation = _rightLowerLegBaseRot * Quaternion.Euler(rKneeX, 0f, 0f);

            float idleArmSway = Mathf.Sin(_idleTime * idleFreq * Mathf.PI * 2f) * 2.5f * (1f - _gaitWeight);
            float lArmX = Mathf.Lerp(-swing * 0.75f + idleArmSway, 12f, _slideWeight);
            float rArmX = Mathf.Lerp(swing * 0.75f - idleArmSway, 12f, _slideWeight);
            float armSpreadZ = 18f * Mathf.Max(_slideWeight, _crouchSlideWeight);

            // Staff strike arc on LeftUpperArm (where the rigid wooden staff is attached)
            float strikePitch = Mathf.Lerp(0f, -78f, Mathf.Sin(_swingAlpha * Mathf.PI));
            float strikeYaw = (_swingAlpha - 0.35f) * 70f * swingWave;
            lArmX = Mathf.Lerp(lArmX, strikePitch, swingWave);

            if (leftArm != null) leftArm.localRotation = _leftUpperArmBaseRot * Quaternion.Euler(lArmX, strikeYaw, armSpreadZ + swingWave * 20f);
            if (rightArm != null) rightArm.localRotation = _rightUpperArmBaseRot * Quaternion.Euler(rArmX, 0f, -armSpreadZ);

            float lElbowX = Mathf.Lerp(-10f - Mathf.Max(0f, Mathf.Sin(_gaitPhase)) * 18f * _gaitWeight, -26f, crouchOrSlide);
            lElbowX = Mathf.Lerp(lElbowX, -14f, swingWave);
            float rElbowX = Mathf.Lerp(-12f - Mathf.Max(0f, -Mathf.Sin(_gaitPhase)) * 18f * _gaitWeight, -26f, crouchOrSlide);
            if (leftLowerArm != null) leftLowerArm.localRotation = _leftLowerArmBaseRot * Quaternion.Euler(lElbowX, 0f, 0f);
            if (rightLowerArm != null) rightLowerArm.localRotation = _rightLowerArmBaseRot * Quaternion.Euler(rElbowX, 0f, 0f);

            // Legacy scarf trail sway if present
            float scarfSway = Mathf.Sin(_idleTime * 0.35f * Mathf.PI * 2f) * 8f * (1f - _gaitWeight)
                            + Mathf.Sin(_gaitPhase * 1.1f) * 14f * _gaitWeight;
            float scarfLift = Mathf.Lerp(12f, 44f, speedN);
            if (scarfLeft != null) scarfLeft.localRotation = Quaternion.Euler(scarfLift, scarfSway, -6f);
            if (scarfRight != null) scarfRight.localRotation = Quaternion.Euler(scarfLift, -scarfSway, 6f);

            // Head counter-balance
            if (head != null)
            {
                float headNod = Mathf.Sin(_idleTime * idleFreq * Mathf.PI * 2f + 0.5f) * 2.5f * (1f - _gaitWeight);
                head.localRotation = _headBaseRot * Quaternion.Euler(headNod - _currentPitch * 0.55f + _slideWeight * 10f, 0f, 0f);
            }
        }

        private IEnumerator StaffSwingCoroutine()
        {
            const float dur = 0.34f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                _swingAlpha = Mathf.Clamp01(elapsed / dur);
                yield return null;
            }
            _swingAlpha = 0f;
            _swingRoutine = null;
        }

        public void TriggerJump()
        {
            PlaySquashStretch(new Vector3(0.92f, 1.14f, 0.92f), 0.14f);
        }

        public void TriggerLand()
        {
            PlaySquashStretch(new Vector3(1.12f, 0.84f, 1.12f), 0.12f);
        }

        private void PlaySquashStretch(Vector3 targetMultiplier, float duration)
        {
            if (visualRoot == null)
            {
                return;
            }

            if (_squashRoutine != null)
            {
                StopCoroutine(_squashRoutine);
            }
            _squashRoutine = StartCoroutine(SquashCoroutine(targetMultiplier, duration));
        }

        private IEnumerator SquashCoroutine(Vector3 mult, float duration)
        {
            Vector3 startScale = Vector3.Scale(_visualBaseScale, mult);
            yield return Ease.Tween(duration, t =>
            {
                if (visualRoot != null)
                {
                    visualRoot.localScale = Vector3.LerpUnclamped(startScale, _visualBaseScale, t);
                }
            }, Ease.OutBack, unscaled: false);

            if (visualRoot != null)
            {
                visualRoot.localScale = _visualBaseScale;
            }
            _squashRoutine = null;
        }
    }
}
