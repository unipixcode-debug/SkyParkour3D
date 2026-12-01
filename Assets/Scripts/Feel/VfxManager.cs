using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Pooled ParticleSystem manager using Palette colors only (no Instantiate/Destroy per event).
    /// </summary>
    public class VfxManager : MonoBehaviour
    {
        [SerializeField] private ParticleSystem pickupBurst;
        [SerializeField] private ParticleSystem landPuff;
        [SerializeField] private ParticleSystem confettiBurst;
        [SerializeField] private ParticleSystem ambientMotes;
        [SerializeField] private ParticleSystem portalShimmer;

        public ParticleSystem PickupBurst => pickupBurst;
        public ParticleSystem LandPuff => landPuff;
        public ParticleSystem ConfettiBurst => confettiBurst;

        public void ConfigureSystems(
            ParticleSystem pickup,
            ParticleSystem land,
            ParticleSystem confetti,
            ParticleSystem motes,
            ParticleSystem shimmer)
        {
            pickupBurst = pickup;
            landPuff = land;
            confettiBurst = confetti;
            ambientMotes = motes;
            portalShimmer = shimmer;
        }

        public void PlayPickupBurst(Vector3 position)
        {
            if (pickupBurst == null)
            {
                return;
            }

            pickupBurst.transform.position = position;
            pickupBurst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            pickupBurst.Play();
        }

        public void PlayLandPuff(Vector3 position)
        {
            if (landPuff == null)
            {
                return;
            }

            landPuff.transform.position = position;
            landPuff.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            landPuff.Play();
        }

        public void PlayMilestoneConfetti(Vector3 position)
        {
            if (confettiBurst == null)
            {
                return;
            }

            confettiBurst.transform.position = position;
            confettiBurst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            confettiBurst.Play();
        }
    }
}
