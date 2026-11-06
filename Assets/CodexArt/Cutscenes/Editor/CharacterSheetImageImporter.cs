#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace LuckyRoll.Cutscenes.EditorTools
{
    // Only owned cutscene illustrations use this profile. It does not
    // touch the game's pixel-art folder or any gameplay/scene settings.
    public class CharacterSheetImageImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            const string folder="Assets/CodexArt/Cutscenes/";
            if(!assetPath.StartsWith(folder,StringComparison.Ordinal) || !assetPath.EndsWith(".png",StringComparison.OrdinalIgnoreCase)) return;
            var importer=assetImporter as TextureImporter;
            if(importer==null) return;
            importer.textureType=TextureImporterType.Default;
            importer.filterMode=FilterMode.Bilinear;
            importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.maxTextureSize=4096;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.alphaIsTransparency=true;
        }
    }
}
#endif
