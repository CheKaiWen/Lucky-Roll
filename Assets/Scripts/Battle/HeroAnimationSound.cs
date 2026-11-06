using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Receives the hero clips' animation events. Only footsteps sound from here, so they land on
    /// the frame. Unity logs an error for an event with no receiver, so the rest stay empty:
    /// the gameplay code plays those sounds at the moment the action happens.
    /// </summary>
    public class HeroAnimationSound : MonoBehaviour
    {
        public string FootstepCue { get; set; } = GameSound.FootstepStone;

        public void Footstep() => GameSound.Play(FootstepCue);
        public void ThrowDice() { }
        public void Dashed() { }
        public void Injured() { }
        public void Died() { }
    }
}
