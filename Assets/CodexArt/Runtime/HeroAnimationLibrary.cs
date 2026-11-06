using System;
using UnityEngine;

namespace LuckyRoll.ArtAssets
{
    [Serializable]
    public class HeroMotionFrames
    {
        public string id;
        public Sprite[] frames;
        public bool loop;
        public int fps = 12;
    }

    [CreateAssetMenu(menuName="Lucky Roll Art/Hero Animation Library")]
    public class HeroAnimationLibrary : ScriptableObject
    {
        public HeroMotionFrames[] motions;

        public HeroMotionFrames Find(string id)
        {
            if(motions == null) return null;
            foreach(var motion in motions)
                if(string.Equals(motion.id,id,StringComparison.OrdinalIgnoreCase)) return motion;
            return null;
        }
    }
}
