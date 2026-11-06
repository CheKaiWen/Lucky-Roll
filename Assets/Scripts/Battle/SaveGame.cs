using System;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>A run left part-way: the floor being entered and everything carried into it.</summary>
    [Serializable]
    public class SaveData
    {
        public int levelIndex;
        public int floor;
        public int style;
        public int hp;
        public int maxHp;
        public int coins;
        public int freeRerolls;
        public float charge;
        public int[] upgrades;
        public int[] enhanced;

        public bool endless;
        public int stagesCleared;
        public int score;
        public int[] endlessOrder;
        public int endlessPosition;
    }

    /// <summary>
    /// One run in progress, which a death deletes, plus the levels cleared and the endless records.
    /// PlayerPrefs also works in a WebGL build.
    /// </summary>
    public static class SaveGame
    {
        const string Key = "LuckyRoll.Save.v4";
        const string ClearedKey = "LuckyRoll.Cleared.";
        const string BestScoreKey = "LuckyRoll.Endless.Score";
        const string BestStagesKey = "LuckyRoll.Endless.Stages";

        public static bool Exists => PlayerPrefs.HasKey(Key);
        public static int BestScore => PlayerPrefs.GetInt(BestScoreKey, 0);
        public static int BestStages => PlayerPrefs.GetInt(BestStagesKey, 0);

        public static void Write(SaveData data)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        /// <summary>The saved run, or null if there is none or it no longer fits the game.</summary>
        public static SaveData Load()
        {
            if (!Exists) return null;

            SaveData data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
            bool fits = data != null && data.levelIndex >= 0 && data.levelIndex < LevelRules.Levels.Length;
            return fits ? data : null;
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        public static bool IsCleared(LevelRules level) => IsCleared(level.id);

        public static bool IsCleared(string levelId) => PlayerPrefs.GetInt(ClearedKey + levelId, 0) == 1;

        public static void MarkCleared(LevelRules level)
        {
            PlayerPrefs.SetInt(ClearedKey + level.id, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Keeps the best endless result. Returns true if this score beat the record.</summary>
        public static bool RecordEndless(int score, int stages)
        {
            bool record = score > BestScore;
            if (record) PlayerPrefs.SetInt(BestScoreKey, score);
            if (stages > BestStages) PlayerPrefs.SetInt(BestStagesKey, stages);
            PlayerPrefs.Save();
            return record;
        }
    }
}
