using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Diamond Altar pedestal that spends diamonds from PlayerProgressBank to forge/grant the level's gate key.
    /// Players can backtrack to earlier unlocked levels to gather more diamonds if short.
    /// </summary>
    public class DiamondKeyAltar : MonoBehaviour
    {
        [SerializeField] private int diamondCost = 3;
        [SerializeField] private GameObject previewKeyVisual;
        [SerializeField] private Renderer altarCoreRenderer;
        [SerializeField] private Material chargedMaterial;
        [SerializeField] private Material claimedMaterial;
        [SerializeField] private float interactRadius = 2.25f;

        private GameLoop _gameLoop;
        private Transform _playerTf;
        private bool _claimed;
        private float _hintCooldown;

        public int DiamondCost => diamondCost;
        public bool IsClaimed => _claimed;

        private void Start()
        {
            _gameLoop = FindAnyObjectByType<GameLoop>();
            var pc = FindAnyObjectByType<ParkourPlayerController>();
            if (pc != null) _playerTf = pc.transform;
            if (altarCoreRenderer != null && chargedMaterial != null)
            {
                altarCoreRenderer.sharedMaterial = chargedMaterial;
            }
        }

        public void Configure(int cost, GameObject previewObj, Renderer coreRend, Material chargedMat, Material claimedMat)
        {
            diamondCost = Mathf.Max(1, cost);
            previewKeyVisual = previewObj;
            altarCoreRenderer = coreRend;
            chargedMaterial = chargedMat;
            claimedMaterial = claimedMat;
            if (altarCoreRenderer != null && chargedMaterial != null)
            {
                altarCoreRenderer.sharedMaterial = chargedMaterial;
            }
        }

        private void Update()
        {
            if (_claimed) return;

            float dt = Time.deltaTime;
            if (_hintCooldown > 0f) _hintCooldown -= dt;

            if (previewKeyVisual != null)
            {
                previewKeyVisual.transform.Rotate(0f, 95f * dt, 0f, Space.Self);
            }

            if (_gameLoop == null) _gameLoop = FindAnyObjectByType<GameLoop>();
            if (_playerTf == null)
            {
                var pc = FindAnyObjectByType<ParkourPlayerController>();
                if (pc != null) _playerTf = pc.transform;
            }
            if (_gameLoop == null || _playerTf == null || _gameLoop.State != RunState.Running) return;

            if ((_playerTf.position - transform.position).sqrMagnitude <= interactRadius * interactRadius)
            {
                TryRedeem();
            }
        }

        public bool TryRedeem()
        {
            if (_claimed || _gameLoop == null || _gameLoop.HasKey)
            {
                return false;
            }

            if (_gameLoop.TrySpendBankDiamonds(diamondCost))
            {
                _claimed = true;
                if (previewKeyVisual != null) previewKeyVisual.SetActive(false);
                if (altarCoreRenderer != null && claimedMaterial != null)
                {
                    altarCoreRenderer.sharedMaterial = claimedMaterial;
                }
                _gameLoop.CollectKey(transform.position + Vector3.up * 1.4f);
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 2.0f, $"-{diamondCost} ELMAS = ANAHTAR!", Palette.KeyGold);
                return true;
            }

            if (_hintCooldown <= 0f)
            {
                _hintCooldown = 1.6f;
                int bank = PlayerProgressBank.TotalDiamonds;
                FloatingTextPopup.Spawn(
                    transform.position + Vector3.up * 2.0f,
                    $"ANAHTAR İÇİN {diamondCost} ELMAS GEREKLİ ({bank}/{diamondCost})",
                    Palette.AltarGlow);
            }
            return false;
        }
    }
}
