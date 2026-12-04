using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Secret two-way elevator carrying the player to a hidden 5-diamond sky garden
    /// and back down to the main course once they step off and back on.
    /// </summary>
    public class SecretElevator : MonoBehaviour
    {
        private enum ElevatorState
        {
            IdleBottom,
            MovingUp,
            IdleTop,
            MovingDown
        }

        [SerializeField] private Vector3 topOffset = new Vector3(0f, 8.5f, 0f);
        [SerializeField] private float travelDuration = 2.2f;
        [SerializeField] private float stepDelaySeconds = 0.55f;
        [SerializeField] private float detectionHalfWidth = 1.65f;
        [SerializeField] private float detectionHalfDepth = 1.65f;
        [SerializeField] private Transform gardenGateDoor;
        [SerializeField] private Vector3 gardenGateOpenOffset = new Vector3(0f, 3.6f, 0f);

        private Vector3 _bottomPos;
        private Vector3 _topPos;
        private Vector3 _lastPos;
        private Vector3 _gateClosedPos;
        private ElevatorState _state = ElevatorState.IdleBottom;
        private float _moveElapsed;
        private float _stepTimer;
        private bool _requireStepOff;
        private float _gateOpenProgress;
        private ParkourPlayerController _player;

        public Vector3 CurrentDelta { get; private set; }
        public Vector3 BottomPosition => _bottomPos;
        public Vector3 TopPosition => _topPos;
        public bool IsAtTop => _state == ElevatorState.IdleTop;
        public bool IsAtBottom => _state == ElevatorState.IdleBottom;
        public bool IsMoving => _state == ElevatorState.MovingUp || _state == ElevatorState.MovingDown;
        public bool GardenOpened { get; private set; }
        public string StateName => _state.ToString();

        public void WireGardenGate(Transform gate, Vector3 openOffset)
        {
            gardenGateDoor = gate;
            gardenGateOpenOffset = openOffset;
        }

        private void Awake()
        {
            _bottomPos = transform.position;
            _topPos = _bottomPos + topOffset;
            _lastPos = _bottomPos;
            if (gardenGateDoor != null)
            {
                _gateClosedPos = gardenGateDoor.position;
            }
        }

        private void Update()
        {
            CurrentDelta = Vector3.zero;
            if (_player == null)
            {
                _player = FindAnyObjectByType<ParkourPlayerController>();
            }

            bool playerOnPad = IsPlayerStandingOnPad();
            if (_requireStepOff && !playerOnPad)
            {
                _requireStepOff = false;
                _stepTimer = 0f;
            }

            switch (_state)
            {
                case ElevatorState.IdleBottom:
                    if (!_requireStepOff && playerOnPad)
                    {
                        _stepTimer += Time.deltaTime;
                        if (_stepTimer >= stepDelaySeconds)
                        {
                            _stepTimer = 0f;
                            _moveElapsed = 0f;
                            _state = ElevatorState.MovingUp;
                            FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.0f, "GİZLİ ASANSÖR ÇALIŞTI!", Palette.AltarGlow);
                        }
                    }
                    else
                    {
                        _stepTimer = 0f;
                    }
                    break;

                case ElevatorState.MovingUp:
                    _moveElapsed += Time.deltaTime;
                    float upT = Mathf.Clamp01(_moveElapsed / Mathf.Max(0.1f, travelDuration));
                    float upSmooth = Mathf.SmoothStep(0f, 1f, upT);
                    SetElevatorPosition(Vector3.Lerp(_bottomPos, _topPos, upSmooth));
                    if (upT >= 1f)
                    {
                        _state = ElevatorState.IdleTop;
                        _requireStepOff = true;
                        _stepTimer = 0f;
                        if (!GardenOpened)
                        {
                            GardenOpened = true;
                            FloatingTextPopup.Spawn(_topPos + Vector3.up * 2.1f, "GİZLİ BAHÇE AÇILDI! 5 ELMAS!", Palette.DiamondCyan);
                            FindAnyObjectByType<SynthesizedAudioManager>()?.PlayMilestone();
                        }
                    }
                    break;

                case ElevatorState.IdleTop:
                    if (!_requireStepOff && playerOnPad)
                    {
                        _stepTimer += Time.deltaTime;
                        if (_stepTimer >= stepDelaySeconds)
                        {
                            _stepTimer = 0f;
                            _moveElapsed = 0f;
                            _state = ElevatorState.MovingDown;
                            FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.0f, "ASANSÖR GERİ DÖNÜYOR...", Palette.AltarGlow);
                        }
                    }
                    else
                    {
                        _stepTimer = 0f;
                    }
                    break;

                case ElevatorState.MovingDown:
                    _moveElapsed += Time.deltaTime;
                    float downT = Mathf.Clamp01(_moveElapsed / Mathf.Max(0.1f, travelDuration));
                    float downSmooth = Mathf.SmoothStep(0f, 1f, downT);
                    SetElevatorPosition(Vector3.Lerp(_topPos, _bottomPos, downSmooth));
                    if (downT >= 1f)
                    {
                        _state = ElevatorState.IdleBottom;
                        _requireStepOff = true;
                        _stepTimer = 0f;
                    }
                    break;
            }

            if (GardenOpened && gardenGateDoor != null && _gateOpenProgress < 1f)
            {
                _gateOpenProgress = Mathf.Min(1f, _gateOpenProgress + Time.deltaTime * 1.4f);
                gardenGateDoor.position = Vector3.Lerp(_gateClosedPos, _gateClosedPos + gardenGateOpenOffset, Mathf.SmoothStep(0f, 1f, _gateOpenProgress));
            }
        }

        private void SetElevatorPosition(Vector3 nextPos)
        {
            CurrentDelta = nextPos - _lastPos;
            transform.position = nextPos;
            _lastPos = nextPos;
        }

        private bool IsPlayerStandingOnPad()
        {
            if (_player == null) return false;
            Vector3 d = _player.transform.position - transform.position;
            return Mathf.Abs(d.x) <= detectionHalfWidth
                && Mathf.Abs(d.z) <= detectionHalfDepth
                && d.y >= -0.35f
                && d.y <= 2.2f;
        }
    }
}
