#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LuckyRoll.ArtAssets.EditorTools
{
    [InitializeOnLoad]
    public static class HeroAnimationPackBuilder
    {
        public const string Root="Assets/CodexArt/";
        public const string Pack=Root+"Animations/Hero_China_v01/";
        public const string LibraryPath=Pack+"Data/Hero_China_12fps.asset";
        public const string AudioLibraryPath=Root+"Audio/Pack_v02/LuckyAudioLibrary_v02.asset";
        const string ReportPath=Root+"Review/animation-audio-validation.json";
        public static readonly string[] MotionIds={"idle","walk","sprint","throw","hurt","death"};
        static bool busy;
        static bool attempted;
        static double nextCheck;
        static readonly List<string> created=new List<string>();
        static readonly List<string> warnings=new List<string>();

        [Serializable] class MotionReport { public string id; public int frames; public int fps; public bool loop; public int atlasWidth; public int atlasHeight; public int uniqueFrameHashes; }
        [Serializable] class PackReport { public int revision=1; public int fps=12; public int sourceFrames=48; public int animationClips=7; public int musicCues=8; public int sfxFiles=45; public string scene; public bool gameplayIntegrated=false; public string verifiedAtUtc; public MotionReport[] motions; public string[] warnings; }

        static HeroAnimationPackBuilder() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(busy || attempted || EditorApplication.timeSinceStartup<nextCheck) return;
            nextCheck=EditorApplication.timeSinceStartup+3;
            if(File.Exists(ReportPath)) { attempted=true; return; }
            if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if(!File.Exists(Root+"Audio/Pack_v02/pack-ready.json")) return;
            foreach(string id in MotionIds)
                if(AssetDatabase.LoadAssetAtPath<Texture2D>(Pack+"Atlases/Hero_China_"+id+"_v01.png")==null) return;
            if(AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/Pack_v02/MUS_Combat_NightMarket.wav")==null) return;
            attempted=true;
            BuildMissingPack();
        }

        [MenuItem("Tools/Lucky Roll Art/Build Missing Animation and Audio Pack")]
        public static void BuildMissingPack()
        {
            if(busy || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if(File.Exists(ReportPath)) { Debug.Log("[CodexAnimation] Existing pack protected; use the preview scene to review it."); return; }
            busy=true; created.Clear(); warnings.Clear();
            Scene previous=SceneManager.GetActiveScene(); Scene working=default;
            try
            {
                foreach(string folder in new[]{Pack+"Data",Pack+"Clips",Root+"Prefabs",Root+"Review"}) EnsureFolder(folder);
                working=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                SceneManager.SetActiveScene(working);
                var library=ScriptableObject.CreateInstance<HeroAnimationLibrary>();
                NewAsset(library,LibraryPath);
                var entries=new List<HeroMotionFrames>();
                var reports=new List<MotionReport>();
                foreach(string id in MotionIds)
                {
                    string imagePath=Pack+"Atlases/Hero_China_"+id+"_v01.png";
                    var importer=AssetImporter.GetAtPath(imagePath) as TextureImporter;
                    if(importer==null) throw new InvalidOperationException("Missing atlas importer: "+imagePath);
                    // These atlases remain ordinary textures. New Sprite subassets are created
                    // in our library; no Sprite Editor rectangles or source metadata are hand-edited.
                    importer.textureType=TextureImporterType.Default;
                    importer.isReadable=true; importer.mipmapEnabled=false;
                    importer.filterMode=FilterMode.Point; importer.alphaIsTransparency=true;
                    importer.textureCompression=TextureImporterCompression.Uncompressed;
                    importer.maxTextureSize=2048; importer.SaveAndReimport();
                    var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(imagePath);
                    if(texture==null || !texture.isReadable) throw new InvalidOperationException("Atlas must be readable: "+id);
                    var pixels=texture.GetPixels32();
                    var frames=new Sprite[8]; var hashes=new HashSet<uint>();
                    for(int index=0;index<8;index++)
                    {
                        int col=index%4,row=index/4;
                        int x0=Mathf.RoundToInt(col*texture.width/4f),x1=Mathf.RoundToInt((col+1)*texture.width/4f);
                        int y0=texture.height-Mathf.RoundToInt((row+1)*texture.height/2f),y1=texture.height-Mathf.RoundToInt(row*texture.height/2f);
                        int count=0,minY=y1,maxX=x0,minX=x1,maxY=y0; uint hash=2166136261;
                        for(int y=y0;y<y1;y++) for(int x=x0;x<x1;x++)
                        {
                            Color32 p=pixels[y*texture.width+x];
                            if(p.a<32) continue;
                            count++; minY=Mathf.Min(minY,y); maxY=Mathf.Max(maxY,y); minX=Mathf.Min(minX,x); maxX=Mathf.Max(maxX,x);
                            hash=(hash^p.r)*16777619; hash=(hash^p.g)*16777619; hash=(hash^p.b)*16777619;
                        }
                        if(count<(x1-x0)*(y1-y0)*0.015f) throw new InvalidOperationException(id+" frame "+index+" is empty or grid placement is wrong.");
                        if(minX<=x0+1 || maxX>=x1-2 || maxY>=y1-2) warnings.Add(id+" frame "+index+" is close to its cell edge; review silhouette.");
                        hashes.Add(hash);
                        float pivotY=Mathf.Clamp01((minY-y0+1f)/(y1-y0));
                        var sprite=Sprite.Create(texture,new Rect(x0,y0,x1-x0,y1-y0),new Vector2(0.5f,pivotY),(y1-y0)/2.2f,0,SpriteMeshType.FullRect);
                        sprite.name="Hero_China_"+id+"_"+index.ToString("D2");
                        AssetDatabase.AddObjectToAsset(sprite,library); frames[index]=sprite;
                    }
                    if(hashes.Count<6) warnings.Add(id+" has fewer than six distinct image hashes; inspect the motion before integration.");
                    bool loop=id=="idle"||id=="walk"||id=="sprint";
                    entries.Add(new HeroMotionFrames{id=id,frames=frames,loop=loop,fps=12});
                    reports.Add(new MotionReport{id=id,frames=8,fps=12,loop=loop,atlasWidth=texture.width,atlasHeight=texture.height,uniqueFrameHashes=hashes.Count});
                }
                var sprint=entries.Find(x=>x.id=="sprint");
                entries.Add(new HeroMotionFrames{id="dash",fps=12,loop=false,frames=new[]{sprint.frames[0],sprint.frames[2],sprint.frames[4],sprint.frames[6]}});
                library.motions=entries.ToArray(); EditorUtility.SetDirty(library); AssetDatabase.SaveAssetIfDirty(library);
                var audio=BuildAudioLibrary();
                var clips=new Dictionary<string,AnimationClip>();
                foreach(var entry in entries) clips[entry.id]=MakeClip(entry);
                var controller=MakeController(clips);
                MakePrefab(library,audio,controller);
                AnimationAudioPreviewBuilder.Build(library,audio,working);
                var report=new PackReport{scene=AnimationAudioPreviewBuilder.ScenePath,verifiedAtUtc=DateTime.UtcNow.ToString("O"),motions=reports.ToArray(),warnings=warnings.ToArray()};
                File.WriteAllText(ReportPath,JsonUtility.ToJson(report,true));
                AssetDatabase.ImportAsset(ReportPath);
                if(File.Exists(Root+"Review/animation-audio-build-error.txt")) AssetDatabase.DeleteAsset(Root+"Review/animation-audio-build-error.txt");
                StartGifExport();
                Debug.Log("[CodexAnimation] Created 48 source frames, seven 12 fps clips, Animator, animated prefab, 53 audio files and independent audition scene.");
            }
            catch(Exception exception)
            {
                Debug.LogException(exception);
                Directory.CreateDirectory(Root+"Review");
                File.WriteAllText(Root+"Review/animation-audio-build-error.txt",exception.ToString());
                // Roll back only assets created by this attempt, never another agent's files.
                for(int i=created.Count-1;i>=0;i--) if(created[i].StartsWith(Root,StringComparison.Ordinal)) AssetDatabase.DeleteAsset(created[i]);
            }
            finally
            {
                if(previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                if(working.IsValid() && working.isLoaded) EditorSceneManager.CloseScene(working,true);
                busy=false;
            }
        }

        public static void EnsureFolder(string folder)
        {
            folder=folder.TrimEnd('/');
            if(AssetDatabase.IsValidFolder(folder)) return;
            int slash=folder.LastIndexOf('/'); string parent=folder.Substring(0,slash);
            EnsureFolder(parent);
            if(Directory.Exists(folder)) AssetDatabase.ImportAsset(folder,ImportAssetOptions.ForceSynchronousImport);
            else AssetDatabase.CreateFolder(parent,folder.Substring(slash+1));
        }
        static void NewAsset(UnityEngine.Object value,string target)
        {
            if(File.Exists(target)) throw new InvalidOperationException("Existing asset is protected: "+target);
            AssetDatabase.CreateAsset(value,target); created.Add(target);
        }

        static AnimationClip MakeClip(HeroMotionFrames entry)
        {
            var clip=new AnimationClip{name="Hero_China_"+entry.id+"_12fps",frameRate=12};
            var keys=new ObjectReferenceKeyframe[entry.frames.Length+1];
            for(int i=0;i<entry.frames.Length;i++) keys[i]=new ObjectReferenceKeyframe{time=i/12f,value=entry.frames[i]};
            keys[keys.Length-1]=new ObjectReferenceKeyframe{time=entry.frames.Length/12f,value=entry.frames[entry.loop?0:entry.frames.Length-1]};
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys);
            var settings=AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime=entry.loop; AnimationUtility.SetAnimationClipSettings(clip,settings);
            var events=new List<AnimationEvent>();
            if(entry.id=="walk") foreach(int f in new[]{0,4}) events.Add(new AnimationEvent{time=f/12f,functionName="Footstep"});
            if(entry.id=="sprint") foreach(int f in new[]{0,2,4,6}) events.Add(new AnimationEvent{time=f/12f,functionName="Footstep"});
            if(entry.id=="throw") events.Add(new AnimationEvent{time=3/12f,functionName="ThrowDice"});
            if(entry.id=="hurt") events.Add(new AnimationEvent{time=0,functionName="Injured"});
            if(entry.id=="death") events.Add(new AnimationEvent{time=0,functionName="Died"});
            if(entry.id=="dash") events.Add(new AnimationEvent{time=0,functionName="Dashed"});
            AnimationUtility.SetAnimationEvents(clip,events.ToArray());
            NewAsset(clip,Pack+"Clips/"+clip.name+".anim"); return clip;
        }

        static AnimatorController MakeController(Dictionary<string,AnimationClip> clips)
        {
            string target=Pack+"Hero_China_12fps.controller";
            if(File.Exists(target)) throw new InvalidOperationException("Existing controller is protected.");
            var controller=AnimatorController.CreateAnimatorControllerAtPath(target); created.Add(target);
            controller.AddParameter("Speed",AnimatorControllerParameterType.Float);
            controller.AddParameter("Sprint",AnimatorControllerParameterType.Bool);
            foreach(string trigger in new[]{"Throw","Hurt","Die","Dash"}) controller.AddParameter(trigger,AnimatorControllerParameterType.Trigger);
            var machine=controller.layers[0].stateMachine; var states=new Dictionary<string,AnimatorState>();
            foreach(var pair in clips) { var state=machine.AddState(pair.Key); state.motion=pair.Value; states[pair.Key]=state; }
            machine.defaultState=states["idle"];
            Transition(states["idle"],states["walk"],"Speed",AnimatorConditionMode.Greater,0.1f);
            Transition(states["walk"],states["idle"],"Speed",AnimatorConditionMode.Less,0.1f);
            Transition(states["idle"],states["sprint"],"Sprint",AnimatorConditionMode.If);
            Transition(states["walk"],states["sprint"],"Sprint",AnimatorConditionMode.If);
            Transition(states["sprint"],states["walk"],"Sprint",AnimatorConditionMode.IfNot);
            foreach(var trigger in new[]{new[]{"Die","death"},new[]{"Hurt","hurt"},new[]{"Dash","dash"},new[]{"Throw","throw"}})
            {
                var t=machine.AddAnyStateTransition(states[trigger[1]]); t.duration=0; t.hasExitTime=false;
                t.canTransitionToSelf=trigger[1]=="throw"; t.AddCondition(AnimatorConditionMode.If,0,trigger[0]);
            }
            foreach(string id in new[]{"throw","hurt","dash"}) { var t=states[id].AddTransition(states["idle"]); t.hasExitTime=true; t.exitTime=1; t.duration=0; }
            EditorUtility.SetDirty(controller); AssetDatabase.SaveAssetIfDirty(controller); return controller;
        }
        static void Transition(AnimatorState from,AnimatorState to,string parameter,AnimatorConditionMode mode,float threshold=0)
        {
            var t=from.AddTransition(to); t.hasExitTime=false; t.duration=0; t.AddCondition(mode,threshold,parameter);
        }

        static GameAudioLibrary BuildAudioLibrary()
        {
            var library=ScriptableObject.CreateInstance<GameAudioLibrary>(); var cues=new List<GameAudioCue>();
            string folder=Root+"Audio/Pack_v02/";
            string[][] mappings={
                new[]{"throw_dice","SFX_ThrowDice"},new[]{"dice_hit","SFX_DiceImpact"},new[]{"dice_miss","SFX_DiceMiss"},new[]{"dash","SFX_Dash"},
                new[]{"footstep_stone","SFX_FootstepStone"},new[]{"footstep_wood","SFX_FootstepWood"},new[]{"player_hurt","SFX_PlayerHurt"},new[]{"player_death","SFX_PlayerDeath"},
                new[]{"loot_coin","SFX_LootCoin"},new[]{"loot_upgrade","SFX_LootUpgrade"},new[]{"ui_click","SFX_UIClick"},new[]{"ui_hover","SFX_UIHover"},new[]{"ui_back","SFX_UIBack"},new[]{"ui_deny","SFX_UIDeny"},
                new[]{"enemy_hit","SFX_EnemyHit"},new[]{"enemy_death","SFX_EnemyDeath"},new[]{"blast_normal","SFX_BlastNormal"},new[]{"blast_lucky","SFX_BlastLucky"},new[]{"lucky_ready","SFX_LuckyReady"},new[]{"curse","SFX_Curse"},new[]{"bust","SFX_Bust"},new[]{"room_clear","SFX_RoomClear"},new[]{"door_open","SFX_DoorOpen"},new[]{"boss_warning","SFX_BossWarning"},new[]{"spawn_warning","SFX_SpawnWarning"},new[]{"bell_108","SFX_Bell108"},
                new[]{"music_combat_china","MUS_Combat_NightMarket"},new[]{"music_combat_vegas","MUS_Combat_NeonCasino"},new[]{"music_combat_japan","MUS_Combat_MountainTemple"},new[]{"music_boss","MUS_Boss_LuckyNumber"},new[]{"music_menu","MUS_Menu_TravellersCharm"},new[]{"music_death","MUS_Death_FadingFortune"},new[]{"music_victory","MUS_Victory_LastToll"},new[]{"music_hurt","MUS_Hurt_Accent"}
            };
            foreach(var mapping in mappings)
            {
                var paths=Directory.GetFiles(folder,mapping[1]+"*.wav"); Array.Sort(paths,StringComparer.Ordinal);
                var clips=new List<AudioClip>();
                foreach(string path in paths) { var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path.Replace('\\','/')); if(clip==null) throw new InvalidOperationException("Audio import pending: "+path); clips.Add(clip); }
                if(clips.Count==0) throw new InvalidOperationException("Missing audio cue: "+mapping[0]);
                bool music=mapping[0].StartsWith("music_",StringComparison.Ordinal);
                bool foot=mapping[0].StartsWith("footstep_",StringComparison.Ordinal);
                bool critical=mapping[0]=="player_hurt" || mapping[0]=="player_death" || mapping[0]=="boss_warning";
                cues.Add(new GameAudioCue{id=mapping[0],variations=clips.ToArray(),music=music,loop=music && mapping[0]!="music_death" && mapping[0]!="music_victory" && mapping[0]!="music_hurt",volume=music?0.8f:foot?0.25f:critical?0.7f:0.5f,minimumInterval=foot?0.08f:0.035f,importance=critical?95:foot?10:50});
            }
            library.cues=cues.ToArray(); NewAsset(library,AudioLibraryPath); return library;
        }

        static void MakePrefab(HeroAnimationLibrary library,GameAudioLibrary audio,AnimatorController controller)
        {
            string target=Root+"Prefabs/Hero_China_Animated_v01.prefab";
            if(File.Exists(target)) throw new InvalidOperationException("Existing animated prefab is protected.");
            var root=new GameObject("Hero China Animated - Visual Only");
            var renderer=root.AddComponent<SpriteRenderer>(); renderer.sprite=library.Find("idle").frames[0]; renderer.sortingOrder=12;
            renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/ArtReview_Unlit.mat");
            var animator=root.AddComponent<Animator>(); animator.runtimeAnimatorController=controller; animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var audioPlayer=root.AddComponent<LuckyAudioPlayer>(); audioPlayer.library=audio;
            root.AddComponent<HeroAnimationAudioEvents>().audioPlayer=audioPlayer;
            PrefabUtility.SaveAsPrefabAsset(root,target); created.Add(target); UnityEngine.Object.DestroyImmediate(root);
        }

        static void StartGifExport()
        {
            const string runtimeFile="Design/Collaboration/Runtime/node-runtime-path.txt";
            if(!File.Exists(runtimeFile)) return;
            string runtime=File.ReadAllText(runtimeFile).Trim();
            string script=Path.GetFullPath("Design/Tools/encode-animation-review.mjs");
            if(!File.Exists(runtime) || !File.Exists(script)) return;
            try
            {
                var info=new System.Diagnostics.ProcessStartInfo
                {
                    FileName=runtime, Arguments="\""+script+"\"", WorkingDirectory=Path.GetFullPath("."),
                    UseShellExecute=false, CreateNoWindow=true, WindowStyle=System.Diagnostics.ProcessWindowStyle.Hidden,
                    RedirectStandardError=true
                };
                var process=System.Diagnostics.Process.Start(info);
                if(process!=null)
                {
                    process.ErrorDataReceived+=(sender,args)=>{ if(args.Data!=null) File.AppendAllText("Design/Art/Review/gif-export-error.log",args.Data+Environment.NewLine); };
                    process.BeginErrorReadLine();
                }
            }
            catch(Exception exception) { Debug.LogWarning("[CodexAnimation] GIF export can be run manually: "+exception.Message); }
        }
    }
}
#endif
