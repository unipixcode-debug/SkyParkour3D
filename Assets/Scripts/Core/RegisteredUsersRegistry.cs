using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkyParkour
{
    [Serializable]
    public class RegisteredUserRecord
    {
        public string UserId;
        public string Username;
        public string Provider;
        public int HighestLevel;
        public int Diamonds;
        public string Alliance;
        public string RegisteredAt;
    }

    [Serializable]
    public class RegisteredUsersListWrapper
    {
        public List<RegisteredUserRecord> Users = new List<RegisteredUserRecord>();
    }

    /// <summary>
    /// Local + UGS-ready registry of signed-in / registered players for the Unipixcode Admin Panel.
    /// </summary>
    public static class RegisteredUsersRegistry
    {
        private const string RegistryKey = "SkyParkour_RegisteredUsersJson";
        private const string LocalUserIdKey = "SkyParkour_LocalUserId";

        public static List<RegisteredUserRecord> GetAllUsers()
        {
            EnsureLocalPlayerRegistered();
            string json = PlayerPrefs.GetString(RegistryKey, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                return new List<RegisteredUserRecord>();
            }
            var wrapper = JsonUtility.FromJson<RegisteredUsersListWrapper>(json);
            return wrapper != null && wrapper.Users != null ? wrapper.Users : new List<RegisteredUserRecord>();
        }

        public static void EnsureLocalPlayerRegistered(string username = null, string provider = "Misafir")
        {
            string uid = PlayerPrefs.GetString(LocalUserIdKey, string.Empty);
            if (string.IsNullOrEmpty(uid))
            {
                uid = "USR-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
                PlayerPrefs.SetString(LocalUserIdKey, uid);
            }

            string json = PlayerPrefs.GetString(RegistryKey, string.Empty);
            RegisteredUsersListWrapper wrapper = string.IsNullOrEmpty(json)
                ? new RegisteredUsersListWrapper()
                : (JsonUtility.FromJson<RegisteredUsersListWrapper>(json) ?? new RegisteredUsersListWrapper());
            if (wrapper.Users == null) wrapper.Users = new List<RegisteredUserRecord>();

            RegisteredUserRecord existing = null;
            for (int i = 0; i < wrapper.Users.Count; i++)
            {
                if (wrapper.Users[i].UserId == uid)
                {
                    existing = wrapper.Users[i];
                    break;
                }
            }

            if (existing == null)
            {
                existing = new RegisteredUserRecord
                {
                    UserId = uid,
                    Username = string.IsNullOrWhiteSpace(username) ? "Oyuncu_" + uid.Substring(4, 4) : username.Trim(),
                    Provider = string.IsNullOrWhiteSpace(provider) ? "Misafir" : provider,
                    RegisteredAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
                };
                wrapper.Users.Add(existing);
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(username)) existing.Username = username.Trim();
                if (!string.IsNullOrWhiteSpace(provider)) existing.Provider = provider;
            }

            existing.HighestLevel = PlayerProgressBank.HighestUnlockedLevel + 1;
            existing.Diamonds = PlayerProgressBank.TotalDiamonds;
            existing.Alliance = PlayerPrefs.GetString("SkyParkour_AllianceName", "-");
            if (string.IsNullOrEmpty(existing.Alliance)) existing.Alliance = "-";

            PlayerPrefs.SetString(RegistryKey, JsonUtility.ToJson(wrapper));
            PlayerPrefs.Save();
        }

        public static List<RegisteredUserRecord> SearchUsers(string query)
        {
            List<RegisteredUserRecord> all = GetAllUsers();
            if (string.IsNullOrWhiteSpace(query)) return all;

            string q = query.Trim().ToLowerInvariant();
            var matches = new List<RegisteredUserRecord>();
            for (int i = 0; i < all.Count; i++)
            {
                var u = all[i];
                if ((u.Username != null && u.Username.ToLowerInvariant().Contains(q))
                    || (u.UserId != null && u.UserId.ToLowerInvariant().Contains(q))
                    || (u.Provider != null && u.Provider.ToLowerInvariant().Contains(q))
                    || (u.Alliance != null && u.Alliance.ToLowerInvariant().Contains(q)))
                {
                    matches.Add(u);
                }
            }
            return matches;
        }
    }
}
