#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LuckyRoll.ArtAssets.EditorTools
{
    // A bounded project-file inbox lets the art workflow request imports without
    // changing editor focus. It cannot execute commands or import outside CodexArt.
    [InitializeOnLoad]
    public static class ArtRefreshBridge
    {
        const string Inbox="Design/Collaboration/Runtime/art-refresh-request.json";
        const string Status="Design/Collaboration/Runtime/art-refresh-status.json";
        const string SessionKey="LuckyRoll.ArtRefreshBridge.LastNonce";
        static double nextCheck;
        [Serializable] class Request { public string nonce; public string[] paths; }
        static ArtRefreshBridge() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(EditorApplication.timeSinceStartup<nextCheck) return;
            nextCheck=EditorApplication.timeSinceStartup+1;
            if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Inbox)) return;
            Request request;
            try { request=JsonUtility.FromJson<Request>(File.ReadAllText(Inbox)); } catch { return; }
            if(request==null || string.IsNullOrEmpty(request.nonce) || request.nonce==SessionState.GetString(SessionKey,"")) return;
            SessionState.SetString(SessionKey,request.nonce);
            try
            {
                if(request.paths==null || request.paths.Length>32) throw new InvalidOperationException("Expected up to 32 owned art paths.");
                string allowed=Path.GetFullPath("Assets/CodexArt/");
                foreach(string candidate in request.paths)
                {
                    if(string.IsNullOrWhiteSpace(candidate)) throw new InvalidOperationException("Empty import path.");
                    string full=Path.GetFullPath(candidate);
                    if(!full.StartsWith(allowed,StringComparison.OrdinalIgnoreCase) || !File.Exists(full)) throw new InvalidOperationException("Only existing files inside Assets/CodexArt may be imported.");
                }
                foreach(string candidate in request.paths) AssetDatabase.ImportAsset(candidate.Replace('\\','/'),ImportAssetOptions.ForceUpdate);
                File.WriteAllText(Status,"{\"nonce\":\""+request.nonce.Replace("\"","")+"\",\"state\":\"import_requested\",\"atUtc\":\""+DateTime.UtcNow.ToString("O")+"\"}");
            }
            catch(Exception exception)
            {
                File.WriteAllText(Status,JsonUtility.ToJson(new BridgeError{nonce=request.nonce,error=exception.Message}));
                Debug.LogException(exception);
            }
        }
        [Serializable] class BridgeError { public string nonce; public string error; }
    }
}
#endif
