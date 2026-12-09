using System;
using UnityEngine;

namespace SkyParkour
{
    public enum CharacterGender
    {
        Male = 0,
        Female = 1
    }

    public enum CharacterPresetId
    {
        MaleScout = 0,
        MaleKnight = 1,
        FemaleRanger = 2,
        FemaleValkyrie = 3
    }

    public readonly struct CharacterPresetInfo
    {
        public readonly CharacterPresetId Id;
        public readonly CharacterGender Gender;
        public readonly string DisplayName;
        public readonly string RoleTitle;
        public readonly Color PrimaryColor;
        public readonly Color SecondaryColor;
        public readonly Color HairColor;
        public readonly string ResourceModelPath;

        public CharacterPresetInfo(
            CharacterPresetId id,
            CharacterGender gender,
            string displayName,
            string roleTitle,
            Color primaryColor,
            Color secondaryColor,
            Color hairColor,
            string resourceModelPath)
        {
            Id = id;
            Gender = gender;
            DisplayName = displayName;
            RoleTitle = roleTitle;
            PrimaryColor = primaryColor;
            SecondaryColor = secondaryColor;
            HairColor = hairColor;
            ResourceModelPath = resourceModelPath;
        }
    }

    /// <summary>
    /// Persistent PlayerPrefs settings and male/female character preset selection across all levels.
    /// </summary>
    public static class PlayerSettingsBank
    {
        private const string SelectedCharacterKey = "SkyParkour_SelectedCharacter";
        private const string MusicVolKey = "SkyParkour_Set_MusicVol";
        private const string SfxVolKey = "SkyParkour_Set_SfxVol";
        private const string CamSensKey = "SkyParkour_Set_CamSens";
        private const string InvertYKey = "SkyParkour_Set_InvertY";
        private const string QualityKey = "SkyParkour_Set_Quality";

        public static readonly CharacterPresetInfo[] Presets =
        {
            new CharacterPresetInfo(
                CharacterPresetId.MaleScout,
                CharacterGender.Male,
                "AERO",
                "Gök Parkurcusu",
                Palette.PlayerPrimary,
                Palette.PlayerSecondary,
                Palette.HairDark,
                "Characters/Male_01"),
            new CharacterPresetInfo(
                CharacterPresetId.MaleKnight,
                CharacterGender.Male,
                "KAAN",
                "Yıldız Şövalyesi",
                Palette.MaleKnightBlue,
                Palette.MaleKnightTrim,
                Palette.HairDark,
                "Characters/Male_02"),
            new CharacterPresetInfo(
                CharacterPresetId.FemaleRanger,
                CharacterGender.Female,
                "LUNA",
                "Kozmik Akıncı",
                Palette.FemaleOutfitLuna,
                Palette.Accent,
                Palette.FemaleHairLuna,
                "Characters/Female_01"),
            new CharacterPresetInfo(
                CharacterPresetId.FemaleValkyrie,
                CharacterGender.Female,
                "ARYA",
                "Gök Valkürü",
                Palette.FemaleOutfitArya,
                Palette.WardrobeGold,
                Palette.FemaleHairArya,
                "Characters/Female_02")
        };

        public static event Action<CharacterPresetId> CharacterChanged;
        public static event Action SettingsChanged;

        public static CharacterPresetId SelectedCharacter
        {
            get
            {
                int raw = PlayerPrefs.GetInt(SelectedCharacterKey, (int)CharacterPresetId.MaleScout);
                if (raw < 0 || raw >= Presets.Length) return CharacterPresetId.MaleScout;
                return (CharacterPresetId)raw;
            }
            set
            {
                int clamped = Mathf.Clamp((int)value, 0, Presets.Length - 1);
                PlayerPrefs.SetInt(SelectedCharacterKey, clamped);
                PlayerPrefs.Save();
                CharacterChanged?.Invoke((CharacterPresetId)clamped);
            }
        }

        public static CharacterGender SelectedGender => GetPreset(SelectedCharacter).Gender;

        public static float MusicVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolKey, 0.65f));
            set
            {
                PlayerPrefs.SetFloat(MusicVolKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                SettingsChanged?.Invoke();
            }
        }

        public static float SfxVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolKey, 0.85f));
            set
            {
                PlayerPrefs.SetFloat(SfxVolKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                SettingsChanged?.Invoke();
            }
        }

        public static float CameraSensitivity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(CamSensKey, 1.0f), 0.4f, 2.0f);
            set
            {
                PlayerPrefs.SetFloat(CamSensKey, Mathf.Clamp(value, 0.4f, 2.0f));
                PlayerPrefs.Save();
                SettingsChanged?.Invoke();
            }
        }

        public static bool InvertCameraY
        {
            get => PlayerPrefs.GetInt(InvertYKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(InvertYKey, value ? 1 : 0);
                PlayerPrefs.Save();
                SettingsChanged?.Invoke();
            }
        }

        public static int QualityLevelIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, 1), 0, 2);
            set
            {
                PlayerPrefs.SetInt(QualityKey, Mathf.Clamp(value, 0, 2));
                PlayerPrefs.Save();
                SettingsChanged?.Invoke();
            }
        }

        public static CharacterPresetInfo GetPreset(CharacterPresetId id)
        {
            int idx = (int)id;
            if (idx < 0 || idx >= Presets.Length) return Presets[0];
            return Presets[idx];
        }

        public static void ResetSettingsToDefaults()
        {
            PlayerPrefs.SetFloat(MusicVolKey, 0.65f);
            PlayerPrefs.SetFloat(SfxVolKey, 0.85f);
            PlayerPrefs.SetFloat(CamSensKey, 1.0f);
            PlayerPrefs.SetInt(InvertYKey, 0);
            PlayerPrefs.SetInt(QualityKey, 1);
            PlayerPrefs.Save();
            SettingsChanged?.Invoke();
        }
    }
}
