using System;
using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// One cutscene's timeline and files, built by CutscenePackBuilder. It sits in Resources so a
    /// scene never references it: nothing here is in memory until the cutscene plays.
    /// </summary>
    public class CutscenePack : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string file;
            public UnityEngine.Object asset;
        }

        public TextAsset timeline;
        public List<Entry> entries = new List<Entry>();

        /// <summary>Finds a file by the path the timeline uses, or null for an empty path.</summary>
        public T Find<T>(string file) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(file)) return null;

            foreach (var entry in entries)
                if (entry.file == file) return entry.asset as T;

            Debug.LogError($"Cutscene file not in pack: {file}");
            return null;
        }

        public bool Has(string file)
        {
            return entries.Exists(entry => entry.file == file);
        }
    }

    // The timeline's JSON. Field names are the agreed format in CUTSCENE_PROMPTS_FOR_CODEX.md.
    [Serializable]
    public class CutsceneData
    {
        public string id;
        public float duration;
        public string music;
        public CutsceneAmbience[] ambience;
        public CutsceneShot[] shots;
        public CutsceneLine[] lines;
    }

    [Serializable]
    public class CutsceneAmbience
    {
        public string file;
        public float start;
        public float end;
        public float volume;
    }

    [Serializable]
    public class CutsceneShot
    {
        public string id;
        public float start;
        public float end;
        public float fadeIn;
        public float fadeOut;
        public CutsceneLayer[] layers;
        public string[] fx;
    }

    [Serializable]
    public class CutsceneLayer
    {
        public string file;
        public int order;
        public float[] fromPosition;
        public float[] toPosition;
        public float fromScale;
        public float toScale;
    }

    [Serializable]
    public class CutsceneLine
    {
        public string id;
        public float start;
        public float end;
        public string speaker;
        public string voice;
        public string mouthLayer;
        public string zh;
        public string en;
    }
}
