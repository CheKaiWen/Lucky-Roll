using UnityEngine;

namespace LuckyRoll.ArtAssets
{
    public class HeroAnimationAudioEvents : MonoBehaviour
    {
        public LuckyAudioPlayer audioPlayer;
        public void Footstep() { if(audioPlayer != null) audioPlayer.PlayCue("footstep_stone"); }
        public void ThrowDice() { if(audioPlayer != null) audioPlayer.PlayCue("throw_dice"); }
        public void Dashed() { if(audioPlayer != null) audioPlayer.PlayCue("dash"); }
        public void Injured() { if(audioPlayer != null) audioPlayer.PlayCue("player_hurt"); }
        public void Died()
        {
            if(audioPlayer == null) return;
            audioPlayer.PlayCue("player_death");
            audioPlayer.PlayCue("music_death");
        }
    }
}
