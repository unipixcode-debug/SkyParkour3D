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
        public Transform head;
        public Transform leftArm;
        public Transform rightArm;
        public Transform leftLeg;
        public Transform rightLeg;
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
        private Quaternion _headBaseRot;
        private Vector3 _visualBaseScale;
        private float _gaitPhase;
        private float _gaitWeight;
        private float _idleTime;
        private float _currentPitch;
        private float _currentBank;
        private Vector3 _prevVelocity;
        private Coroutine _squashRoutine;

        private void Awake()
        {
            if (bodyRoot != null)
            {
                _bodyBaseLocalPos = bodyRoot.localPosition;
            }
            if (head != null)
            {
                _headBaseRot = head.localRotation;
            }
            if (visualRoot != null)
            {
                _visualBaseScale = visualRoot.localScale;
            }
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

            float targetWeight = grounded && speedN > 0.05f ? speedN : 0f;
            _gaitWeight = Mathf.MoveTowards(_gaitWeight, targetWeight, dt / 0.25f);

            if (speedN > 0.05f)
            {
                _gaitPhase += dt * stepFreq * Mathf.PI * 2f * Mathf.Lerp(0.6f, 1.15f, speedN);
            }
            _idleTime += dt;

            // Body vertical bob + idle breathe blend
            if (bodyRoot != null)
            {
                float runBob = Mathf.Abs(Mathf.Sin(_gaitPhase)) * bobAmp * _gaitWeight;
                float idleBob = Mathf.Sin(_idleTime * idleFreq * Mathf.PI * 2f) * idleBobAmp * (1f - _gaitWeight);
                Vector3 pos = _bodyBaseLocalPos;
                pos.y += runBob + idleBob;
                bodyRoot.localPosition = pos;

                // Forward lean and lateral bank
                Vector3 localVel = transform.InverseTransformDirection(flatVel);
                Vector3 localAccel = transform.InverseTransformDirection((flatVel - _prevVelocity) / dt);
                float targetPitch = Mathf.Clamp(localVel.z / Mathf.Max(0.1f, maxSpeed), -1f, 1f) * leanAngle
                                  + Mathf.Clamp(localAccel.z * 0.12f, -3f, 3f);
                float targetBank = -Mathf.Clamp(localAccel.x * 0.25f, -1f, 1f) * bankAngle
                                 + Mathf.Cos(_gaitPhase * 0.5f) * 2.2f * _gaitWeight;
                _currentPitch = Mathf.Lerp(_currentPitch, targetPitch, 1f - Mathf.Exp(-10f * dt));
                _currentBank = Mathf.Lerp(_currentBank, targetBank, 1f - Mathf.Exp(-10f * dt));
                bodyRoot.localRotation = Quaternion.Euler(_currentPitch, 0f, _currentBank);
            }
            _prevVelocity = flatVel;

            // Limb swings
            float swing = Mathf.Sin(_gaitPhase) * limbSwingAngle * _gaitWeight;
            float airborneTuck = grounded ? 0f : -18f;
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(swing + airborneTuck, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-swing - airborneTuck * 0.5f, 0f, 0f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-swing * 0.85f, 0f, -8f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(swing * 0.85f, 0f, 8f);

            // Secondary scarf trail sway
            float scarfSway = Mathf.Sin(_idleTime * 0.35f * Mathf.PI * 2f) * 8f * (1f - _gaitWeight)
                            + Mathf.Sin(_gaitPhase * 1.1f) * 14f * _gaitWeight;
            float scarfLift = Mathf.Lerp(12f, 44f, speedN);
            if (scarfLeft != null) scarfLeft.localRotation = Quaternion.Euler(scarfLift, scarfSway, -6f);
            if (scarfRight != null) scarfRight.localRotation = Quaternion.Euler(scarfLift, -scarfSway, 6f);

            // Head subtle counter-balance / breathing nod
            if (head != null)
            {
                float headNod = Mathf.Sin(_idleTime * idleFreq * Mathf.PI * 2f + 0.5f) * 2.5f * (1f - _gaitWeight);
                head.localRotation = _headBaseRot * Quaternion.Euler(headNod - _currentPitch * 0.35f, 0f, 0f);
            }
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
