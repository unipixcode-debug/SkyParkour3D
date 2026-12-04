using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Controls wearable diamond-shop gear pieces mounted onto Aero's rig bones (hat, outfit, pants, boots).
    /// </summary>
    public class HeroWardrobe : MonoBehaviour
    {
        [SerializeField] private GameObject hatRoot;
        [SerializeField] private GameObject outfitRoot;
        [SerializeField] private GameObject pantsLeftRoot;
        [SerializeField] private GameObject pantsRightRoot;
        [SerializeField] private GameObject bootsLeftRoot;
        [SerializeField] private GameObject bootsRightRoot;

        public bool IsHatVisible => hatRoot != null && hatRoot.activeSelf;
        public bool IsOutfitVisible => outfitRoot != null && outfitRoot.activeSelf;
        public bool IsPantsVisible => pantsLeftRoot != null && pantsLeftRoot.activeSelf;
        public bool IsBootsVisible => bootsLeftRoot != null && bootsLeftRoot.activeSelf;

        private void Start()
        {
            ApplyFromBank();
        }

        public void WirePieces(GameObject hat, GameObject outfit, GameObject pantsL, GameObject pantsR, GameObject bootsL, GameObject bootsR)
        {
            hatRoot = hat;
            outfitRoot = outfit;
            pantsLeftRoot = pantsL;
            pantsRightRoot = pantsR;
            bootsLeftRoot = bootsL;
            bootsRightRoot = bootsR;
        }

        public void ApplyFromBank()
        {
            if (hatRoot != null) hatRoot.SetActive(PlayerProgressBank.IsWardrobeEquipped("hat"));
            if (outfitRoot != null) outfitRoot.SetActive(PlayerProgressBank.IsWardrobeEquipped("outfit"));

            bool pants = PlayerProgressBank.IsWardrobeEquipped("pants");
            if (pantsLeftRoot != null) pantsLeftRoot.SetActive(pants);
            if (pantsRightRoot != null) pantsRightRoot.SetActive(pants);

            bool boots = PlayerProgressBank.IsWardrobeEquipped("boots");
            if (bootsLeftRoot != null) bootsLeftRoot.SetActive(boots);
            if (bootsRightRoot != null) bootsRightRoot.SetActive(boots);
        }
    }
}
