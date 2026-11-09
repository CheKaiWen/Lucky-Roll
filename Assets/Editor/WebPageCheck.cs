using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Makes every web build use the game's own page, however the build is started: the Tools menu,
/// File > Build Profiles or Build And Run. Unity's default page leaves out what phones need: fitting
/// the game to the visible screen clear of notches, and asking for the phone to be turned sideways.
/// </summary>
public class WebPageCheck : IPreprocessBuildWithReport
{
    const string Page = "PROJECT:LuckyRoll";

    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.WebGL || PlayerSettings.WebGL.template == Page) return;

        Debug.Log($"Web build: using the Lucky Roll page instead of {PlayerSettings.WebGL.template}");
        PlayerSettings.WebGL.template = Page;
    }
}
