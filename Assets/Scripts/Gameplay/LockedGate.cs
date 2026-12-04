using System.Collections;
using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Solid twin space gate that remains locked until the player brings the GoldenKey.
    /// </summary>
    public class LockedGate : MonoBehaviour
    {
        [SerializeField] private Transform leftDoor;
        [SerializeField] private Transform rightDoor;
        [SerializeField] private Collider blockingCollider;
        [SerializeField] private float slideDistance = 3.2f;

        private float _hintCooldown;

        public bool IsOpen { get; private set; }

        private void Update()
        {
            if (_hintCooldown > 0f)
            {
                _hintCooldown -= Time.deltaTime;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            TryUnlock(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryUnlock(other);
        }

        private void TryUnlock(Collider other)
        {
            if (IsOpen) return;
            if (other.GetComponentInParent<ParkourPlayerController>() == null) return;

            var loop = FindAnyObjectByType<GameLoop>();
            if (loop == null || loop.State != RunState.Running) return;

            if (loop.HasKey)
            {
                IsOpen = true;
                if (blockingCollider != null)
                {
                    blockingCollider.enabled = false;
                }
                StartCoroutine(OpenDoorsRoutine());
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.2f, "KAPI AÇILDI!", Palette.KeyGold);
                var shell = FindAnyObjectByType<GameShellUI>();
                shell?.TriggerMilestoneMoment("KAPI AÇILDI!");
            }
            else if (_hintCooldown <= 0f)
            {
                _hintCooldown = 2.0f;
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.2f, "KİLİTLİ! ANAHTARI BUL!", Palette.Hazard);
            }
        }

        private IEnumerator OpenDoorsRoutine()
        {
            Vector3 lStart = leftDoor != null ? leftDoor.localPosition : Vector3.zero;
            Vector3 rStart = rightDoor != null ? rightDoor.localPosition : Vector3.zero;
            Vector3 lEnd = lStart + new Vector3(-slideDistance, 0f, 0f);
            Vector3 rEnd = rStart + new Vector3(slideDistance, 0f, 0f);

            yield return Ease.Tween(0.55f, t =>
            {
                if (leftDoor != null) leftDoor.localPosition = Vector3.Lerp(lStart, lEnd, t);
                if (rightDoor != null) rightDoor.localPosition = Vector3.Lerp(rStart, rEnd, t);
            }, Ease.OutCubic, unscaled: false);
        }
    }
}
