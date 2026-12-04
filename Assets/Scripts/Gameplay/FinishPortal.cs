using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Final sky shrine portal that rotates and completes the run once reached (requiring the rescued girl in levels 3-5).
    /// </summary>
    public class FinishPortal : MonoBehaviour
    {
        [SerializeField] private Transform portalRing;
        [SerializeField] private float ringSpinSpeed = 55f;

        private float _warnCooldown;

        private void Update()
        {
            if (_warnCooldown > 0f) _warnCooldown -= Time.deltaTime;
            if (portalRing != null)
            {
                portalRing.Rotate(Vector3.forward, ringSpinSpeed * Time.deltaTime, Space.Self);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            CheckExit(other);
        }

        private void OnTriggerStay(Collider other)
        {
            CheckExit(other);
        }

        private void CheckExit(Collider other)
        {
            var player = other.GetComponentInParent<ParkourPlayerController>();
            if (player == null) return;

            var loop = FindAnyObjectByType<GameLoop>();
            if (loop == null || loop.State != RunState.Running) return;

            var girl = FindAnyObjectByType<RescuableGirl>();
            if (girl != null && !girl.IsFollowingHero)
            {
                if (_warnCooldown <= 0f)
                {
                    _warnCooldown = 1.6f;
                    FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.2f, "ÖNCE KAFESTEKİ KIZI KURTAR & BİRLİKTE GELİN!", Palette.GirlDress);
                }
                return;
            }

            if (girl != null)
            {
                girl.transform.position = player.transform.position - player.transform.right * 0.85f;
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.4f, "BİRLİKTE ÇIKIŞI BULDUNUZ!", Palette.KeyGold);
            }
            loop.Win();
        }
    }
}
