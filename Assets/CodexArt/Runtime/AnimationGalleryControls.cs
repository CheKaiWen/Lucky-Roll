using UnityEngine;

namespace LuckyRoll.ArtAssets
{
    public class AnimationGalleryControls : MonoBehaviour
    {
        public HeroFramePreview[] actors;
        public void Set12Fps() { SetRate(12); }
        public void Set6Fps() { SetRate(6); }
        void SetRate(int fps) { foreach(var actor in actors) if(actor != null) actor.previewFps=fps; }
        public void FlipFacing()
        {
            foreach(var actor in actors)
            {
                if(actor == null) continue;
                var renderer=actor.GetComponent<SpriteRenderer>();
                renderer.flipX=!renderer.flipX;
            }
        }
    }

}
