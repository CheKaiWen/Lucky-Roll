using System.Collections.Generic;
using System.IO;
using System.Linq;
using LuckyNumber;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds a Resources pack for every cutscene.json under the cutscene folder, so a new cutscene,
/// voice line or music file works as soon as it is dropped in.
/// </summary>
[InitializeOnLoad]
public class CutscenePackBuilder : AssetPostprocessor
{
    const string SourceFolder = "Assets/CodexArt/Cutscenes";
    const string TimelineName = "cutscene.json";
    const string PackFolder = "Assets/Resources/Cutscenes";

    static readonly string[] MediaFolders = { "images/1080p", "voice", "music", "sfx" };

    static CutscenePackBuilder()
    {
        EditorApplication.delayCall += RebuildAll;
    }

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (imported.Concat(deleted).Concat(moved).Any(path => path.StartsWith(SourceFolder)))
            EditorApplication.delayCall += RebuildAll;
    }

    [MenuItem("Tools/Lucky Roll/Rebuild Cutscene Packs")]
    static void RebuildAll()
    {
        if (!AssetDatabase.IsValidFolder(SourceFolder)) return;

        foreach (string folder in AssetDatabase.GetSubFolders(SourceFolder))
        {
            string timelinePath = folder + "/" + TimelineName;
            if (File.Exists(timelinePath)) Build(folder, timelinePath);
        }
    }

    static void Build(string folder, string timelinePath)
    {
        var timeline = AssetDatabase.LoadAssetAtPath<TextAsset>(timelinePath);
        var entries = FindEntries(folder);

        string packPath = $"{PackFolder}/{Path.GetFileName(folder)}.asset";
        var pack = AssetDatabase.LoadAssetAtPath<CutscenePack>(packPath);
        if (pack != null && pack.timeline == timeline && SameEntries(pack.entries, entries)) return;

        if (pack == null)
        {
            Directory.CreateDirectory(PackFolder);
            AssetDatabase.Refresh();
            pack = ScriptableObject.CreateInstance<CutscenePack>();
            AssetDatabase.CreateAsset(pack, packPath);
        }

        pack.timeline = timeline;
        pack.entries = entries;
        EditorUtility.SetDirty(pack);
        AssetDatabase.SaveAssets();
    }

    static List<CutscenePack.Entry> FindEntries(string folder)
    {
        var entries = new List<CutscenePack.Entry>();

        foreach (string media in MediaFolders)
        {
            string mediaFolder = $"{folder}/{media}";
            if (!AssetDatabase.IsValidFolder(mediaFolder)) continue;

            foreach (string guid in AssetDatabase.FindAssets("", new[] { mediaFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(path)) continue;

                entries.Add(new CutscenePack.Entry
                {
                    file = path.Substring(folder.Length + 1),
                    asset = AssetDatabase.LoadMainAssetAtPath(path),
                });
            }
        }

        entries.Sort((a, b) => string.CompareOrdinal(a.file, b.file));
        return entries;
    }

    static bool SameEntries(List<CutscenePack.Entry> a, List<CutscenePack.Entry> b)
    {
        return a.Count == b.Count && a.Zip(b, (x, y) => x.file == y.file && x.asset == y.asset).All(same => same);
    }
}

/// <summary>
/// Codex keeps cutscene art uncompressed, which is right for the editor. A web build cannot carry
/// that, so this adds a WebGL override after its importer has run, and leaves the art untouched.
/// </summary>
public class CutsceneWebTextures : AssetPostprocessor
{
    const string ArtFolder = "Assets/CodexArt/Cutscenes/";
    const string FinalImages = "/images/1080p/";
    const int CrunchQuality = 60;

    public override int GetPostprocessOrder() => 100;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(ArtFolder) || !assetPath.Contains(FinalImages)) return;

        ((TextureImporter)assetImporter).SetPlatformTextureSettings(new TextureImporterPlatformSettings
        {
            name = "WebGL",
            overridden = true,
            maxTextureSize = 1920,
            format = TextureImporterFormat.DXT5Crunched,
            compressionQuality = CrunchQuality,
            crunchedCompression = true,
        });
    }
}
