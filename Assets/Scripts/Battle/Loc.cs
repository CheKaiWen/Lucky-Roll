using System.Collections.Generic;

namespace LuckyNumber
{
    /// <summary>Every piece of text the game shows, by key, in the player's language.</summary>
    public static class Loc
    {
        const int ColumnsBeforeText = 1;

        static readonly Dictionary<string, string[]> Rows = BuildRows();

        static Dictionary<string, string[]> BuildRows()
        {
            var rows = new Dictionary<string, string[]>();
            foreach (var table in new[] { LocText.Interface, LocText.Levels, LocText.Buffs, LocText.Run })
                foreach (var row in table) rows.Add(row[0], row);
            return rows;
        }

        public static IEnumerable<string[]> AllRows => Rows.Values;

        /// <summary>The text for a key, in the language chosen in Settings.</summary>
        public static string T(string key) => In(GameSettings.Language, key);

        public static string F(string key, params object[] args) => string.Format(T(key), args);

        public static string In(Language language, string key) => Rows[key][ColumnsBeforeText + (int)language];

        public static bool Has(string key) => Rows.ContainsKey(key);
    }
}
