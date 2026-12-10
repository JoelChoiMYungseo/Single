using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Export the frozen solo release directly, independently of multiplayer composition.</summary>
public static class SquishyCoopRelease
{
    private const string ScenePath = "Assets/Scenes/SquishyPort.unity";
    private const string ManifestPath = "Assets/Port/SquishyCoop/Sources.json";
    private const string ScriptPath = "Assets/Port/SquishyCoop/SquishyCoop.asset";
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.GetFullPath(Path.Combine(Project, "../GorillaTagPort/Exports/Squishy-2.0.0-coop-qa"));
    private static Assembly Sdk => Assembly.Load("GT_CustomMapSupportEditor");
    private static Type SdkType(string name) => Sdk.GetType("GT_CustomMapSupportEditor." + name, true);
    private static object Call(Type type, string method, params object[] args) =>
        type.GetMethod(method, Static).Invoke(null, args);

    [Serializable]
    private sealed class Sources { public string version; public int maxPlayers; public string[] scripts; }
    public static string Compose()
    {
        var manifest=JsonUtility.FromJson<Sources>(File.ReadAllText(Path.Combine(Project,ManifestPath)));
        if (manifest.maxPlayers!=2) throw new InvalidOperationException("Two-player manifest required.");
        var fragments=new List<string>();
        for (int i=0;i<manifest.scripts.Length;i++)
        {
            fragments.Add(File.ReadAllText(Path.Combine(Application.dataPath,"Port",manifest.scripts[i])));
            if (i==0) fragments.Add("build = \""+manifest.version+"\"");
        }
        return string.Join("\n",fragments);
    }
    [Serializable]
    private sealed class PlatformReport
    {
        public string platform,result,bundleSha256;
        public int errors,warnings;
    }
    [Serializable]
    private sealed class PlatformReports { public PlatformReport[] platforms; }
    private static void VerifyPlatformReports()
    {
        var reports=new List<PlatformReport>();
        foreach (BuildTarget target in new[] { BuildTarget.StandaloneWindows64,BuildTarget.Android })
        {
            string name=target==BuildTarget.Android?"SquishyPort_android":"SquishyPort_win64";
            var build=new AssetBundleBuild { assetBundleName=name,assetNames=new[] { "Assets/Scenes/Exported/SquishyPort.unity" } };
            var manifest=BuildPipeline.BuildAssetBundles(Application.temporaryCachePath,new[] { build },BuildAssetBundleOptions.None,target);
            var summary=BuildReport.GetLatestReport().summary;
            if (!manifest || summary.result!=BuildResult.Succeeded || summary.totalErrors!=0)
                throw new InvalidOperationException("Native build report failed for "+target+": "+summary.result);
            string bundle=Path.Combine(Application.temporaryCachePath,name);
            using (var sha=SHA256.Create())
            using (var stream=File.OpenRead(bundle))
                reports.Add(new PlatformReport { platform=target.ToString(),result=summary.result.ToString(),
                    errors=summary.totalErrors,warnings=summary.totalWarnings,
                    bundleSha256=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant() });
            Debug.Log("[Squishy Co-op] NATIVE REPORT "+target+" "+summary.result+" errors="+summary.totalErrors+" warnings="+summary.totalWarnings);
        }
        File.WriteAllText(Path.Combine(Output,"native-build-reports.json"),JsonUtility.ToJson(new PlatformReports { platforms=reports.ToArray() },true));
    }

    public static void InspectBuildReport()
    {
        if (Path.GetFileName(Project) != "SquishyVerify" || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Use the isolated pinned editor.");
        Debug.Log("[Squishy Co-op] BuildResult.Succeeded numeric=" + (int)BuildResult.Succeeded);
        var report = BuildReport.GetLatestReport();
        if (report == null) throw new InvalidOperationException("Missing final build report.");
        var summary = report.summary;
        Debug.Log("[Squishy Co-op] FINAL BUILD REPORT result=" + summary.result + " errors=" + summary.totalErrors +
            " warnings=" + summary.totalWarnings + " platform=" + summary.platform + " size=" + summary.totalSize);
        if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0)
            throw new InvalidOperationException("Final native asset-bundle build report failed.");
    }

    public static void BuildAndExport()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1" ||
            Path.GetFileName(Project) != "SquishyVerify")
            throw new InvalidOperationException("Use SquishyVerify and Unity 6000.1.9f1 in batch mode.");
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(Path.Combine(Application.dataPath, "Scripts/GT_CustomMapSupportEditor.dll")))
        {
            string hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            if (hash != "FD6C8C566AE4C65EF0D2F1D4C9EED2296C2A282E399363FD92120B13D9A2756F")
                throw new InvalidOperationException("Pinned SDK editor hash differs.");
        }
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            throw new InvalidOperationException("Android Build Support is required.");
        Directory.CreateDirectory(Output);
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var content = GameObject.Find("SquishyPortContent");
        if (!content) throw new InvalidOperationException("Missing existing Squishy content.");
        SquishyCoopMarkers.Build(content.transform);
        SquishySquadArt.Apply(content.transform);
        string code = Compose();
        if (!code.Contains("2.0.0-coop-qa") || !code.Contains("SquishyTwoPlayerCoop") || code.Contains("CoopAdventure"))
            throw new InvalidOperationException("Cooperative source identity guard failed.");
        var script = AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath);
        var updated = new TextAsset(code);
        if (!script)
        {
            AssetDatabase.CreateAsset(updated, ScriptPath);
            script = AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath);
        }
        else
        {
            EditorUtility.CopySerialized(updated, script);
            EditorUtility.SetDirty(script);
            UnityEngine.Object.DestroyImmediate(updated);
        }
        MonoBehaviour descriptor = null;
        foreach (var component in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (component && component.GetType().Name == "MapDescriptor") descriptor = component;
        if (!descriptor) throw new InvalidOperationException("Missing SDK MapDescriptor.");
        var serialized = new SerializedObject(descriptor);
        serialized.FindProperty("CustomGamemode").objectReferenceValue = script;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var status = GameObject.Find("SquishyStatus").GetComponent<TextMesh>();
        status.text = "PARTNER NEEDED\nTWO PLAYERS MUST JOIN\nPROGRESS IS SAVED";
        GameObject.Find("HandPanel").GetComponent<MeshRenderer>().enabled = false;
        GameObject.Find("HandPanelLabel").GetComponent<MeshRenderer>().enabled = false;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Configure(script);
        Capture("entry", new Vector3(0,1.62f,.75f), new Vector3(0,1.72f,7));
        Capture("pickup", new Vector3(-.75f,1.62f,5.42f), new Vector3(.15f,1.08f,9));
        Capture("landing", new Vector3(2.1f,1.62f,8.05f), new Vector3(.1f,1.05f,18));
        EditorSceneManager.OpenScene(ScenePath);
        var validator = SdkType("MapValidator");
        if ((bool)Call(validator, "ValidateMap", false, false, false, false))
            throw new InvalidOperationException(ValidationMessages(validator));
        Debug.Log("[Squishy Co-op] SDK VALIDATION PASS " + ValidationMessages(validator));
        var exporter = SdkType("MapExporter");
        try
        {
            Call(exporter, "CreateMissingProjectFolders");
            Call(exporter, "ResetPerExportValues");
            Call(validator, "Reset");
            Call(exporter, "PackageScene_new", ScenePath);
            if ((bool)Call(validator, "HasErrors")) throw new InvalidOperationException(ValidationMessages(validator));
            string errors = (string)Call(exporter, "GetFormattedExportErrors");
            if (!string.IsNullOrWhiteSpace(errors)) throw new InvalidOperationException(errors);
            VerifyPlatformReports();
            Call(exporter, "PackageMap", Path.Combine(Output, "SquishyPort.zip"));
            Debug.Log("[Squishy Co-op] EXPORT COMPLETE " + Output);
        }
        finally
        {
            SdkType("SceneChecker").GetField("disabled", Static).SetValue(null, false);
            EditorSceneManager.OpenScene(ScenePath);
        }
    }

    private static void Configure(TextAsset script)
    {
        Type type = SdkType("MapExportSettings");
        var settings = (UnityEngine.Object)Call(type, "GetOrCreateSettings");
        void Set(string name, object value) => type.GetField(name, Instance).SetValue(settings, value);
        Type modeType = type.GetField("defaultGameMode", Instance).FieldType;
        object custom = Enum.Parse(modeType, "Custom", true);
        var modes = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(modeType));
        modes.Add(custom);
        Set("scenesToExport", new List<string> { ScenePath });
        Set("initialScenes", new List<string> { ScenePath });
        Set("availableGameModes", modes);
        Set("defaultGameMode", custom);
        Set("customGamemode", script);
        Set("maxPlayers", 2);
        Set("allowTwentyPlayerRooms", false);
        Set("devMode", false);
        Set("modioModId", 0L);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
    }

    private static string ValidationMessages(Type validator)
    {
        var messages = new List<string>();
        foreach (string field in new[] { "validationErrorsByScene", "validationWarningsByScene" })
        {
            var entries = (IDictionary)validator.GetField(field, Static).GetValue(null);
            foreach (DictionaryEntry entry in entries)
                foreach (object item in (IEnumerable)entry.Value)
                    messages.Add(entry.Key + ": " + item.GetType().GetField("_info", Instance)?.GetValue(item));
        }
        return messages.Count == 0 ? "no SDK validation messages" : string.Join(" | ", messages);
    }

    private static void Capture(string name, Vector3 eye, Vector3 target)
    {
        var rig = new GameObject("Solo verification camera");
        var camera = rig.AddComponent<Camera>();
        camera.transform.position = eye;
        camera.transform.LookAt(target);
        camera.fieldOfView = 78;
        camera.nearClipPlane = .03f;
        camera.farClipPlane = 150;
        camera.clearFlags = RenderSettings.skybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        var buffer = new RenderTexture(1600, 1000, 24);
        var image = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
        try
        {
            buffer.Create();
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = buffer };
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = buffer;
            image.ReadPixels(new Rect(0,0,1600,1000),0,0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = null;
            buffer.Release();
            UnityEngine.Object.DestroyImmediate(buffer);
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(rig);
        }
    }
}
