using System;
using UnityEngine;

namespace LuckyRoll.ArtAssets
{
    [Serializable]
    public class GameAudioCue
    {
        public string id;
        public AudioClip[] variations;
        public bool music;
        public bool loop;
        [Range(0,1)] public float volume = 0.6f;
        public float minimumInterval = 0.035f;
        [Range(0,100)] public int importance = 50;
    }

    [CreateAssetMenu(menuName="Lucky Roll Art/Game Audio Library")]
    public class GameAudioLibrary : ScriptableObject
    {
        public GameAudioCue[] cues;
        public GameAudioCue Find(string id)
        {
            if(cues == null) return null;
            foreach(var cue in cues)
                if(string.Equals(cue.id,id,StringComparison.OrdinalIgnoreCase)) return cue;
            return null;
        }
    }
}
