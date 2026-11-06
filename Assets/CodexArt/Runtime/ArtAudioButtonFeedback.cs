using UnityEngine;
using UnityEngine.EventSystems;

namespace LuckyRoll.ArtAssets
{
    public class ArtAudioButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
    {
        public LuckyAudioPlayer audioPlayer;
        public void OnPointerEnter(PointerEventData data) { if(audioPlayer != null) audioPlayer.PlayCue("ui_hover"); }
        public void OnPointerDown(PointerEventData data) { if(audioPlayer != null) audioPlayer.PlayCue("ui_click"); }
    }
}
