using System;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>A checkpoint: the room being entered and what the player carried into it.</summary>
    [Serializable]
    public class SaveData
    {
        public int regionIndex;
        public int roomIndex;
        public int hp;
        public int maxHp;
        public int[] upgrades;
    }

    /// <summary>One save slot. PlayerPrefs also works in a WebGL build.</summary>
    public static class SaveGame
    {
        const string Key = "LuckyRoll.Save.v1";

        public static bool Exists => PlayerPrefs.HasKey(Key);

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
            bool fits = data != null && data.regionIndex >= 0 && data.regionIndex < LevelRules.Journey.Length;
            return fits ? data : null;
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
