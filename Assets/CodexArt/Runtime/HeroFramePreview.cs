using UnityEngine;

namespace LuckyRoll.ArtAssets
{
    [ExecuteAlways]
    public class HeroFramePreview : MonoBehaviour
    {
        public HeroAnimationLibrary library;
        public string motion = "idle";
        public bool replayOneShots = true;
        public float finalPoseHold = 0.35f;
        [Range(6,12)] public int previewFps = 12;
        public int CurrentFrame {get;private set;}
        double runtimeStart;
        SpriteRenderer target;

        void OnEnable() { runtimeStart=Time.timeAsDouble; target=GetComponent<SpriteRenderer>(); }
        void Update() { if(Application.isPlaying) EvaluateAt(Time.timeAsDouble-runtimeStart); }
        public void EvaluateAt(double seconds)
        {
            if(library == null) return;
            var entry=library.Find(motion);
            if(entry == null || entry.frames == null || entry.frames.Length==0) return;
            if(target == null) target=GetComponent<SpriteRenderer>();
            if(target == null) return;
            int fps=previewFps>=12?12:6;
            double duration=entry.frames.Length/(double)fps;
            if(entry.loop) seconds%=duration;
            else if(replayOneShots) seconds%=duration+finalPoseHold;
            CurrentFrame=Mathf.Clamp((int)(seconds*fps),0,entry.frames.Length-1);
            target.sprite=entry.frames[CurrentFrame];
        }
        public void SetMotion(string id) { motion=id; runtimeStart=Time.timeAsDouble; EvaluateAt(0); }
    }
}
