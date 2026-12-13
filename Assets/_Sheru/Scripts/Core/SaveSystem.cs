using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sheru
{
    [Serializable]
    public class MissionState
    {
        public int type;        // MissionType
        public int target;
        public int progress;
        public int rewardCoins;
        public bool claimed;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;

        public int coins;
        public int bestScore;
        public int xp;
        public int totalRuns;

        public List<string> ownedSkins = new List<string> { "classic" };
        public string equippedSkin = "classic";

        // 7-day login reward
        public string lastClaimDay = "";
        public int loginStreak;          // 1..7, day of the cycle that was last claimed

        // Daily missions
        public string missionsDay = "";
        public List<MissionState> missions = new List<MissionState>();

        // Rewarded "100 free coins" limit
        public string freeCoinsDay = "";
        public int freeCoinsUsed;

        // Purchases (re-applied from the store on every launch too)
        public bool removeAds;
        public bool vip;
        public bool starterBought;

        // Ads pacing
        public int runsSinceInterstitial;

        // Settings
        public bool musicOn = true;
        public bool sfxOn = true;
        public bool askedPlayGames;
    }

    /// <summary>JSON save in PlayerPrefs. Small, robust and works on Android & iOS without file permissions.</summary>
    public static class SaveSystem
    {
        const string Key = "sheru_save_v1";
        static SaveData _data;

        public static SaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static event Action Changed;

        public static void Load()
        {
            try
            {
                string json = PlayerPrefs.GetString(Key, "");
                _data = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Corrupt save, starting fresh: " + e.Message);
                _data = new SaveData();
            }
            if (_data.ownedSkins == null) _data.ownedSkins = new List<string>();
            if (!_data.ownedSkins.Contains("classic")) _data.ownedSkins.Add("classic");
            if (_data.missions == null) _data.missions = new List<MissionState>();
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void AddCoins(int amount)
        {
            Data.coins = Mathf.Max(0, Data.coins + amount);
            Save();
        }

        public static bool SpendCoins(int amount)
        {
            if (Data.coins < amount) return false;
            Data.coins -= amount;
            Save();
            return true;
        }

        public static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        public static string Yesterday => DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
    }
}
