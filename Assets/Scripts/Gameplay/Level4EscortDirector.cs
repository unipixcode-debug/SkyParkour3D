using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SkyParkour
{
    /// <summary>
    /// Level 4 story director: the girl starts beside Aero as an escort companion (no cage repeat).
    /// When monsters ambush/grab her, plays a dramatic 3.2s abduction cutscene carrying her toward
    /// the sanctuary, then enters Rescue Chase mode without instant game-over.
    /// </summary>
    public class Level4EscortDirector : MonoBehaviour
    {
        [SerializeField] private RescuableGirl girl;
        [SerializeField] private GameObject cageObjectToHide;
        [SerializeField] private Transform abductionDestination;
        [SerializeField] private float ambushTriggerZ = 108f;
        [SerializeField] private float monsterGrabRadius = 2.35f;

        private GameLoop _gameLoop;
        private ParkourPlayerController _player;
        private GameShellUI _shellUI;
        private SynthesizedAudioManager _audio;
        private SpaceMonster[] _monsters;
        private GameObject _abductorShadow;
        private GameObject _rescueBeacon;

        private bool _escortInitialized;
        private bool _cutscenePlayed;
        private bool _cutsceneActive;
        private bool _chaseActive;
        private bool _reRescued;

        public bool IsCutsceneActive => _cutsceneActive;
        public bool IsChaseActive => _chaseActive;
        public bool CutscenePlayed => _cutscenePlayed;
        public bool IsReRescued => _reRescued;

        public void Configure(RescuableGirl girlRef, GameObject cageObj, Transform dest)
        {
            girl = girlRef;
            cageObjectToHide = cageObj;
            abductionDestination = dest;
        }

        private void Awake()
        {
            _gameLoop = FindAnyObjectByType<GameLoop>();
            _player = FindAnyObjectByType<ParkourPlayerController>();
            _shellUI = FindAnyObjectByType<GameShellUI>();
            _audio = FindAnyObjectByType<SynthesizedAudioManager>();
            if (girl == null) girl = FindAnyObjectByType<RescuableGirl>();
            if (cageObjectToHide != null) cageObjectToHide.SetActive(false);
        }

        private void Start()
        {
            _monsters = FindObjectsByType<SpaceMonster>(FindObjectsSortMode.None);
        }

        private void Update()
        {
            if (_gameLoop == null) _gameLoop = FindAnyObjectByType<GameLoop>();
            if (_player == null) _player = FindAnyObjectByType<ParkourPlayerController>();
            if (_gameLoop == null || _player == null || girl == null) return;
            if (_gameLoop.State != RunState.Running) return;

            if (!_escortInitialized)
            {
                _escortInitialized = true;
                if (cageObjectToHide != null) cageObjectToHide.SetActive(false);
                Vector3 escortStart = _player.transform.position - _player.transform.right * 1.1f - _player.transform.forward * 0.6f;
                girl.StartAsEscortCompanion(escortStart);
                _shellUI?.TriggerMilestoneMoment("KIZI KORU VE BİRLİKTE İLERLE!");
            }

            if (_cutsceneActive) return;

            if (!_cutscenePlayed)
            {
                // Trigger abduction if a monster grabs the girl OR hero enters the ambush courtyard
                bool monsterGrabbed = false;
                if (_monsters != null)
                {
                    for (int i = 0; i < _monsters.Length; i++)
                    {
                        if (_monsters[i] != null && _monsters[i].IsAlive)
                        {
                            float dSq = (_monsters[i].transform.position - girl.transform.position).sqrMagnitude;
                            if (dSq <= monsterGrabRadius * monsterGrabRadius)
                            {
                                monsterGrabbed = true;
                                break;
                            }
                        }
                    }
                }

                if (monsterGrabbed || _player.transform.position.z >= ambushTriggerZ)
                {
                    StartCoroutine(PlayAbductionCutsceneRoutine());
                }
            }
            else if (_chaseActive && !_reRescued)
            {
                float d = Vector3.Distance(_player.transform.position, girl.transform.position);
                if (d <= 3.2f)
                {
                    _reRescued = true;
                    _chaseActive = false;
                    if (_rescueBeacon != null) _rescueBeacon.SetActive(false);
                    girl.RejoinAfterAbduction();
                    _gameLoop.RescueGirl(girl.transform.position);
                    _shellUI?.TriggerMilestoneMoment("KIZI KURTARDIN! ÇIKIŞA KOŞUN!");
                }
            }
        }

        private IEnumerator PlayAbductionCutsceneRoutine()
        {
            _cutscenePlayed = true;
            _cutsceneActive = true;

            _audio?.SetMusicMood(MusicMood.Tension);
            _shellUI?.TriggerMilestoneMoment("CANAVARLAR KIZI KAÇIRDI! PEŞLERİNDEN GİT!");

            Vector3 startPos = girl.transform.position;
            Vector3 destPos = abductionDestination != null
                ? abductionDestination.position
                : new Vector3(0f, 6.0f, 173.5f);

            // Create shadowy abductor silhouette carrying the girl aloft
            _abductorShadow = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            _abductorShadow.name = "AbductorShadow";
            Destroy(_abductorShadow.GetComponent<Collider>());
            _abductorShadow.transform.localScale = new Vector3(1.1f, 1.35f, 1.1f);
            var mr = _abductorShadow.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material m = new Material(sh);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Palette.MonsterArmor);
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", Palette.MonsterEyeGlow * 0.9f);
                }
                mr.sharedMaterial = m;
            }

            // Dramatic cutscene camera showing the girl being lifted & swept toward the sanctuary
            GameObject camObj = new GameObject("AbductionCutsceneCam", typeof(Camera));
            Camera cutCam = camObj.GetComponent<Camera>();
            var uac = camObj.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true;
            cutCam.depth = 50;
            cutCam.fieldOfView = 46f;

            float duration = 2.8f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smooth = Mathf.SmoothStep(0f, 1f, t);

                Vector3 carryPos = Vector3.Lerp(startPos, destPos, smooth);
                carryPos.y += Mathf.Sin(t * Mathf.PI) * 5.2f;

                girl.SetAbductedPose(carryPos);
                if (_abductorShadow != null)
                {
                    _abductorShadow.transform.position = carryPos + Vector3.up * 1.1f;
                }

                Vector3 camPos = Vector3.Lerp(startPos + new Vector3(5.5f, 4.2f, -5.0f), destPos + new Vector3(8.5f, 6.5f, -14.0f), smooth * 0.65f);
                cutCam.transform.position = camPos;
                cutCam.transform.LookAt(carryPos + Vector3.up * 0.8f);
                yield return null;
            }

            girl.SetAbductedWaitingAt(destPos);
            if (_abductorShadow != null) Destroy(_abductorShadow);
            Destroy(camObj);

            // Spawn tall glowing beacon at sanctuary so the chase direction is unmistakable
            _rescueBeacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _rescueBeacon.name = "RescueChaseBeacon";
            Destroy(_rescueBeacon.GetComponent<Collider>());
            _rescueBeacon.transform.position = destPos + Vector3.up * 8f;
            _rescueBeacon.transform.localScale = new Vector3(0.45f, 8f, 0.45f);
            var bmr = _rescueBeacon.GetComponent<MeshRenderer>();
            if (bmr != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material bm = new Material(sh);
                if (bm.HasProperty("_BaseColor")) bm.SetColor("_BaseColor", Palette.GirlDress);
                if (bm.HasProperty("_EmissionColor"))
                {
                    bm.EnableKeyword("_EMISSION");
                    bm.SetColor("_EmissionColor", Palette.GirlDress * 1.4f);
                }
                bmr.sharedMaterial = bm;
            }

            _cutsceneActive = false;
            _chaseActive = true;
        }
    }
}
