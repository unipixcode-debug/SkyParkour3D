using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Single-source color palette for SkyParkour3D (Art Bible).
    /// </summary>
    public static class Palette
    {
        public static readonly Color PlatformTop = FromHex("#49B675");
        public static readonly Color PlatformSide = FromHex("#D9C7A3");
        public static readonly Color MovingPlatform = FromHex("#3BA9E0");
        public static readonly Color PlayerPrimary = FromHex("#FF7A3D");
        public static readonly Color PlayerSecondary = FromHex("#FFF6E5");
        public static readonly Color Hazard = FromHex("#E8455A");
        public static readonly Color Accent = FromHex("#FFD23F");
        public static readonly Color SkyTop = FromHex("#3E8EDE");
        public static readonly Color SkyHorizon = FromHex("#BEE6FF");
        public static readonly Color SkyGround = FromHex("#6E95B8");
        public static readonly Color ShadowTint = FromHex("#2E3E5C");
        public static readonly Color KeyLight = FromHex("#FFF1D6");
        public static readonly Color UiSurface = FromHex("#1E2B44");
        public static readonly Color UiText = FromHex("#FFF9EE");

        // Human & athletic attire colors
        public static readonly Color SkinTone = FromHex("#E2A882");
        public static readonly Color SkinShadow = FromHex("#C98B66");
        public static readonly Color HairDark = FromHex("#2A211C");
        public static readonly Color EyeWhite = FromHex("#F7F9FC");
        public static readonly Color EyeIris = FromHex("#2B5D8C");
        public static readonly Color LipTone = FromHex("#B86B5E");
        public static readonly Color ShortsFabric = FromHex("#24344D");
        public static readonly Color ShortsStripe = FromHex("#FFD23F");
        public static readonly Color SneakerSole = FromHex("#F5F2EB");
        public static readonly Color SneakerAccent = FromHex("#FF7A3D");

        // Wooden slide colors
        public static readonly Color WoodPlank = FromHex("#A66A38");
        public static readonly Color WoodDark = FromHex("#6E4220");
        public static readonly Color WoodTrim = FromHex("#C98C52");

        // Space backdrop colors
        public static readonly Color SpaceVoid = FromHex("#060916");
        public static readonly Color SpaceNebulaPurple = FromHex("#8C3BFF");
        public static readonly Color SpaceNebulaCyan = FromHex("#2CE6FF");
        public static readonly Color SpaceCrimsonMoon = FromHex("#FF3B4E");
        public static readonly Color SpaceStarGold = FromHex("#FFD97D");
        public static readonly Color SpaceAmbientSky = FromHex("#3B4C8A");
        public static readonly Color SpaceAmbientEquator = FromHex("#241C47");
        public static readonly Color SpaceAmbientGround = FromHex("#121A30");

        // Level 2 gameplay & PBR colors
        public static readonly Color MudBrown = FromHex("#4A3321");
        public static readonly Color MudWet = FromHex("#2B1D12");
        public static readonly Color GoldCoin = FromHex("#FFCC33");
        public static readonly Color DiamondCyan = FromHex("#52F2FF");
        public static readonly Color MonsterArmor = FromHex("#2A2538");
        public static readonly Color MonsterEyeGlow = FromHex("#FF2942");
        public static readonly Color GateMetal = FromHex("#3B465E");
        public static readonly Color KeyGold = FromHex("#FFE066");

        // Expansion (Weapons, Doors, Puzzles, Drones, Flower & NPC)
        public static readonly Color SwordSteel = FromHex("#D6E0EB");
        public static readonly Color ShieldBronze = FromHex("#C48A47");
        public static readonly Color ShieldIron = FromHex("#4E5A6E");
        public static readonly Color FlowerRose = FromHex("#FF3E78");
        public static readonly Color FlowerLeaf = FromHex("#34C768");
        public static readonly Color GirlDress = FromHex("#F472B6");
        public static readonly Color GirlHair = FromHex("#4A2C1D");
        public static readonly Color ButtonActive = FromHex("#2BFF88");
        public static readonly Color ButtonIdle = FromHex("#FF6A2B");
        public static readonly Color DroneCore = FromHex("#FF2942");
        public static readonly Color RockGray = FromHex("#787672");
        public static readonly Color AltarGlow = FromHex("#3DE8FF");
        public static readonly Color WardrobeRoyal = FromHex("#2C5BE0");
        public static readonly Color WardrobeGold = FromHex("#F5C542");
        public static readonly Color WardrobeLeather = FromHex("#3A2A22");
        public static readonly Color HealthGreen = FromHex("#2EDB6B");
        public static readonly Color HealthYellow = FromHex("#FFD43B");
        public static readonly Color HealthRed = FromHex("#FF3344");
        public static readonly Color QuitButtonRed = FromHex("#B83244");
        public static readonly Color SilverCoin = FromHex("#DCE4F0");
        public static readonly Color ExchangeButtonBg = FromHex("#1D4E6B");

        // Character Selection & Settings UI colors
        public static readonly Color MaleKnightBlue = FromHex("#2E6FDB");
        public static readonly Color MaleKnightTrim = FromHex("#C8D8F0");
        public static readonly Color FemaleOutfitLuna = FromHex("#D9468F");
        public static readonly Color FemaleHairLuna = FromHex("#3B1F2B");
        public static readonly Color FemaleOutfitArya = FromHex("#1FA88A");
        public static readonly Color FemaleHairArya = FromHex("#C88A3B");
        public static readonly Color FemaleBadgePink = FromHex("#EC4899");
        public static readonly Color MaleBadgeBlue = FromHex("#3B82F6");
        public static readonly Color TabActiveBg = FromHex("#2E6FDB");
        public static readonly Color TabInactiveBg = FromHex("#243352");
        public static readonly Color CardSelectedBg = FromHex("#2A4A6F");
        public static readonly Color CardIdleBg = FromHex("#1A263D");
        public static readonly Color PanelOverlayDim = new Color(0.02f, 0.04f, 0.09f, 0.86f);

        private static Color FromHex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color color))
            {
                return color;
            }

            return new Color(1f, 0f, 1f, 1f);
        }
    }
}
