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
