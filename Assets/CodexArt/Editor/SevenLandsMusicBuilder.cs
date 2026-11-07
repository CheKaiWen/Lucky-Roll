#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using LuckyRoll.ArtAssets;
using UnityEditor;
using UnityEngine;

namespace LuckyRoll.ArtAssets.EditorTools
{
    // Generates only an owned music library. Never changes the active scene,
    // gameplay code, build settings, existing audio assets, or plays audio.
    [InitializeOnLoad]
    public static class SevenLandsMusicBuilder
    {
        const string Folder="Assets/CodexArt/Audio/SevenLands_v03/";
        const string Manifest=Folder+"music-manifest.json";
        const string Library=Folder+"LuckyAudioLibrary_SevenLands_v03.asset";
        const string BaseLibrary="Assets/CodexArt/Audio/Pack_v02/LuckyAudioLibrary_v02.asset";
        const string Report=Folder+"unity-validation.json";
        static double nextCheck;
        static bool working;
        [Serializable] class MusicManifest { public MusicFile[] files; }
        [Serializable] class MusicFile { public string cue; public string file; public string region; public string type; }
        [Serializable] class ClipReport
        {
            public string cue; public string file; public string guid;
            public float seconds; public int channels; public int sampleRate; public int samples;
            public string loadType; public string compression; public bool loop;
        }
        [Serializable] class Validation
        {
            public string library; public int cueCount; public int musicCount;
            public string verifiedAtUtc; public ClipReport[] clips;
            public string integration="Not routed into gameplay; Claude owns gameplay and scene changes.";
            public bool humanAuditionComplete=false;
            public bool webglTested=false;
        }
        static SevenLandsMusicBuilder(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            if(working || EditorApplication.timeSinceStartup<nextCheck) return;
            nextCheck=EditorApplication.timeSinceStartup+3;
            if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if(!File.Exists(Folder+"music-ready.json") || File.Exists(Library) || !File.Exists(Manifest)) return;
            var manifest=JsonUtility.FromJson<MusicManifest>(File.ReadAllText(Manifest));
            if(manifest==null || manifest.files==null || manifest.files.Length!=14) return;
            foreach(var file in manifest.files)
                if(AssetDatabase.LoadAssetAtPath<AudioClip>(file.file)==null) return;
            Build();
        }
        [MenuItem("Tools/Lucky Roll Art/Build Seven Lands Music Library")]
        public static void Build()
        {
            if(working) return;
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            working=true;
            try
            {
                var source=AssetDatabase.LoadAssetAtPath<GameAudioLibrary>(BaseLibrary);
                if(source==null) throw new InvalidOperationException("Existing base audio library is not imported.");
                var manifest=JsonUtility.FromJson<MusicManifest>(File.ReadAllText(Manifest));
                if(manifest==null || manifest.files==null || manifest.files.Length!=14)
                    throw new InvalidOperationException("Expected fourteen completed music tracks.");
                var cues=new List<GameAudioCue>(source.cues);
                var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var clips=new List<ClipReport>();
                foreach(var file in manifest.files)
                {
                    if(!file.file.StartsWith(Folder,StringComparison.Ordinal) || !File.Exists(file.file) || !ids.Add(file.cue))
                        throw new InvalidOperationException("Invalid or duplicate owned music entry.");
                    var importer=AssetImporter.GetAtPath(file.file) as AudioImporter;
                    if(importer==null) throw new InvalidOperationException("Audio import pending: "+file.file);
                    // Settings belong only to these newly created music assets.
                    var settings=importer.defaultSampleSettings;
                    settings.loadType=AudioClipLoadType.CompressedInMemory;
                    settings.compressionFormat=AudioCompressionFormat.Vorbis;
                    settings.quality=0.75f;
                    settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
                    settings.preloadAudioData=true;
                    importer.defaultSampleSettings=settings;
                    importer.forceToMono=false;
                    importer.loadInBackground=false;
                    importer.SaveAndReimport();
                    var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(file.file);
                    if(clip==null || clip.channels!=2 || clip.frequency!=44100)
                        throw new InvalidOperationException("Unexpected imported music format: "+file.file);
                    var cue=new GameAudioCue{id=file.cue,variations=new[]{clip},music=true,loop=true,
                        volume=0.8f,minimumInterval=0.035f,importance=50};
                    int index=cues.FindIndex(c=>string.Equals(c.id,cue.id,StringComparison.OrdinalIgnoreCase));
                    if(index<0) cues.Add(cue); else cues[index]=cue;
                    clips.Add(new ClipReport{cue=file.cue,file=file.file,guid=AssetDatabase.AssetPathToGUID(file.file),
                        seconds=clip.length,channels=clip.channels,sampleRate=clip.frequency,samples=clip.samples,
                        loadType=clip.loadType.ToString(),compression=settings.compressionFormat.ToString(),loop=true});
                }
                var library=AssetDatabase.LoadAssetAtPath<GameAudioLibrary>(Library);
                if(library==null)
                {
                    library=ScriptableObject.CreateInstance<GameAudioLibrary>();
                    library.cues=cues.ToArray();
                    AssetDatabase.CreateAsset(library,Library);
                }
                else
                {
                    library.cues=cues.ToArray();
                    EditorUtility.SetDirty(library);
                    AssetDatabase.SaveAssetIfDirty(library);
                }
                var report=new Validation{library=Library,cueCount=cues.Count,musicCount=clips.Count,
                    clips=clips.ToArray(),verifiedAtUtc=DateTime.UtcNow.ToString("O")};
                File.WriteAllText(Report,JsonUtility.ToJson(report,true));
                AssetDatabase.ImportAsset(Report,ImportAssetOptions.ForceUpdate);
                Debug.Log("Seven Lands music library ready: 14 independent tracks; gameplay routing remains with Claude.");
            }
            catch(Exception exception){Debug.LogException(exception);}
            finally{working=false;}
        }
    }
}
#endif

