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

/// <summary>Build the two-role Survivor release directly from its dedicated sources.</summary>
public static class SurvivorBotRelease
{
    private const string ScenePath = "Assets/Scenes/SurvivorPort.unity";
    private const string SourcePath = "Assets/Port/SurvivorBot/SurvivorBot.txt";
    private const string ScriptPath = "Assets/Port/SurvivorBot/SurvivorBot.asset";
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.GetFullPath(Path.Combine(Project, "../GorillaTagPort/Exports/Survivor-2.1.0-bot-qa"));
    private static Assembly Sdk => Assembly.Load("GT_CustomMapSupportEditor");
    private static Type SdkType(string name) => Sdk.GetType("GT_CustomMapSupportEditor." + name, true);
    private static object Call(Type type, string method, params object[] args) =>
        type.GetMethod(method, Static).Invoke(null, args);

    public static void InspectBuildReport()
    {
        if (Path.GetFileName(Project) != "SurvivorDuoVerify" || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Use the isolated pinned editor.");
        Debug.Log("[Survivor Duo] BuildResult.Succeeded numeric=" + (int)BuildResult.Succeeded);
        var report = BuildReport.GetLatestReport();
        if (report == null) throw new InvalidOperationException("Missing final build report.");
        var summary = report.summary;
        Debug.Log("[Survivor Duo] FINAL BUILD REPORT result=" + summary.result + " errors=" + summary.totalErrors +
            " warnings=" + summary.totalWarnings + " platform=" + summary.platform + " size=" + summary.totalSize);
        Directory.CreateDirectory(Output);
        File.WriteAllText(Path.Combine(Output,"native-build-report.json"),
            "{\"result\":\""+summary.result+"\",\"errors\":"+summary.totalErrors+
            ",\"warnings\":"+summary.totalWarnings+",\"platform\":\""+summary.platform+"\",\"size\":"+summary.totalSize+"}");
        if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0)
            throw new InvalidOperationException("Final native asset-bundle build report failed.");
    }

    private static bool windowsReportPassed, androidReportPassed;

    private static void CapturePlatformReport(string message, string stack, LogType type)
    {
        // The pinned SDK logs these after the previous synchronous BuildAssetBundles returns.
        if (message != "Building Android Asset bundle..." && message != "Creating package.json file...") return;
        bool windows = message == "Building Android Asset bundle...";
        var report = BuildReport.GetLatestReport();
        if (report == null) return;
        var summary = report.summary;
        bool passed = summary.result == BuildResult.Succeeded && summary.totalErrors == 0 &&
            summary.platform == (windows ? BuildTarget.StandaloneWindows64 : BuildTarget.Android);
        if (windows) windowsReportPassed = passed;
        else androidReportPassed = passed;
        string platform = windows ? "windows" : "android";
        File.WriteAllText(Path.Combine(Output, "build-report-" + platform + ".json"),
            "{\"result\":\"" + summary.result + "\",\"errors\":" + summary.totalErrors +
            ",\"warnings\":" + summary.totalWarnings + ",\"platform\":\"" + summary.platform +
            "\",\"size\":" + summary.totalSize + ",\"passed\":" + (passed ? "true" : "false") + "}");
        Debug.Log("[Survivor Duo] PLATFORM REPORT " + platform + " result=" + summary.result +
            " errors=" + summary.totalErrors + " actual=" + summary.platform);
    }

    public static void BuildAndExport()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1" ||
            Path.GetFileName(Project) != "SurvivorDuoVerify")
            throw new InvalidOperationException("Use SurvivorDuoVerify and Unity 6000.1.9f1 in batch mode.");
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
        PrepareScene();
        Capture("entry", new Vector3(0,1.62f,.75f), new Vector3(0,1.72f,7));
        Capture("guard", new Vector3(-3,1.62f,7), new Vector3(-3,.4f,10));
        Capture("roles", new Vector3(0,1.62f,7), new Vector3(0,2.4f,1.75f));
        EditorSceneManager.OpenScene(ScenePath);
        var validator = SdkType("MapValidator");
        if ((bool)Call(validator, "ValidateMap", false, false, false, false))
            throw new InvalidOperationException(ValidationMessages(validator));
        Debug.Log("[Survivor Duo] SDK VALIDATION PASS " + ValidationMessages(validator));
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
            windowsReportPassed = androidReportPassed = false;
            Application.logMessageReceived += CapturePlatformReport;
            try { Call(exporter, "PackageMap", Path.Combine(Output, "SurvivorPort.zip")); }
            finally { Application.logMessageReceived -= CapturePlatformReport; }
            if (!windowsReportPassed || !androidReportPassed)
                throw new InvalidOperationException("A platform build report failed or was not captured. Inspect build-report JSON files.");
            Debug.Log("[Survivor Duo] EXPORT COMPLETE " + Output);
        }
        finally
        {
            SdkType("SceneChecker").GetField("disabled", Static).SetValue(null, false);
            EditorSceneManager.OpenScene(ScenePath);
        }
    }

    // The art verifier calls this same preparation path without exporting bundles.
    public static void PrepareScene()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1" ||
            (Path.GetFileName(Project) != "SurvivorDuoVerify" && Path.GetFileName(Project) != "SurvivorArtVerify"))
            throw new InvalidOperationException("Use an isolated Survivor verification project.");
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var content = GameObject.Find("SurvivorPortContent");
        if (!content) throw new InvalidOperationException("Missing existing Survivor content.");
        SurvivorDuoArt.Apply(content.transform);
        CompanionMarkers.Build(content.transform);
        string code = File.ReadAllText(Path.Combine(Project, "Assets/Port/HandHit.txt")) +
            "\nbuild = \"2.1.0-bot-qa\"\n" +
            File.ReadAllText(Path.Combine(Project, "Assets/Port/MultiplayerCommon.txt")) + "\n" +
            File.ReadAllText(Path.Combine(Project, "Assets/Port/CompanionCommon.txt")) + "\n" +
            File.ReadAllText(Path.Combine(Project, "Assets/Port/SurvivorBot/SurvivorBotDriver.txt")) + "\n" +
            File.ReadAllText(Path.Combine(Project, SourcePath));
        if (!code.Contains("2.1.0-bot-qa") || !code.Contains("SurvivorBotV21") || code.Contains("CoopAdventure"))
            throw new InvalidOperationException("Duo source identity guard failed.");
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
        var status = GameObject.Find("SurvivorStatus").GetComponent<TextMesh>();
        status.text = "SOLO + BOT OR TWO PLAYERS\nENTER THE MARKED START AREA\nFOLLOW YOUR ROLE AND BOT";
        content.transform.Find("EntryInstruction").GetComponent<TextMesh>().text =
            "SOLO + BOT OR TWO PLAYERS\nBOT JOINS AFTER 1.5 SECONDS\nENTER THE MARKED START AREA";
        content.transform.Find("SurvivorDuoGuides/DuoWaveTutorial").GetComponent<TextMesh>().text =
            "REAL PARTNER JOINS? BOT STEPS OUT\nRETURN TO ENTRY TO RESUME WAVE\nYOUR ROLE SWAPS AFTER EACH WAVE";
        GameObject.Find("HandPanel").transform.position = new Vector3(0,1.4f,4);
        GameObject.Find("HandPanelLabel").transform.position = new Vector3(0,1.4f,4.09f);
        GameObject.Find("HandPanel").GetComponent<MeshRenderer>().enabled = false;
        GameObject.Find("HandPanelLabel").GetComponent<MeshRenderer>().enabled = false;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Configure(script);
        Debug.Log("[Survivor Duo] PREPARE COMPLETE version=2.1.0-bot-qa maxPlayers=2");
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
        var rig = new GameObject("Duo verification camera");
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
