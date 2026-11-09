using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Where everything that outlasts a run is kept: talents, shards, cleared lands, records, the
    /// language and a run left part-way.
    ///
    /// On the web, Unity files its PlayerPrefs in a browser folder named after the page's address, and
    /// itch.io serves every new upload from a new address, so after each update a returning player would
    /// find nothing. The web build therefore keeps progress in the browser's localStorage under names
    /// that never change, and still writes PlayerPrefs as a second copy. The first time a version with
    /// this store runs, it gathers what older uploads left in their PlayerPrefs folders.
    ///
    /// In the editor, on other platforms and when a browser blocks storage, it is plain PlayerPrefs.
    /// </summary>
    public static class SaveStore
    {
        /// <summary>The browser's own store, or a stand-in for one in tests.</summary>
        public interface IBrowserStore
        {
            /// <summary>The value kept under a name, or null if there is none.</summary>
            string Get(string name);

            /// <summary>Keeps a value. Returns false if the browser refused it.</summary>
            bool Set(string name, string value);

            void Remove(string name);
        }

        /// <summary>Every key the game keeps starts with this, which tells its values from other games'.</summary>
        public const string GamePrefix = "LuckyRoll.";

        /// <summary>
        /// The front of every name in localStorage. itch.io runs all its web games from one address, so
        /// they share one localStorage; this keeps the game's names apart from theirs.
        /// </summary>
        public const string StorePrefix = "LuckyRoll.Store/";

        /// <summary>Set once older saves have been gathered, so it happens only once.</summary>
        public const string GatheredName = StorePrefix + "gathered";

        // Kept by the older Unity versions that ran before this store: the language, which only the
        // most recent copy decides, and every other number, where the best copy wins.
        const string LanguageKey = GamePrefix + "Language";

        static bool started;
        static IBrowserStore store;
        static bool overridden;
        static IBrowserStore testStore;
        static string testFolder;

        /// <summary>True when progress is kept in the browser's fixed store rather than only in PlayerPrefs.</summary>
        public static bool UsesBrowserStore => Store != null;

        public static int GetInt(string key, int fallback = 0)
        {
            IBrowserStore browser = Store;
            if (browser == null) return PlayerPrefs.GetInt(key, fallback);

            string text = browser.Get(StorePrefix + key);
            return text != null && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                ? value
                : fallback;
        }

        public static void SetInt(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            Keep(key, value.ToString(CultureInfo.InvariantCulture));
        }

        public static string GetString(string key, string fallback = "")
        {
            IBrowserStore browser = Store;
            if (browser == null) return PlayerPrefs.GetString(key, fallback);

            return browser.Get(StorePrefix + key) ?? fallback;
        }

        public static void SetString(string key, string value)
        {
            PlayerPrefs.SetString(key, value);
            Keep(key, value);
        }

        public static bool HasKey(string key)
        {
            IBrowserStore browser = Store;
            return browser != null ? browser.Get(StorePrefix + key) != null : PlayerPrefs.HasKey(key);
        }

        public static void DeleteKey(string key)
        {
            PlayerPrefs.DeleteKey(key);
            Store?.Remove(StorePrefix + key);
        }

        /// <summary>Writes the PlayerPrefs copy out. The browser store is written the moment a value is set.</summary>
        public static void Save() => PlayerPrefs.Save();

        /// <summary>
        /// For tests: a stand-in for the browser's store and a folder laid out like the browser's
        /// PlayerPrefs folders, used from the next read. Null for both goes back to the normal store.
        /// </summary>
        public static void UseForTests(IBrowserStore browser, string playerPrefsFolders)
        {
            overridden = browser != null || playerPrefsFolders != null;
            testStore = browser;
            testFolder = playerPrefsFolders;
            started = false;
            store = null;
        }

        static IBrowserStore Store
        {
            get
            {
                if (!started) Start();
                return store;
            }
        }

        static void Start()
        {
            started = true;
            store = overridden ? testStore : BrowserStorage.Open();
            if (store == null || store.Get(GatheredName) != null) return;

            string folders = overridden ? testFolder : BrowserStorage.PlayerPrefsFolders;
            Dictionary<string, string> found = GatherOlderSaves(folders, out int copies);
            bool kept = true;
            foreach (KeyValuePair<string, string> pair in found)
            {
                CopyIntoPlayerPrefs(pair.Key, pair.Value);
                kept = kept && store.Set(StorePrefix + pair.Key, pair.Value);
            }

            if (!kept || !store.Set(GatheredName, DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)))
            {
                // The browser refused: keep to PlayerPrefs, which holds everything that was gathered.
                Debug.LogWarning("SaveStore: the browser refused to keep progress, using PlayerPrefs only");
                store = null;
            }

            PlayerPrefs.Save();
            if (copies > 0) Debug.Log($"SaveStore: kept {found.Count} values from {copies} earlier copies of the game");
        }

        /// <summary>Writes a value to the browser store, and stops using it if the browser refuses.</summary>
        static void Keep(string key, string value)
        {
            IBrowserStore browser = Store;
            if (browser == null || browser.Set(StorePrefix + key, value)) return;

            // PlayerPrefs has a full copy of everything, so it can take over for the rest of the session.
            Debug.LogWarning("SaveStore: the browser refused to keep progress, using PlayerPrefs only");
            store = null;
        }

        static void CopyIntoPlayerPrefs(string key, string value)
        {
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) && !IsTextKey(key))
                PlayerPrefs.SetInt(key, number);
            else
                PlayerPrefs.SetString(key, value);
        }

        // A run left part-way is a JSON string; everything else the game keeps is a number.
        static bool IsTextKey(string key) => key.StartsWith(GamePrefix + "Save.", StringComparison.Ordinal);

        /// <summary>
        /// Reads every PlayerPrefs file in the folders under <paramref name="root"/> that the game wrote,
        /// and joins them: each number at its best, so no talent, shard or cleared land is lost, while the
        /// language and a run left part-way come only from the most recent copy, so an old run that was
        /// since finished does not come back.
        /// </summary>
        public static Dictionary<string, string> GatherOlderSaves(string root, out int copies)
        {
            var joined = new Dictionary<string, string>();
            copies = 0;
            if (string.IsNullOrEmpty(root)) return joined;

            var saves = new List<(DateTime written, Dictionary<string, object> values)>();
            try
            {
                if (!Directory.Exists(root)) return joined;
                foreach (string folder in Directory.GetDirectories(root))
                {
                    string path = Path.Combine(folder, "PlayerPrefs");
                    if (!File.Exists(path)) continue;

                    Dictionary<string, object> values = ReadPlayerPrefs(File.ReadAllBytes(path));
                    bool ours = false;
                    foreach (string key in values.Keys) ours |= key.StartsWith(GamePrefix, StringComparison.Ordinal);
                    if (ours) saves.Add((WrittenAt(path), values));
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning("SaveStore: could not read older saves: " + error.Message);
            }

            if (saves.Count == 0) return joined;
            copies = saves.Count;
            saves.Sort((a, b) => a.written.CompareTo(b.written));

            foreach (var save in saves)
            {
                foreach (KeyValuePair<string, object> pair in save.values)
                {
                    if (!(pair.Value is int number)) continue;
                    if (!pair.Key.StartsWith(GamePrefix, StringComparison.Ordinal)) continue;

                    // Oldest first, so the most recent copy that chose a language has the last word.
                    bool better = pair.Key == LanguageKey || !joined.TryGetValue(pair.Key, out string kept) ||
                        number > int.Parse(kept, CultureInfo.InvariantCulture);
                    if (better) joined[pair.Key] = number.ToString(CultureInfo.InvariantCulture);
                }
            }

            foreach (KeyValuePair<string, object> pair in saves[saves.Count - 1].values)
            {
                if (pair.Value is string text && pair.Key.StartsWith(GamePrefix, StringComparison.Ordinal))
                    joined[pair.Key] = text;
            }

            return joined;
        }

        static DateTime WrittenAt(string path)
        {
            try
            {
                return File.GetLastWriteTimeUtc(path);
            }
            catch (Exception)
            {
                return DateTime.MinValue;
            }
        }

        /// <summary>
        /// The keys and values in one of Unity's web PlayerPrefs files: "UnityPrf" and eight more header
        /// bytes, then for each key its length and text, a tag, and the value. Tag FE is a 4-byte int,
        /// FD a 4-byte float, 80 a string with a 4-byte length, and below 80 a string of that length.
        /// Reading stops quietly at anything else, so a damaged or unfamiliar file gives what it can.
        /// </summary>
        public static Dictionary<string, object> ReadPlayerPrefs(byte[] bytes)
        {
            var values = new Dictionary<string, object>();
            const string Signature = "UnityPrf";
            const int HeaderLength = 16;
            if (bytes == null || bytes.Length < HeaderLength) return values;
            for (int i = 0; i < Signature.Length; i++)
                if (bytes[i] != Signature[i]) return values;

            int at = HeaderLength;
            while (at < bytes.Length)
            {
                if (!ReadText(bytes, ref at, out string key) || at >= bytes.Length) break;

                byte tag = bytes[at];
                if (tag == 0xFE)
                {
                    at++;
                    if (!ReadInt(bytes, ref at, out int number)) break;
                    values[key] = number;
                }
                else if (tag == 0xFD)
                {
                    at++;
                    if (!ReadInt(bytes, ref at, out int raw)) break;
                    values[key] = BitConverter.ToSingle(BitConverter.GetBytes(raw), 0);
                }
                else if (tag <= 0x80)
                {
                    if (!ReadText(bytes, ref at, out string text)) break;
                    values[key] = text;
                }
                else
                {
                    break;
                }
            }

            return values;
        }

        static bool ReadText(byte[] bytes, ref int at, out string text)
        {
            text = null;
            if (at >= bytes.Length) return false;

            int length = bytes[at++];
            if (length == 0x80)
            {
                if (!ReadInt(bytes, ref at, out length)) return false;
            }
            else if (length > 0x80)
            {
                return false;
            }

            if (length < 0 || length > bytes.Length - at) return false;
            text = Encoding.UTF8.GetString(bytes, at, length);
            at += length;
            return true;
        }

        static bool ReadInt(byte[] bytes, ref int at, out int value)
        {
            value = 0;
            if (bytes.Length - at < 4) return false;

            value = bytes[at] | bytes[at + 1] << 8 | bytes[at + 2] << 16 | bytes[at + 3] << 24;
            at += 4;
            return true;
        }

        /// <summary>The page's localStorage, through Assets/Plugins/WebGL/LuckyStorage.jslib.</summary>
        sealed class BrowserStorage : IBrowserStore
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            [DllImport("__Internal")] static extern int LuckyStorage_Available();
            [DllImport("__Internal")] static extern string LuckyStorage_Get(string name);
            [DllImport("__Internal")] static extern int LuckyStorage_Set(string name, string value);
            [DllImport("__Internal")] static extern void LuckyStorage_Remove(string name);

            /// <summary>Unity mounts the browser's saved files here, every older upload's folder included.</summary>
            public const string PlayerPrefsFolders = "/idbfs";

            public static IBrowserStore Open()
            {
                try
                {
                    return LuckyStorage_Available() == 1 ? new BrowserStorage() : null;
                }
                catch (Exception error)
                {
                    Debug.LogWarning("SaveStore: no browser storage: " + error.Message);
                    return null;
                }
            }

            public string Get(string name) => LuckyStorage_Get(name);
            public bool Set(string name, string value) => LuckyStorage_Set(name, value) == 1;
            public void Remove(string name) => LuckyStorage_Remove(name);
#else
            public const string PlayerPrefsFolders = null;

            public static IBrowserStore Open() => null;

            public string Get(string name) => null;
            public bool Set(string name, string value) => false;
            public void Remove(string name) { }
#endif
        }
    }
}
