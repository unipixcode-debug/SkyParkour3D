using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Hidden floor pressure plate. Opens linked PressureDoors while player stands on it or a CarryableRock rests on it,
    /// closing the doors automatically as soon as weight leaves.
    /// </summary>
    public class SecretPressureButton : MonoBehaviour
    {
        [SerializeField] private PressureDoor[] linkedDoors;
        [SerializeField] private Renderer plateRenderer;
        [SerializeField] private Material idleMaterial;
        [SerializeField] private Material activeMaterial;
        [SerializeField] private float pressRadius = 1.20f;

        private Vector3 _restPos;
        private Transform _playerTf;
        private bool _hasRock;
        private bool _playerOnPlate;
        private bool _isPressed;
        private float _popupCooldown;

        public bool HasRock => _hasRock;
        public bool IsPressed => _isPressed;
        public Vector3 RockSnapPosition => _restPos + Vector3.up * 0.42f;

        private void Awake()
        {
            _restPos = transform.position;
            if (plateRenderer == null)
            {
                plateRenderer = GetComponent<Renderer>();
            }
        }

        private void Start()
        {
            var pc = FindAnyObjectByType<ParkourPlayerController>();
            if (pc != null)
            {
                _playerTf = pc.transform;
            }
            ApplyVisualState(false);
        }

        public void Wire(PressureDoor[] doors, Material idleMat, Material activeMat)
        {
            linkedDoors = doors;
            idleMaterial = idleMat;
            activeMaterial = activeMat;
            if (plateRenderer == null) plateRenderer = GetComponent<Renderer>();
            ApplyVisualState(false);
        }

        public void SetRockWeight(bool hasRock)
        {
            _hasRock = hasRock;
            if (_hasRock)
            {
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 1.4f, "KAYA BUTONU TUTUYOR!", Palette.ButtonActive);
            }
            EvaluateState(allowPopup: true);
        }

        private void Update()
        {
            if (_popupCooldown > 0f)
            {
                _popupCooldown -= Time.deltaTime;
            }

            if (_playerTf == null)
            {
                var pc = FindAnyObjectByType<ParkourPlayerController>();
                if (pc != null) _playerTf = pc.transform;
            }

            bool playerStanding = false;
            if (_playerTf != null)
            {
                Vector3 d = _playerTf.position - _restPos;
                float flatSq = d.x * d.x + d.z * d.z;
                playerStanding = flatSq <= pressRadius * pressRadius && Mathf.Abs(d.y) <= 1.25f;
            }

            if (playerStanding != _playerOnPlate)
            {
                _playerOnPlate = playerStanding;
                EvaluateState(allowPopup: !_hasRock);
            }

            float targetY = _isPressed ? (_restPos.y - 0.08f) : _restPos.y;
            Vector3 cur = transform.position;
            cur.y = Mathf.Lerp(cur.y, targetY, 1f - Mathf.Exp(-14f * Time.deltaTime));
            transform.position = cur;
        }

        private void EvaluateState(bool allowPopup)
        {
            bool nextPressed = _hasRock || _playerOnPlate;
            if (nextPressed == _isPressed)
            {
                return;
            }

            _isPressed = nextPressed;
            ApplyVisualState(_isPressed);

            if (linkedDoors != null)
            {
                for (int i = 0; i < linkedDoors.Length; i++)
                {
                    if (linkedDoors[i] != null)
                    {
                        linkedDoors[i].SetOpen(_isPressed);
                    }
                }
            }

            if (allowPopup && _popupCooldown <= 0f)
            {
                _popupCooldown = 0.8f;
                FloatingTextPopup.Spawn(
                    transform.position + Vector3.up * 1.4f,
                    _isPressed ? "GİZLİ KAPI AÇILDI!" : "KAPI KAPANDI!",
                    _isPressed ? Palette.ButtonActive : Palette.ButtonIdle);
            }
        }

        private void ApplyVisualState(bool active)
        {
            if (plateRenderer == null) return;
            if (active && activeMaterial != null)
            {
                plateRenderer.sharedMaterial = activeMaterial;
            }
            else if (!active && idleMaterial != null)
            {
                plateRenderer.sharedMaterial = idleMaterial;
            }
        }
    }
}
