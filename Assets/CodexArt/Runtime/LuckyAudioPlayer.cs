using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LuckyRoll.ArtAssets
{
    public class LuckyAudioPlayer : MonoBehaviour
    {
        public GameAudioLibrary library;
        [Range(0,1)] public float masterVolume = 0.7f;
        [Range(0,1)] public float musicVolume = 0.45f;
        public int voiceCount = 12;
        AudioSource[] voices;
        int[] importance;
        double[] voiceStarted;
        AudioSource musicA;
        AudioSource musicB;
        AudioSource currentMusic;
        Coroutine musicFade;
        string currentMusicId;
        readonly Dictionary<string,double> lastPlayed = new Dictionary<string,double>();
        readonly Dictionary<string,int> lastVariation = new Dictionary<string,int>();

        void EnsureSources()
        {
            if(voices != null) return;
            int count = Mathf.Clamp(voiceCount,4,24);
            voices = new AudioSource[count]; importance = new int[count]; voiceStarted = new double[count];
            for(int i=0;i<count;i++) voices[i] = CreateSource("SFX Voice "+i);
            musicA = CreateSource("Music A"); musicB = CreateSource("Music B");
            currentMusic = musicA;
        }

        AudioSource CreateSource(string name)
        {
            var child = new GameObject(name); child.transform.SetParent(transform,false);
            var source = child.AddComponent<AudioSource>(); source.playOnAwake = false;
            source.spatialBlend = 0; source.dopplerLevel = 0;
            return source;
        }

        public void PlayCue(string id)
        {
            if(!Application.isPlaying || library == null) return;
            var cue = library.Find(id);
            if(cue == null || cue.variations == null || cue.variations.Length == 0) return;
            EnsureSources();
            double now = Time.realtimeSinceStartupAsDouble;
            if(lastPlayed.TryGetValue(id,out double last) && now-last<cue.minimumInterval) return;
            lastPlayed[id] = now;
            int index = 0;
            if(cue.variations.Length>1)
            {
                int previous = lastVariation.TryGetValue(id,out int value)?value:-1;
                index = previous<0 ? Random.Range(0,cue.variations.Length) : (previous+Random.Range(1,cue.variations.Length))%cue.variations.Length;
            }
            lastVariation[id] = index;
            var clip = cue.variations[index]; if(clip == null) return;
            if(cue.music) { PlayMusic(id,cue,clip); return; }

            int slot = -1;
            for(int i=0;i<voices.Length;i++) if(!voices[i].isPlaying) { slot=i; break; }
            if(slot<0)
            {
                slot=0;
                for(int i=1;i<voices.Length;i++)
                    if(importance[i]<importance[slot] || importance[i]==importance[slot] && voiceStarted[i]<voiceStarted[slot]) slot=i;
                if(cue.importance<importance[slot]) return;
            }
            var source=voices[slot]; source.Stop(); source.clip=clip;
            source.loop=false; source.pitch=Random.Range(0.97f,1.03f);
            source.volume=masterVolume*cue.volume; source.priority=256-cue.importance*2;
            importance[slot]=cue.importance; voiceStarted[slot]=now; source.Play();
        }

        void PlayMusic(string id,GameAudioCue cue,AudioClip clip)
        {
            if(currentMusicId==id && currentMusic.isPlaying) return;
            if(musicFade != null) StopCoroutine(musicFade);
            var incoming=currentMusic==musicA?musicB:musicA;
            incoming.Stop(); incoming.clip=clip; incoming.loop=cue.loop;
            incoming.pitch=1; incoming.volume=0; incoming.Play();
            musicFade=StartCoroutine(Crossfade(currentMusic,incoming,masterVolume*musicVolume*cue.volume));
            currentMusic=incoming; currentMusicId=id;
        }

        IEnumerator Crossfade(AudioSource outgoing,AudioSource incoming,float target)
        {
            float previous=outgoing.volume;
            for(float t=0;t<0.35f;t+=Time.unscaledDeltaTime)
            {
                float p=t/0.35f; outgoing.volume=Mathf.Lerp(previous,0,p); incoming.volume=target*p;
                yield return null;
            }
            outgoing.Stop(); incoming.volume=target; musicFade=null;
        }

        public void StopMusic()
        {
            if(musicFade != null) StopCoroutine(musicFade);
            if(musicA != null) musicA.Stop(); if(musicB != null) musicB.Stop();
            currentMusicId=null; musicFade=null;
        }

        public void StopAllSounds()
        {
            StopMusic(); if(voices == null) return;
            foreach(var source in voices) source.Stop();
        }
    }
}
