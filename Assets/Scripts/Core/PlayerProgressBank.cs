using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Persistent diamond/coin/flower bank, progression level lock, and wardrobe shop items across levels.
    /// </summary>
    public static class PlayerProgressBank
    {
        private const string DiamondsKey = "SkyParkour_BankDiamonds";
        private const string CoinsKey = "SkyParkour_BankCoins";
        private const string FlowersGiftedKey = "SkyParkour_FlowersGifted";
        private const string UnlockedLevelKey = "SkyParkour_UnlockedLevel";
        private const string OwnedPrefix = "SkyParkour_WardrobeOwned_";
        private const string EquippedPrefix = "SkyParkour_WardrobeEq_";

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

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            TotalCoins += amount;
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
            PlayerPrefs.DeleteKey(DiamondsKey);
            PlayerPrefs.DeleteKey(CoinsKey);
            PlayerPrefs.DeleteKey(FlowersGiftedKey);
            PlayerPrefs.DeleteKey(UnlockedLevelKey);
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
