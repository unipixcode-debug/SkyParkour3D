using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Persistent diamond/coin/flower bank, progression level lock, and wardrobe shop items across levels.
    /// </summary>
    public static class PlayerProgressBank
    {
        private const string GemsKey = "SkyParkour_BankGems";
        private const string DiamondsKey = "SkyParkour_BankDiamonds";
        private const string CoinsKey = "SkyParkour_BankCoins";
        private const string SilversKey = "SkyParkour_BankSilvers";
        private const string FlowersGiftedKey = "SkyParkour_FlowersGifted";
        private const string UnlockedLevelKey = "SkyParkour_UnlockedLevel";
        private const string BonusLivesKey = "SkyParkour_BonusLives";
        private const string OwnedPrefix = "SkyParkour_WardrobeOwned_";
        private const string EquippedPrefix = "SkyParkour_WardrobeEq_";

        public const int GemExchangeCost = 20;
        public const int GoldExchangeCost = 5;
        public const int SilverExchangeCost = 10;
        public const int MaxBonusLives = 10;

        /// <summary>
        /// In-memory flag so auto-advancing from Level N -> N+1 starts running seamlessly without stopping on the title screen.
        /// </summary>
        public static bool AutoStartNextScene { get; set; }

        public static int TotalGems
        {
            get => PlayerPrefs.GetInt(GemsKey, 0);
            private set
            {
                PlayerPrefs.SetInt(GemsKey, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static int TotalDiamonds
        {
            get => PlayerPrefs.GetInt(DiamondsKey, 0);
            private set
            {
                PlayerPrefs.SetInt(DiamondsKey, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static int TotalCoins
        {
            get => PlayerPrefs.GetInt(CoinsKey, 0);
            private set
            {
                PlayerPrefs.SetInt(CoinsKey, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static int TotalSilvers
        {
            get => PlayerPrefs.GetInt(SilversKey, 0);
            private set
            {
                PlayerPrefs.SetInt(SilversKey, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static int BonusLives
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(BonusLivesKey, 0), 0, MaxBonusLives);
            private set
            {
                PlayerPrefs.SetInt(BonusLivesKey, Mathf.Clamp(value, 0, MaxBonusLives));
                PlayerPrefs.Save();
            }
        }

        public static bool AddLevelClearBonusLife()
        {
            if (BonusLives >= MaxBonusLives) return false;
            BonusLives += 1;
            return true;
        }

        public static int FlowersGifted
        {
            get => PlayerPrefs.GetInt(FlowersGiftedKey, 0);
            private set
            {
                PlayerPrefs.SetInt(FlowersGiftedKey, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static int HighestUnlockedLevel
        {
            get => PlayerPrefs.GetInt(UnlockedLevelKey, 0);
            private set
            {
                PlayerPrefs.SetInt(UnlockedLevelKey, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static bool IsLevelUnlocked(int buildIndex) => buildIndex <= 0 || buildIndex <= HighestUnlockedLevel;

        public static void UnlockUpToLevel(int buildIndex)
        {
            if (buildIndex > HighestUnlockedLevel)
            {
                HighestUnlockedLevel = buildIndex;
            }
        }

        public static void AddDiamonds(int amount)
        {
            if (amount <= 0) return;
            TotalDiamonds += amount;
        }

        public static bool TrySpendDiamonds(int cost)
        {
            if (cost <= 0) return true;
            if (TotalDiamonds < cost) return false;
            TotalDiamonds -= cost;
            return true;
        }

        public static void AddGems(int amount)
        {
            if (amount <= 0) return;
            TotalGems += amount;
        }

        public static bool TrySpendGems(int cost)
        {
            if (cost <= 0) return true;
            if (TotalGems < cost) return false;
            TotalGems -= cost;
            return true;
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            TotalCoins += amount;
        }

        public static bool TrySpendCoins(int cost)
        {
            if (cost <= 0) return true;
            if (TotalCoins < cost) return false;
            TotalCoins -= cost;
            return true;
        }

        public static void AddSilvers(int amount)
        {
            if (amount <= 0) return;
            TotalSilvers += amount;
        }

        public static bool TrySpendSilvers(int cost)
        {
            if (cost <= 0) return true;
            if (TotalSilvers < cost) return false;
            TotalSilvers -= cost;
            return true;
        }

        public static bool TryExchangeGemsForDiamond()
        {
            if (!TrySpendGems(GemExchangeCost)) return false;
            AddDiamonds(1);
            return true;
        }

        public static bool TryExchangeGoldForDiamond()
        {
            if (!TrySpendCoins(GoldExchangeCost)) return false;
            AddDiamonds(1);
            return true;
        }

        public static bool TryExchangeSilverForDiamond()
        {
            if (!TrySpendSilvers(SilverExchangeCost)) return false;
            AddDiamonds(1);
            return true;
        }

        public static void MarkFlowerGifted()
        {
            FlowersGifted += 1;
        }

        public static bool IsWardrobeOwned(string slot) => PlayerPrefs.GetInt(OwnedPrefix + slot, 0) == 1;

        public static bool IsWardrobeEquipped(string slot) => IsWardrobeOwned(slot) && PlayerPrefs.GetInt(EquippedPrefix + slot, 0) == 1;

        public static bool HasAnyWardrobeItem()
        {
            return IsWardrobeOwned("hat") || IsWardrobeOwned("outfit") || IsWardrobeOwned("pants") || IsWardrobeOwned("boots");
        }

        public static bool BuyOrToggleWardrobe(string slot, int cost, out bool justBought)
        {
            justBought = false;
            if (string.IsNullOrEmpty(slot)) return false;

            if (!IsWardrobeOwned(slot))
            {
                if (!TrySpendDiamonds(cost))
                {
                    return false;
                }
                PlayerPrefs.SetInt(OwnedPrefix + slot, 1);
                PlayerPrefs.SetInt(EquippedPrefix + slot, 1);
                PlayerPrefs.Save();
                justBought = true;
                return true;
            }

            bool next = !IsWardrobeEquipped(slot);
            PlayerPrefs.SetInt(EquippedPrefix + slot, next ? 1 : 0);
            PlayerPrefs.Save();
            return true;
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(GemsKey);
            PlayerPrefs.DeleteKey(DiamondsKey);
            PlayerPrefs.DeleteKey(CoinsKey);
            PlayerPrefs.DeleteKey(SilversKey);
            PlayerPrefs.DeleteKey(FlowersGiftedKey);
            PlayerPrefs.DeleteKey(UnlockedLevelKey);
            PlayerPrefs.DeleteKey(BonusLivesKey);
            string[] slots = { "hat", "outfit", "pants", "boots" };
            for (int i = 0; i < slots.Length; i++)
            {
                PlayerPrefs.DeleteKey(OwnedPrefix + slots[i]);
                PlayerPrefs.DeleteKey(EquippedPrefix + slots[i]);
            }
            PlayerPrefs.Save();
        }
    }
}
