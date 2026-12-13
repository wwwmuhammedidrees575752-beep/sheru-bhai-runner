using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sheru
{
    // ======================================================================= Skins
    public class SkinDef
    {
        public string id, name;
        public int price;
        public Color kurta, trim, pants;
        public bool longCoat;   // sherwani / suit silhouette
        public SkinDef(string id, string name, int price, Color kurta, Color trim, Color pants, bool longCoat)
        { this.id = id; this.name = name; this.price = price; this.kurta = kurta; this.trim = trim; this.pants = pants; this.longCoat = longCoat; }
    }

    public static class Skins
    {
        public static readonly SkinDef[] All =
        {
            new SkinDef("classic",  "White Kurta",     0,     new Color(0.97f,0.97f,0.95f), new Color(0.85f,0.85f,0.8f), new Color(0.95f,0.95f,0.93f), false),
            new SkinDef("gold",     "Gold Kurta",      2000,  new Color(1f,0.78f,0.2f),     new Color(0.75f,0.45f,0.05f), new Color(0.98f,0.95f,0.85f), false),
            new SkinDef("blacksuit","Black Suit",      5000,  new Color(0.08f,0.08f,0.1f),  new Color(0.85f,0.85f,0.85f), new Color(0.06f,0.06f,0.08f), true),
            new SkinDef("sherwani", "Royal Sherwani",  10000, new Color(0.45f,0.05f,0.12f), new Color(1f,0.8f,0.3f),     new Color(0.98f,0.93f,0.8f), true),
        };

        public static SkinDef Get(string id)
        {
            foreach (var s in All) if (s.id == id) return s;
            return All[0];
        }

        public static bool Owned(string id) => SaveSystem.Data.ownedSkins.Contains(id);

        public static bool Buy(string id)
        {
            var s = Get(id);
            if (Owned(id) || !SaveSystem.SpendCoins(s.price)) return false;
            SaveSystem.Data.ownedSkins.Add(id);
            SaveSystem.Data.equippedSkin = id;
            SaveSystem.Save();
            return true;
        }

        public static void Grant(string id)
        {
            if (!Owned(id)) SaveSystem.Data.ownedSkins.Add(id);
            SaveSystem.Save();
        }

        public static void Equip(string id)
        {
            if (!Owned(id)) return;
            SaveSystem.Data.equippedSkin = id;
            SaveSystem.Save();
        }
    }

    // ======================================================================= Levels & ranks
    public static class PlayerLevel
    {
        /// <summary>XP needed to go from level n to n+1.</summary>
        public static int XpForNext(int level) => 120 + (level - 1) * 80;

        public static void FromXp(int xp, out int level, out int intoLevel, out int needed)
        {
            level = 1;
            intoLevel = xp;
            needed = XpForNext(level);
            while (intoLevel >= needed && level < 999)
            {
                intoLevel -= needed;
                level++;
                needed = XpForNext(level);
            }
        }

        public static int Level => Calc(SaveSystem.Data.xp);
        static int Calc(int xp) { FromXp(xp, out int l, out _, out _); return l; }

        /// <summary>Adds XP and returns how many levels were gained. Each level-up also pays coins.</summary>
        public static int AddXp(int amount)
        {
            int before = Level;
            SaveSystem.Data.xp += Mathf.Max(0, amount);
            int gained = Level - before;
            if (gained > 0) SaveSystem.Data.coins += gained * 250;
            SaveSystem.Save();
            return gained;
        }
    }

    public static class Ranks
    {
        public static int IndexFor(int score)
        {
            int idx = 0;
            for (int i = 0; i < GameConfig.RankThresholds.Length; i++)
                if (score >= GameConfig.RankThresholds[i]) idx = i;
            return idx;
        }
        public static string TitleFor(int score) => GameConfig.RankTitles[IndexFor(score)];
        public static string Current => TitleFor(SaveSystem.Data.bestScore);
        public static int NextThreshold(int score)
        {
            int i = IndexFor(score);
            return i + 1 < GameConfig.RankThresholds.Length ? GameConfig.RankThresholds[i + 1] : -1;
        }
    }

    // ======================================================================= Daily login (7 days)
    public static class DailyLogin
    {
        public static bool CanClaim => SaveSystem.Data.lastClaimDay != SaveSystem.Today;

        /// <summary>Day (1..7) that will be paid if the player claims now.</summary>
        public static int PendingDay
        {
            get
            {
                var d = SaveSystem.Data;
                if (!CanClaim) return d.loginStreak;
                bool consecutive = d.lastClaimDay == SaveSystem.Yesterday;
                int next = consecutive ? d.loginStreak + 1 : 1;
                return next > 7 ? 1 : next;
            }
        }

        public static int Claim()
        {
            if (!CanClaim) return 0;
            int day = PendingDay;
            int reward = GameConfig.LoginRewards[day - 1];
            var d = SaveSystem.Data;
            d.loginStreak = day;
            d.lastClaimDay = SaveSystem.Today;
            d.coins += reward;
            SaveSystem.Save();
            return reward;
        }
    }

    // ======================================================================= Daily missions
    public enum MissionType { CoinsInRun, DistanceInRun, Jumps, Slides, ChappalsDodged, PlayRuns, ScoreInRun, DoubleJumps }

    public static class Missions
    {
        public static List<MissionState> Current
        {
            get { EnsureToday(); return SaveSystem.Data.missions; }
        }

        public static void EnsureToday()
        {
            var d = SaveSystem.Data;
            if (d.missionsDay == SaveSystem.Today && d.missions.Count == 3) return;

            int level = PlayerLevel.Level;
            var rng = new System.Random(SaveSystem.Today.GetHashCode() ^ 0x5E7);
            var pool = new List<MissionType>((MissionType[])Enum.GetValues(typeof(MissionType)));
            d.missions.Clear();
            for (int i = 0; i < 3; i++)
            {
                int pick = rng.Next(pool.Count);
                var type = pool[pick];
                pool.RemoveAt(pick);
                float scale = 1f + Mathf.Min(level, 30) * 0.08f;
                int target = Mathf.RoundToInt(BaseTarget(type) * scale);
                d.missions.Add(new MissionState
                {
                    type = (int)type,
                    target = Mathf.Max(1, target),
                    progress = 0,
                    rewardCoins = 150 + i * 75 + level * 5,
                    claimed = false
                });
            }
            d.missionsDay = SaveSystem.Today;
            SaveSystem.Save();
        }

        static int BaseTarget(MissionType t)
        {
            switch (t)
            {
                case MissionType.CoinsInRun: return 60;
                case MissionType.DistanceInRun: return 800;
                case MissionType.Jumps: return 40;
                case MissionType.Slides: return 15;
                case MissionType.ChappalsDodged: return 10;
                case MissionType.PlayRuns: return 5;
                case MissionType.ScoreInRun: return 1500;
                case MissionType.DoubleJumps: return 10;
            }
            return 10;
        }

        public static bool IsPerRun(MissionType t) =>
            t == MissionType.CoinsInRun || t == MissionType.DistanceInRun || t == MissionType.ScoreInRun;

        public static string Describe(MissionState m)
        {
            switch ((MissionType)m.type)
            {
                case MissionType.CoinsInRun: return $"Collect {m.target} coins in one run";
                case MissionType.DistanceInRun: return $"Run {m.target} m in one run";
                case MissionType.Jumps: return $"Jump {m.target} times";
                case MissionType.Slides: return $"Slide {m.target} times";
                case MissionType.ChappalsDodged: return $"Dodge {m.target} flying chappals";
                case MissionType.PlayRuns: return $"Play {m.target} runs";
                case MissionType.ScoreInRun: return $"Score {m.target} in one run";
                case MissionType.DoubleJumps: return $"Double jump {m.target} times";
            }
            return "?";
        }

        /// <summary>Report a counter. Per-run missions take the best single value, others accumulate.</summary>
        public static void Report(MissionType type, int value)
        {
            bool changed = false;
            foreach (var m in Current)
            {
                if (m.type != (int)type || m.claimed || m.progress >= m.target) continue;
                int before = m.progress;
                m.progress = IsPerRun(type) ? Mathf.Max(m.progress, value) : m.progress + value;
                m.progress = Mathf.Min(m.progress, m.target);
                changed |= m.progress != before;
            }
            if (changed) SaveSystem.Save();
        }

        public static bool AnyClaimable
        {
            get
            {
                foreach (var m in Current) if (!m.claimed && m.progress >= m.target) return true;
                return false;
            }
        }

        public static int Claim(int index)
        {
            var m = Current[index];
            if (m.claimed || m.progress < m.target) return 0;
            m.claimed = true;
            SaveSystem.Data.coins += m.rewardCoins;
            SaveSystem.Save();
            PlayerLevel.AddXp(60);
            return m.rewardCoins;
        }
    }
}
