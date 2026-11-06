#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LuckyRoll.ArtAssets.EditorTools
{
    public static class AnimationAudioPreviewBuilder
    {
        public const string ScenePath="Assets/CodexArt/Scenes/AnimationAudioPreview.unity";
        const string RawFolder="Design/Art/Review/AnimationPreviewFrames";
        static Font font;

        public static void Build(HeroAnimationLibrary library,GameAudioLibrary audio,Scene workingScene)
        {
            if(File.Exists(ScenePath)) throw new InvalidOperationException("Existing preview scene is protected: "+ScenePath);
            Scene previous=SceneManager.GetActiveScene(); Scene scene=workingScene;
            if(!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("A dedicated loaded workspace scene is required.");
            try
            {
                SceneManager.SetActiveScene(scene);
                font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var root=new GameObject("CODEX ANIMATION AND AUDIO REVIEW");
                var cameraObject=new GameObject("Animation Review Camera"); cameraObject.transform.SetParent(root.transform,false);
                cameraObject.transform.localPosition=new Vector3(0,0,-10);
                var camera=cameraObject.AddComponent<Camera>(); camera.orthographic=true;
                camera.orthographicSize=7.59375f; camera.aspect=16f/9f;
                camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=Hex("171526");
                camera.cullingMask=1<<29; camera.nearClipPlane=0.1f; camera.farClipPlane=50;
                cameraObject.AddComponent<AudioListener>();
                var canvasObject=new GameObject("Animation And Audio UI",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
                canvasObject.transform.SetParent(root.transform,false);
                var canvas=canvasObject.GetComponent<Canvas>(); canvas.renderMode=RenderMode.WorldSpace;
                canvas.worldCamera=camera; canvas.sortingOrder=100;
                var canvasRect=canvasObject.GetComponent<RectTransform>(); canvasRect.sizeDelta=new Vector2(1280,720);
                canvasRect.localPosition=new Vector3(0,0,-1); canvasRect.localScale=Vector3.one*(27f/1280f);
                var player=root.AddComponent<LuckyAudioPlayer>(); player.library=audio;
                var controls=root.AddComponent<AnimationGalleryControls>();
                Text(canvas.transform,"Title",new Vector2(-235,330),new Vector2(740,40),"HERO ANIMATION + AUDIO",28,Hex("FFF1CD"));
                Text(canvas.transform,"Subtitle",new Vector2(-270,296),new Vector2(800,28),"6 ACTIONS / 48 SOURCE FRAMES / 12 FPS ANIMATION",15,Hex("F6BA61"));
                var fps12=Button(canvas.transform,"12 FPS",new Vector2(300,326),new Vector2(105,36),player);
                UnityEventTools.AddPersistentListener(fps12.onClick,controls.Set12Fps);
                var fps6=Button(canvas.transform,"6 FPS",new Vector2(415,326),new Vector2(105,36),player);
                UnityEventTools.AddPersistentListener(fps6.onClick,controls.Set6Fps);
                var flip=Button(canvas.transform,"FLIP",new Vector2(530,326),new Vector2(100,36),player);
                UnityEventTools.AddPersistentListener(flip.onClick,controls.FlipFacing);

                var actors=new List<HeroFramePreview>();
                var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/CodexArt/Materials/ArtReview_Unlit.mat");
                string[] ids=HeroAnimationPackBuilder.MotionIds;
                for(int i=0;i<ids.Length;i++)
                {
                    float x=(i%3-1)*8.25f; float ground=i<3?1.3f:-2.45f;
                    var actor=new GameObject("Preview "+ids[i]); actor.transform.SetParent(root.transform,false);
                    actor.transform.localPosition=new Vector3(x,ground,0); actor.transform.localScale=Vector3.one*1.25f;
                    var renderer=actor.AddComponent<SpriteRenderer>(); renderer.sharedMaterial=material; renderer.sortingOrder=10;
                    var preview=actor.AddComponent<HeroFramePreview>(); preview.library=library; preview.motion=ids[i]; preview.previewFps=12;
                    preview.replayOneShots=true; preview.finalPoseHold=1f-8f/12f; preview.EvaluateAt(0); actors.Add(preview);
                    float titleY=i<3?253:53;
                    Text(canvas.transform,ids[i]+" Title",new Vector2(x*1280/27f,titleY),new Vector2(330,28),ids[i].ToUpperInvariant(),22,Hex("FFD65C"));
                    Text(canvas.transform,ids[i]+" Info",new Vector2(x*1280/27f,titleY-26),new Vector2(360,24),"8 FRAMES / SOURCE 12 FPS / "+(i<3?"LOOP":"ONE SHOT"),13,Hex("FFF1CD"));
                }
                controls.actors=actors.ToArray();
                Text(canvas.transform,"Audio Instructions",new Vector2(0,-159),new Vector2(1200,26),"AUDIO AUDITION: PRESS PLAY, THEN CLICK A SOUND OR MUSIC BUTTON",15,Hex("F6BA61"));
                string[][] buttons={
                    new[]{"NIGHT MARKET","music_combat_china"},new[]{"NEON CASINO","music_combat_vegas"},new[]{"TEMPLE","music_combat_japan"},new[]{"BOSS MUSIC","music_boss"},new[]{"MENU MUSIC","music_menu"},new[]{"DEATH MUSIC","music_death"},new[]{"VICTORY","music_victory"},new[]{"HURT ACCENT","music_hurt"},
                    new[]{"THROW DICE","throw_dice"},new[]{"DICE IMPACT","dice_hit"},new[]{"DICE MISS","dice_miss"},new[]{"DASH","dash"},new[]{"STONE STEP","footstep_stone"},new[]{"WOOD STEP","footstep_wood"},new[]{"PLAYER HURT","player_hurt"},new[]{"PLAYER DEATH","player_death"},
                    new[]{"COIN LOOT","loot_coin"},new[]{"UPGRADE","loot_upgrade"},new[]{"UI CLICK","ui_click"},new[]{"UI HOVER","ui_hover"},new[]{"UI BACK","ui_back"},new[]{"UI DENY","ui_deny"},new[]{"ENEMY HIT","enemy_hit"},new[]{"ENEMY DEATH","enemy_death"},
                    new[]{"BLAST","blast_normal"},new[]{"LUCKY BLAST","blast_lucky"},new[]{"LUCKY READY","lucky_ready"},new[]{"CURSE","curse"},new[]{"BUST","bust"},new[]{"ROOM CLEAR","room_clear"},new[]{"DOOR OPEN","door_open"},new[]{"BOSS WARNING","boss_warning"},
                    new[]{"SPAWN WARNING","spawn_warning"},new[]{"BELL 108","bell_108"}
                };
                for(int i=0;i<buttons.Length;i++)
                {
                    var button=Button(canvas.transform,buttons[i][0],new Vector2((i%8-3.5f)*149,-196-(i/8)*32),new Vector2(140,26),player);
                    UnityEventTools.AddStringPersistentListener(button.onClick,player.PlayCue,buttons[i][1]);
                }
                var stop=Button(canvas.transform,"STOP AUDIO",new Vector2(-223.5f,-324),new Vector2(140,26),player);
                UnityEventTools.AddPersistentListener(stop.onClick,player.StopAllSounds);
                Text(canvas.transform,"Footer",new Vector2(0,-350),new Vector2(1200,18),"SOURCE CLIPS AND ANIMATOR ARE IN CODEXART / ANIMATIONS. BATTLE FILES REMAIN OWNED BY CLAUDE.",12,Hex("FFF1CD"));
                var events=new GameObject("Review EventSystem",typeof(EventSystem)); events.transform.SetParent(root.transform,false);
                events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
                SetLayer(root,29);
                EditorSceneManager.SaveScene(scene,ScenePath);
                Directory.CreateDirectory(RawFolder);
                for(int frame=0;frame<24;frame++)
                {
                    foreach(var actor in actors) actor.EvaluateAt(frame/12.0);
                    Capture(camera,640,360,Path.Combine(RawFolder,"frame_"+frame.ToString("D2")+".rgb"),false);
                }
                foreach(var actor in actors) actor.EvaluateAt(0.25);
                Capture(camera,1280,720,"Assets/CodexArt/Review/AnimationAudioPreview.png",true);
                File.WriteAllText(Path.Combine(RawFolder,"frames.json"),"{\"width\":640,\"height\":360,\"frames\":24,\"fps\":12,\"format\":\"RGB24 bottom-up\"}");
            }
            finally
            {
                if(previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }

        [MenuItem("Tools/Lucky Roll Art/Open Animation and Audio Preview")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            if(!File.Exists(ScenePath)) HeroAnimationPackBuilder.BuildMissingPack();
            if(File.Exists(ScenePath) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        }
        static void SetLayer(GameObject go,int layer) { go.layer=layer; foreach(Transform child in go.transform) SetLayer(child.gameObject,layer); }
        static Color Hex(string s) { ColorUtility.TryParseHtmlString("#"+s,out Color c); return c; }
        static void Text(Transform parent,string name,Vector2 position,Vector2 size,string value,int fontSize,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Text)); var rect=go.GetComponent<RectTransform>();
            rect.SetParent(parent,false); rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f); rect.anchoredPosition=position; rect.sizeDelta=size;
            var text=go.GetComponent<UnityEngine.UI.Text>(); text.font=font; text.fontSize=fontSize; text.text=value; text.color=color; text.alignment=TextAnchor.MiddleCenter; text.raycastTarget=false;
        }
        static UnityEngine.UI.Button Button(Transform parent,string title,Vector2 position,Vector2 size,LuckyAudioPlayer player)
        {
            var go=new GameObject(title,typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(UnityEngine.UI.Button)); var rect=go.GetComponent<RectTransform>();
            rect.SetParent(parent,false); rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f); rect.anchoredPosition=position; rect.sizeDelta=size;
            go.GetComponent<UnityEngine.UI.Image>().color=Color.white;
            var button=go.GetComponent<UnityEngine.UI.Button>(); var colors=button.colors;
            colors.normalColor=Hex("38334D"); colors.highlightedColor=Hex("634052"); colors.pressedColor=Hex("7A4565"); colors.selectedColor=Hex("523E69"); button.colors=colors;
            Text(go.transform,"Label",Vector2.zero,size,title,12,Hex("FFF1CD"));
            go.AddComponent<ArtAudioButtonFeedback>().audioPlayer=player; return button;
        }
        static void Capture(Camera camera,int width,int height,string target,bool png)
        {
            var rt=new RenderTexture(width,height,24); var oldActive=RenderTexture.active; var oldTarget=camera.targetTexture; Texture2D image=null;
            try
            {
                rt.Create(); camera.targetTexture=rt; Canvas.ForceUpdateCanvases();
                if(GraphicsSettings.currentRenderPipeline!=null) RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=rt});
                else camera.Render();
                RenderTexture.active=rt; image=new Texture2D(width,height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,width,height),0,0); image.Apply();
                if(png) { File.WriteAllBytes(target,image.EncodeToPNG()); AssetDatabase.ImportAsset(target); }
                else File.WriteAllBytes(target,image.GetRawTextureData());
            }
            finally
            {
                camera.targetTexture=oldTarget; RenderTexture.active=oldActive;
                if(image!=null) UnityEngine.Object.DestroyImmediate(image); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            }
        }
    }

    [InitializeOnLoad]
    public static class ArtReviewAnimationTicker
    {
        static double nextFrame;
        static ArtReviewAnimationTicker() { EditorApplication.update+=Update; }
        static void Update()
        {
            if(EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            double now=EditorApplication.timeSinceStartup; if(now<nextFrame) return; nextFrame=now+1.0/30;
            if(!SceneManager.GetSceneByPath(AnimationAudioPreviewBuilder.ScenePath).isLoaded) return;
            var previews=UnityEngine.Object.FindObjectsByType<HeroFramePreview>(FindObjectsInactive.Exclude);
            foreach(var preview in previews) preview.EvaluateAt(now);
            if(previews.Length>0) { EditorApplication.QueuePlayerLoopUpdate(); SceneView.RepaintAll(); }
        }
    }
}
#endif
