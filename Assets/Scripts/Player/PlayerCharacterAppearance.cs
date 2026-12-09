using System;
using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Applies the selected Male/Female preset styling onto Aero's procedural rig
    /// and provides direct mount/override hooks for future 3D character models.
    /// </summary>
    public class PlayerCharacterAppearance : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("Procedural Rig & Addons")]
        [SerializeField] private CharacterMotionRig motionRig;
        [SerializeField] private GameObject femaleHairRoot;
        [SerializeField] private GameObject femaleTunicRoot;
        [SerializeField] private GameObject malePauldronsRoot;

        [Header("Future 3D Model Mount & Overrides")]
        [SerializeField] private Transform customModelMount;
        [SerializeField] private GameObject[] custom3DModelOverrides = new GameObject[4];

        [Header("Preset URP Materials")]
        [SerializeField] private Material femaleHairLunaMat;
        [SerializeField] private Material femaleHairAryaMat;
        [SerializeField] private Material femaleTunicLunaMat;
        [SerializeField] private Material femaleTunicAryaMat;
        [SerializeField] private Material malePauldronsMat;

        private GameObject _spawnedCustomModel;
        private MaterialPropertyBlock _propBlock;

        public CharacterPresetId CurrentPreset { get; private set; } = CharacterPresetId.MaleScout;
        public bool IsFemaleStyleActive =>
            PlayerSettingsBank.GetPreset(CurrentPreset).Gender == CharacterGender.Female && !HasCustom3DModelActive;
        public bool HasCustom3DModelActive => _spawnedCustomModel != null;

        public void Wire(
            CharacterMotionRig rig,
            GameObject fHair,
            GameObject fTunic,
            GameObject mPauldrons,
            Transform modelMount,
            Material hairLuna,
            Material hairArya,
            Material tunicLuna,
            Material tunicArya,
            Material pauldronsMat)
        {
            motionRig = rig;
            femaleHairRoot = fHair;
            femaleTunicRoot = fTunic;
            malePauldronsRoot = mPauldrons;
            customModelMount = modelMount;
            femaleHairLunaMat = hairLuna;
            femaleHairAryaMat = hairArya;
            femaleTunicLunaMat = tunicLuna;
            femaleTunicAryaMat = tunicArya;
            malePauldronsMat = pauldronsMat;
        }

        private void Awake()
        {
            if (motionRig == null)
            {
                motionRig = GetComponent<CharacterMotionRig>();
            }
            _propBlock = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            PlayerSettingsBank.CharacterChanged += OnCharacterChanged;
        }

        private void OnDisable()
        {
            PlayerSettingsBank.CharacterChanged -= OnCharacterChanged;
        }

        private void Start()
        {
            ApplySelectedCharacter();
        }

        private void OnCharacterChanged(CharacterPresetId _)
        {
            ApplySelectedCharacter();
        }

        public void ApplySelectedCharacter()
        {
            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();

            CurrentPreset = PlayerSettingsBank.SelectedCharacter;
            CharacterPresetInfo info = PlayerSettingsBank.GetPreset(CurrentPreset);

            GameObject customPrefab = ResolveCustomModelPrefab(info);
            if (customPrefab != null && customModelMount != null)
            {
                MountCustomModel(customPrefab);
                SetProceduralRenderersVisible(false);
                if (femaleHairRoot != null) femaleHairRoot.SetActive(false);
                if (femaleTunicRoot != null) femaleTunicRoot.SetActive(false);
                if (malePauldronsRoot != null) malePauldronsRoot.SetActive(false);
                return;
            }

            ClearCustomModel();
            SetProceduralRenderersVisible(true);

            bool isFemale = info.Gender == CharacterGender.Female;
            if (femaleHairRoot != null)
            {
                femaleHairRoot.SetActive(isFemale);
                if (isFemale)
                {
                    Material hairMat = info.Id == CharacterPresetId.FemaleValkyrie ? femaleHairAryaMat : femaleHairLunaMat;
                    ApplySharedMaterial(femaleHairRoot, hairMat);
                }
            }

            if (femaleTunicRoot != null)
            {
                femaleTunicRoot.SetActive(isFemale);
                if (isFemale)
                {
                    Material tunicMat = info.Id == CharacterPresetId.FemaleValkyrie ? femaleTunicAryaMat : femaleTunicLunaMat;
                    ApplySharedMaterial(femaleTunicRoot, tunicMat);
                }
            }

            bool isKnight = info.Id == CharacterPresetId.MaleKnight;
            if (malePauldronsRoot != null)
            {
                malePauldronsRoot.SetActive(isKnight);
                if (isKnight && malePauldronsMat != null)
                {
                    ApplySharedMaterial(malePauldronsRoot, malePauldronsMat);
                }
            }

            ApplyProceduralOutfitTint(info);
        }

        private GameObject ResolveCustomModelPrefab(CharacterPresetInfo info)
        {
            int idx = (int)info.Id;
            if (custom3DModelOverrides != null && idx >= 0 && idx < custom3DModelOverrides.Length && custom3DModelOverrides[idx] != null)
            {
                return custom3DModelOverrides[idx];
            }

            if (!string.IsNullOrEmpty(info.ResourceModelPath))
            {
                return Resources.Load<GameObject>(info.ResourceModelPath);
            }

            return null;
        }

        private void MountCustomModel(GameObject prefab)
        {
            ClearCustomModel();
            _spawnedCustomModel = Instantiate(prefab, customModelMount);
            _spawnedCustomModel.name = $"CustomModel_{prefab.name}";
            _spawnedCustomModel.transform.localPosition = Vector3.zero;
            _spawnedCustomModel.transform.localRotation = Quaternion.identity;
        }

        private void ClearCustomModel()
        {
            if (_spawnedCustomModel != null)
            {
                Destroy(_spawnedCustomModel);
                _spawnedCustomModel = null;
            }
            if (customModelMount != null)
            {
                for (int i = customModelMount.childCount - 1; i >= 0; i--)
                {
                    Destroy(customModelMount.GetChild(i).gameObject);
                }
            }
        }

        private void SetProceduralRenderersVisible(bool visible)
        {
            Transform root = motionRig != null && motionRig.visualRoot != null ? motionRig.visualRoot : transform;
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                if (IsExcludedFromVisibilityToggle(r.transform, root)) continue;
                r.enabled = visible;
            }
        }

        private bool IsExcludedFromVisibilityToggle(Transform t, Transform visualRoot)
        {
            while (t != null && t != visualRoot)
            {
                string n = t.name;
                if (customModelMount != null && t == customModelMount) return true;
                if (n.StartsWith("CustomModel", StringComparison.OrdinalIgnoreCase)) return true;
                if (n.StartsWith("Wardrobe_", StringComparison.OrdinalIgnoreCase)) return true;
                if (n.StartsWith("CharAddon_", StringComparison.OrdinalIgnoreCase)) return true;
                if (n.IndexOf("Sword", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Shield", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Weapon", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
                t = t.parent;
            }
            return false;
        }

        private static void ApplySharedMaterial(GameObject root, Material mat)
        {
            if (root == null || mat == null) return;
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].sharedMaterial = mat;
                }
            }
        }

        private void ApplyProceduralOutfitTint(CharacterPresetInfo info)
        {
            Transform root = motionRig != null && motionRig.visualRoot != null ? motionRig.visualRoot : transform;
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);

            Color lowerColor = info.Id == CharacterPresetId.MaleScout ? Palette.ShortsFabric : info.SecondaryColor;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || IsExcludedFromTint(r.transform, root)) continue;

                string n = r.gameObject.name;
                bool isUpper = ContainsAny(n, "Chest", "Torso", "Shirt", "Jersey", "Arm", "Shoulder", "Scarf");
                bool isLower = ContainsAny(n, "Leg", "Short", "Pelvis", "Hip");

                if (!isUpper && !isLower) continue;

                if (info.Id == CharacterPresetId.MaleScout)
                {
                    r.SetPropertyBlock(null);
                    continue;
                }

                Color tint = isUpper ? info.PrimaryColor : lowerColor;
                r.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(BaseColorId, tint);
                _propBlock.SetColor(ColorId, tint);
                r.SetPropertyBlock(_propBlock);
            }
        }

        private static bool IsExcludedFromTint(Transform t, Transform visualRoot)
        {
            while (t != null && t != visualRoot)
            {
                string n = t.name;
                if (ContainsAny(n, "Eye", "Face", "Skin", "Head", "Mouth", "Lip", "Hair", "Sneaker", "Shoe", "Sole",
                        "Wardrobe_", "Sword", "Shield", "Weapon", "CharAddon_", "CustomModel"))
                {
                    return true;
                }
                t = t.parent;
            }
            return false;
        }

        private static bool ContainsAny(string value, params string[] needles)
        {
            if (string.IsNullOrEmpty(value)) return false;
            for (int i = 0; i < needles.Length; i++)
            {
                if (value.IndexOf(needles[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
