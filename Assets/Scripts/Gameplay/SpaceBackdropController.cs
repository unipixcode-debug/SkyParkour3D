using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Animates distant celestial planets, cruising starships, and slow skybox drift.
    /// </summary>
    public class SpaceBackdropController : MonoBehaviour
    {
        [Header("Rotating Celestial Bodies")]
        [SerializeField] private Transform[] rotatingBodies;
        [SerializeField] private float[] rotationSpeeds;

        [Header("Cruising Starships")]
        [SerializeField] private Transform[] cruisingShips;
        [SerializeField] private Vector3[] shipOrbitCenters;
        [SerializeField] private Vector3[] shipOrbitRadii;
        [SerializeField] private float[] shipOrbitSpeeds;
        [SerializeField] private float[] shipPhaseOffsets;

        [Header("Skybox Drift")]
        [SerializeField] private float skyboxSpinSpeed = 0.45f;

        private static readonly int RotationPropId = Shader.PropertyToID("_Rotation");

        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

            if (rotatingBodies != null && rotationSpeeds != null)
            {
                int count = Mathf.Min(rotatingBodies.Length, rotationSpeeds.Length);
                for (int i = 0; i < count; i++)
                {
                    if (rotatingBodies[i] != null)
                    {
                        rotatingBodies[i].Rotate(Vector3.up, rotationSpeeds[i] * dt, Space.Self);
                    }
                }
            }

            if (cruisingShips != null && shipOrbitCenters != null && shipOrbitRadii != null
                && shipOrbitSpeeds != null && shipPhaseOffsets != null)
            {
                int shipCount = Mathf.Min(
                    cruisingShips.Length,
                    Mathf.Min(shipOrbitCenters.Length, Mathf.Min(shipOrbitRadii.Length, Mathf.Min(shipOrbitSpeeds.Length, shipPhaseOffsets.Length))));

                for (int i = 0; i < shipCount; i++)
                {
                    Transform ship = cruisingShips[i];
                    if (ship == null)
                    {
                        continue;
                    }

                    float ang = t * shipOrbitSpeeds[i] + shipPhaseOffsets[i];
                    Vector3 center = shipOrbitCenters[i];
                    Vector3 rad = shipOrbitRadii[i];

                    Vector3 nextPos = center + new Vector3(
                        Mathf.Cos(ang) * rad.x,
                        Mathf.Sin(ang * 2f) * rad.y,
                        Mathf.Sin(ang) * rad.z);

                    Vector3 vel = new Vector3(
                        -Mathf.Sin(ang) * rad.x * shipOrbitSpeeds[i],
                        Mathf.Cos(ang * 2f) * 2f * rad.y * shipOrbitSpeeds[i],
                        Mathf.Cos(ang) * rad.z * shipOrbitSpeeds[i]);

                    ship.position = nextPos;
                    if (vel.sqrMagnitude > 0.0001f)
                    {
                        float bank = Mathf.Sin(ang) * 14f;
                        Quaternion look = Quaternion.LookRotation(vel.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, bank);
                        ship.rotation = Quaternion.Slerp(ship.rotation, look, 1f - Mathf.Exp(-6f * dt));
                    }
                }
            }

            Material skyMat = RenderSettings.skybox;
            if (skyMat != null && skyMat.HasProperty(RotationPropId))
            {
                skyMat.SetFloat(RotationPropId, Mathf.Repeat(t * skyboxSpinSpeed, 360f));
            }
        }
    }
}
