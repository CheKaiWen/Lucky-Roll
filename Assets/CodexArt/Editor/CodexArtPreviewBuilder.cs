#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LuckyRoll.ArtReview.EditorTools
{
    [InitializeOnLoad]
    public static class CodexArtPreviewBuilder
    {
        const string Root = "Assets/CodexArt/";
        const string ScenePath = Root + "Scenes/ArtPreview.unity";
        const string HeroPath = Root + "Textures/Hero_China_Idle_v01.png";
        const string ArenaPath = Root + "Textures/China_Arena_Backdrop_v01.png";
        const string PrefabPath = Root + "Prefabs/Hero_China_Visual_v01.prefab";
        const string VersionMarker = Root + "Review/preview-version-4.txt";
        static double nextAttempt;
        static bool building;
        static bool attempted;
        static Font font;
        static Material spriteMaterial;

        static CodexArtPreviewBuilder()
        {
            EditorApplication.update += WaitForAssets;
        }

        static void WaitForAssets()
        {
            if (attempted || building || EditorApplication.timeSinceStartup < nextAttempt) return;
            nextAttempt = EditorApplication.timeSinceStartup + 2;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ScenePath))
            {
                if (!File.Exists(VersionMarker))
                {
                    Scene loadedPreview = SceneManager.GetSceneByPath(ScenePath);
                    if (loadedPreview.isLoaded && loadedPreview.isDirty) return;
                    UpgradePreview();
                }
                attempted = true;
                return;
            }
            if (!File.Exists(HeroPath) || !File.Exists(ArenaPath) || !File.Exists(Root + "Audio/MUS_NightMarket_Loop_v01.wav")) return;
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(HeroPath) == null) return;
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/MUS_NightMarket_Loop_v01.wav") == null) return;
            attempted = true;
            BuildMissing();
        }

        [MenuItem("Tools/Lucky Roll Art/Build Missing Art Preview")]
        public static void BuildMissing()
        {
            if (building || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ScenePath)) { Debug.Log("[CodexArt] Preview already exists; it was not overwritten."); return; }
            building = true;
            Scene previousActive = SceneManager.GetActiveScene();
            Scene preview = default;
            try
            {
                foreach (string folder in new[] {"Scenes", "Prefabs", "Materials", "Review"}) Directory.CreateDirectory(Root + folder);
                ConfigureSprite(HeroPath);
                ConfigureSprite(ArenaPath);
                Sprite heroSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HeroPath);
                Sprite arenaSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArenaPath);
                if (heroSprite == null || arenaSprite == null) throw new InvalidOperationException("Concept PNGs have not imported as sprites yet.");
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                string materialPath = Root + "Materials/ArtReview_Unlit.mat";
                spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (spriteMaterial == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (shader == null) throw new InvalidOperationException("URP 2D unlit sprite shader is unavailable.");
                    spriteMaterial = new Material(shader);
                    AssetDatabase.CreateAsset(spriteMaterial, materialPath);
                }

                // An additive isolated scene leaves the user's current scene and its dirty state intact.
                preview = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(preview);
                var sceneRoot = new GameObject("CODEX ART REVIEW - VISUAL CONCEPT ONLY");
                var cameraObject = new GameObject("Art Review Camera");
                cameraObject.transform.SetParent(sceneRoot.transform);
                cameraObject.transform.position = new Vector3(0, 0, -10);
                var camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 7.59375f;
                camera.aspect = 16f / 9f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Hex("171526");
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 50;
                camera.cullingMask = 1 << 30;
                cameraObject.AddComponent<AudioListener>();

                var background = AddSprite("Night Market Backdrop - concept, no collision", arenaSprite, sceneRoot.transform, Vector2.zero, 0);
                background.transform.localScale = Vector3.one * (27f / arenaSprite.bounds.size.x);

                var hero = AddSprite("Hero Visual - static direction concept", heroSprite, sceneRoot.transform, new Vector2(-2.4f, -0.1f), 10);
                hero.transform.localScale = Vector3.one * (1.9f / heroSprite.bounds.size.y);
                if (!File.Exists(PrefabPath))
                {
                    Vector3 previewPosition = hero.transform.localPosition;
                    hero.transform.localPosition = Vector3.zero;
                    PrefabUtility.SaveAsPrefabAsset(hero.gameObject, PrefabPath);
                    hero.transform.localPosition = previewPosition;
                }
                AddWorldLabel(sceneRoot.transform, new Vector2(-2.4f, 1.28f), "8", 1.5f, Hex("FFD65C"));
                AddWorldLabel(sceneRoot.transform, new Vector2(-2.4f, -1.45f), "LUCKY READY", 0.8f, Hex("FFF1CD"));
                AddWorldLabel(sceneRoot.transform, new Vector2(4.3f, 0.1f), "STATIC ART REVIEW", 1f, Hex("F6BA61"));
                AddWorldLabel(sceneRoot.transform, new Vector2(4.3f, -0.55f), "No battle logic is running", 0.75f, Hex("FFF1CD"));

                var canvasObject = new GameObject("HUD Style Preview", typeof(Canvas), typeof(CanvasScaler));
                canvasObject.transform.SetParent(sceneRoot.transform, false);
                var canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                canvas.sortingOrder = 50;
                var scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280, 720);
                scaler.matchWidthOrHeight = 0.5f;

                var top = Panel(canvas.transform, "Top Status", new Vector2(0, 310), new Vector2(1200, 66), new Color(0.09f,0.08f,0.15f,0.94f));
                Label(top.transform, "HP", new Vector2(-530,12), new Vector2(80,26), "HP 5/5", 20, Hex("FFF1CD"));
                Label(top.transform, "Room", new Vector2(-510,-13), new Vector2(120,22), "ROOM 1 / 3", 14, Hex("F6BA61"));
                Label(top.transform, "Location", new Vector2(-90,0), new Vector2(430,40), "LANTERN NIGHT MARKET", 23, Hex("FFF1CD"));
                Label(top.transform, "Lucky", new Vector2(255,0), new Vector2(130,40), "LUCKY 8", 20, Hex("FFD65C"));
                Label(top.transform, "Curse", new Vector2(390,0), new Vector2(130,40), "CURSE 4", 20, Hex("B17BE8"));
                Label(top.transform, "Limit", new Vector2(520,0), new Vector2(120,40), "LIMIT 14", 20, Hex("FFF1CD"));

                var track = Panel(canvas.transform, "Number Track", new Vector2(0,-295), new Vector2(950,78), new Color(0.09f,0.08f,0.15f,0.94f));
                for (int number=1; number<=14; number++)
                {
                    float x = (number-7.5f)*55;
                    Color fill = number==8 ? Hex("FFD65C") : number==4 ? Hex("634052") : Hex("38334D");
                    var cell = Panel(track.transform,"Point "+number,new Vector2(x,0),new Vector2(45,46),fill);
                    Label(cell.transform,"Value",new Vector2(0,1),new Vector2(44,34),number.ToString(),22,number==8?Hex("171526"):Hex("FFF1CD"));
                    if(number==4) Label(cell.transform,"Curse Mark",new Vector2(0,-29),new Vector2(44,18),"X",12,Hex("B17BE8"));
                    if(number==8) Label(cell.transform,"Lucky Mark",new Vector2(0,29),new Vector2(44,18),"*",18,Hex("FFD65C"));
                }
                Label(canvas.transform,"Input Hint",new Vector2(0,-346),new Vector2(1180,18),"VISUAL PREVIEW   |   PLAY TO HEAR MUSIC   |   GAMEPLAY REMAINS IN BATTLE",14,Hex("FFF1CD"));
                string hudPrefabPath = Root + "Prefabs/HUD_Style_v01.prefab";
                if (!File.Exists(hudPrefabPath))
                {
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.worldCamera = null;
                    PrefabUtility.SaveAsPrefabAsset(canvasObject,hudPrefabPath);
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                }
                AddLayerRecursively(sceneRoot,30);
                ConfigurePreviewCanvas(canvas,camera);

                var audioObject = new GameObject("Music Sketch - plays only in Play Mode");
                audioObject.transform.SetParent(sceneRoot.transform,false);
                var source = audioObject.AddComponent<AudioSource>();
                source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/MUS_NightMarket_Loop_v01.wav");
                source.loop = true;
                source.playOnAwake = true;
                source.spatialBlend = 0;
                source.volume = 0.35f;

                EditorSceneManager.SaveScene(preview,ScenePath);
                Capture(camera,Root+"Review/ArtPreview_v01.png");
                File.WriteAllText(Root+"Review/validation.json", "{\n  \"scene\": \""+ScenePath+"\",\n  \"heroPrefab\": \""+PrefabPath+"\",\n  \"generatedByUnityEditor\": true,\n  \"gameplayIntegrated\": false,\n  \"verifiedAtUtc\": \""+DateTime.UtcNow.ToString("O")+"\"\n}\n");
                AssetDatabase.ImportAsset(Root+"Review/validation.json");
                Debug.Log("[CodexArt] Created independent ArtPreview scene, hero prefab, HUD preview and audio source. Existing battle scenes unchanged.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Directory.CreateDirectory(Root+"Review");
                File.WriteAllText(Root+"Review/build-error.txt",exception.ToString());
            }
            finally
            {
                if(previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
                if(preview.IsValid() && preview.isLoaded) EditorSceneManager.CloseScene(preview,true);
                building = false;
            }
        }

        static void UpgradePreview()
        {
            if(building) return;
            building = true;
            Scene previousActive = SceneManager.GetActiveScene();
            Scene preview = default;
            bool alreadyLoaded = false;
            try
            {
                preview = SceneManager.GetSceneByPath(ScenePath);
                alreadyLoaded = preview.isLoaded;
                if(alreadyLoaded && preview.isDirty) return;
                if(!alreadyLoaded) preview = EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
                Camera camera = null;
                Canvas canvas = null;
                foreach(var rootObject in preview.GetRootGameObjects())
                {
                    camera = rootObject.GetComponentInChildren<Camera>(true);
                    canvas = rootObject.GetComponentInChildren<Canvas>(true);
                    foreach(var text in rootObject.GetComponentsInChildren<TextMesh>(true))
                    {
                        text.characterSize = 0.12f;
                        if(text.text == "LUCKY READY") text.transform.localScale = Vector3.one*0.8f;
                        if(text.text == "STATIC ART REVIEW") text.transform.localScale = Vector3.one;
                        if(text.text == "No battle logic is running") text.transform.localScale = Vector3.one*0.75f;
                    }
                    foreach(var text in rootObject.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                    {
                        if(text.name == "Wave" || text.name == "Room") text.text = "ROOM 1 / 3";
                        if(text.name == "Input Hint")
                        {
                            text.rectTransform.anchoredPosition = new Vector2(0,-346);
                            text.rectTransform.sizeDelta = new Vector2(1180,18);
                        }
                    }
                }
                if(camera == null || canvas == null) throw new InvalidOperationException("Art preview camera or HUD is missing.");
                string hudPath = Root+"Prefabs/HUD_Style_v01.prefab";
                if(!File.Exists(hudPath))
                {
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.worldCamera = null;
                    PrefabUtility.SaveAsPrefabAsset(canvas.gameObject,hudPath);
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                }
                ConfigurePreviewCanvas(canvas,camera);
                if(File.Exists(PrefabPath))
                {
                    var prefabContents = PrefabUtility.LoadPrefabContents(PrefabPath);
                    try
                    {
                        if(prefabContents.transform.localPosition != Vector3.zero)
                        {
                            prefabContents.transform.localPosition = Vector3.zero;
                            PrefabUtility.SaveAsPrefabAsset(prefabContents,PrefabPath);
                        }
                    }
                    finally { PrefabUtility.UnloadPrefabContents(prefabContents); }
                }
                EditorSceneManager.SaveScene(preview,ScenePath);
                Capture(camera,Root+"Review/ArtPreview_v01.png");
                File.WriteAllText(VersionMarker,"Preview 4: fixed review canvas, readable labels and hero prefab at local origin.\n");
                File.WriteAllText(Root+"Review/validation.json","{\n  \"scene\": \""+ScenePath+"\",\n  \"previewVersion\": 4,\n  \"generatedByUnityEditor\": true,\n  \"gameplayIntegrated\": false,\n  \"verifiedAtUtc\": \""+DateTime.UtcNow.ToString("O")+"\"\n}\n");
                AssetDatabase.ImportAsset(Root+"Review/validation.json");
                Debug.Log("[CodexArt] Updated only the owned art preview: readable labels, room HUD and standalone HUD style prefab.");
            }
            catch(Exception exception)
            {
                Debug.LogException(exception);
                File.WriteAllText(Root+"Review/build-error.txt",exception.ToString());
            }
            finally
            {
                if(previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
                if(!alreadyLoaded && preview.IsValid() && preview.isLoaded) EditorSceneManager.CloseScene(preview,true);
                building = false;
            }
        }

        [MenuItem("Tools/Lucky Roll Art/Open Art Preview")]
        public static void OpenPreview()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(ScenePath)) BuildMissing();
            if (File.Exists(ScenePath) && !File.Exists(VersionMarker) && !SceneManager.GetSceneByPath(ScenePath).isLoaded) UpgradePreview();
            if (File.Exists(ScenePath) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Tools/Lucky Roll Art/Stop Local Change Monitor")]
        public static void StopMonitor()
        {
            Directory.CreateDirectory("Design/Collaboration/Runtime");
            File.WriteAllText("Design/Collaboration/Runtime/STOP", "Stop requested from the Unity art menu.");
            Debug.Log("[CodexArt] Local change monitor stop requested. It checks every ten seconds.");
        }

        static void ConfigureSprite(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if(importer == null) throw new InvalidOperationException("Missing image importer: "+assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        static SpriteRenderer AddSprite(string name,Sprite sprite,Transform parent,Vector2 position,int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent,false);
            go.transform.localPosition = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = spriteMaterial;
            renderer.sortingOrder = order;
            return renderer;
        }

        static void AddWorldLabel(Transform parent,Vector2 position,string value,float scale,Color color)
        {
            var go = new GameObject(value);
            go.transform.SetParent(parent,false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one*scale;
            var text = go.AddComponent<TextMesh>();
            text.font = font; text.fontSize = 48; text.characterSize = 0.12f;
            text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center;
            text.text = value; text.color = color;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material; renderer.sortingOrder = 30;
        }

        static UnityEngine.UI.Image Panel(Transform parent,string name,Vector2 position,Vector2 size,Color color)
        {
            var go = new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent,false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f,0.5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var image = go.GetComponent<UnityEngine.UI.Image>(); image.color = color; image.raycastTarget = false;
            return image;
        }

        static void Label(Transform parent,string name,Vector2 position,Vector2 size,string value,int fontSize,Color color)
        {
            var go = new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Text));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent,false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f,0.5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var text = go.GetComponent<UnityEngine.UI.Text>();
            text.font = font; text.fontSize = fontSize; text.text = value; text.color = color;
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
        }

        static void AddLayerRecursively(GameObject root,int layer)
        {
            root.layer = layer;
            foreach(Transform child in root.transform) AddLayerRecursively(child.gameObject,layer);
        }

        static void ConfigurePreviewCanvas(Canvas canvas,Camera camera)
        {
            // A fixed world-space preview avoids Game View sizing changing the review capture.
            // The standalone HUD prefab remains a normal screen-space overlay for integration.
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            var scaler = canvas.GetComponent<CanvasScaler>();
            if(scaler != null) scaler.enabled = false;
            var rect = canvas.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f,0.5f);
            rect.sizeDelta = new Vector2(1280,720);
            rect.localPosition = new Vector3(0,0,-1);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one*(27f/1280f);
        }

        static void Capture(Camera camera,string target)
        {
            var rt = new RenderTexture(1280,720,24);
            var previous = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            Texture2D capture = null;
            try
            {
                rt.Create();
                camera.targetTexture = rt;
                foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                {
                    if(canvas.worldCamera != camera) continue;
                    var scaler = canvas.GetComponent<CanvasScaler>();
                    if(scaler != null && canvas.renderMode != RenderMode.WorldSpace) { scaler.enabled = false; scaler.enabled = true; }
                }
                Canvas.ForceUpdateCanvases();
                if(GraphicsSettings.currentRenderPipeline != null)
                    RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=rt});
                else { camera.targetTexture=rt; camera.Render(); }
                RenderTexture.active = rt;
                capture = new Texture2D(1280,720,TextureFormat.RGB24,false);
                capture.ReadPixels(new Rect(0,0,1280,720),0,0); capture.Apply();
                File.WriteAllBytes(target,capture.EncodeToPNG());
                AssetDatabase.ImportAsset(target);
            }
            finally
            {
                camera.targetTexture = previousTarget; RenderTexture.active = previous;
                if(capture != null) UnityEngine.Object.DestroyImmediate(capture);
                rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            }
        }

        static Color Hex(string value) { ColorUtility.TryParseHtmlString("#"+value,out Color color); return color; }
    }
}
#endif
