using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>Loads sprites from Resources/Art by name, such as "enemy/china_boss_0".</summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            if (Cache.TryGetValue(name, out Sprite sprite)) return sprite;

            sprite = Resources.Load<Sprite>("Art/" + name);
            if (sprite == null) Debug.LogError($"Missing sprite: Art/{name}");
            Cache[name] = sprite;
            return sprite;
        }
    }
}
