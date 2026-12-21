using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FindBuilder
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("鋁模找料王/一鍵輸出網頁版")]
    public static void BuildMenu()
    {
        bool ok = DoBuild();
        EditorUtility.DisplayDialog("鋁模找料王", ok ? "輸出完成，在 web 資料夾" : "輸出失敗，看 Console", "OK");
    }
    // build.bat 用指令呼叫這個
    public static void BuildFromCommandLine()
    {
        bool ok = false;
        try { ok = DoBuild(); } catch (Exception e) { Debug.LogException(e); }
        Debug.Log("FINDGAME_RESULT " + (ok ? "Succeeded" : "Failed"));
        EditorApplication.Exit(ok ? 0 : 1);
    }
    static void SetProp(SerializedObject so, string name, int v)
    { var p = so.FindProperty(name); if (p != null) p.intValue = v; else Debug.LogWarning("找不到設定 " + name); }

    static bool DoBuild()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), ScenePath);
        }
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.companyName = "QiJie"; PlayerSettings.productName = "鋁模找料王"; PlayerSettings.runInBackground = true;
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets != null && assets.Length > 0)
        {
            var so = new SerializedObject(assets[0]);
            var t = so.FindProperty("webGLTemplate"); if (t != null) t.stringValue = "PROJECT:R1F";
            SetProp(so, "webGLMaximumMemorySize", 1024); SetProp(so, "activeInputHandler", 0);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;   // vercel.json 有設 header
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.nameFilesAsHashes = true;                          // 每次輸出檔名不同，不會讀到舊的快取
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.template = "PROJECT:R1F";
        AssetDatabase.SaveAssets();

        string outDir = Path.GetFullPath("web");
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);           // 清掉上一次的輸出
        BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = outDir, target = BuildTarget.WebGL, options = BuildOptions.None });
        Debug.Log("FINDGAME_BUILD " + r.summary.result + " errors=" + r.summary.totalErrors + " size=" + r.summary.totalSize);
        return r.summary.result == BuildResult.Succeeded;
    }
}
