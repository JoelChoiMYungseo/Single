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

/// <summary>Export the frozen coop release directly, independently of multiplayer composition.</summary>
public static class FightingBotRelease
{
    [Serializable]
    private class NativeBuildSummary
    {
        public string result;
        public int errors;
        public int warnings;
        public string platform;
        public int resultValue;
        public string started;
        public string ended;
    }
    private const string ScenePath = "Assets/Scenes/FightingPort.unity";
    private const string SourcePath = "Assets/Port/FightingBot/FightingBot.txt";
    private const string ScriptPath = "Assets/Port/FightingBot/FightingBot.asset";
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.GetFullPath(Path.Combine(Project, "../GorillaTagPort/Exports/Fighting-1.6.0-bot-qa"));
    private static Assembly Sdk => Assembly.Load("GT_CustomMapSupportEditor");
    private static Type SdkType(string name) => Sdk.GetType("GT_CustomMapSupportEditor." + name, true);
    private static object Call(Type type, string method, params object[] args) =>
        type.GetMethod(method, Static).Invoke(null, args);

    public static void InspectBuildReport()
    {
        if (Path.GetFileName(Project) != "FightingCoopVerify" || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Use the isolated pinned editor.");
        foreach (string platform in new[] { "StandaloneWindows64", "Android" })
        {
            string path = Path.Combine(Output, "native-" + platform + ".buildreport");
            if (!File.Exists(path)) throw new FileNotFoundException("Missing platform-native report", path);
            var loaded = UnityEditorInternal.InternalEditorUtility.LoadSerializedFileAndForget(path);
            BuildReport native = null;
            foreach (var item in loaded) if (item is BuildReport current) native = current;
            if (!native || native.summary.platform.ToString() != platform)
                throw new InvalidOperationException("Incorrect report platform " + platform);
            SaveSummary(native.summary, "native-build-report-" + platform + "-reloaded.json");
            if (native.summary.result != BuildResult.Succeeded || native.summary.totalErrors != 0)
                throw new InvalidOperationException("Native report failed for " + platform);
        }
        Debug.Log("[Fighting Coop] BuildResult.Succeeded numeric=" + (int)BuildResult.Succeeded);
        var report = BuildReport.GetLatestReport();
        if (report == null) throw new InvalidOperationException("Missing final build report.");
        var summary = report.summary;
        Debug.Log("[Fighting Coop] FINAL BUILD REPORT result=" + summary.result + " errors=" + summary.totalErrors +
            " warnings=" + summary.totalWarnings + " platform=" + summary.platform + " size=" + summary.totalSize);
        SaveSummary(summary, "native-build-report.json");
        if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0)
            throw new InvalidOperationException("Final native asset-bundle build report failed.");
    }

    private static void SaveSummary(BuildSummary summary, string name)
    {
        File.WriteAllText(Path.Combine(Output, name), JsonUtility.ToJson(new NativeBuildSummary {
            result = summary.result.ToString(), resultValue = (int)summary.result,
            errors = summary.totalErrors, warnings = summary.totalWarnings, platform = summary.platform.ToString(),
            started = summary.buildStartedAt.ToUniversalTime().ToString("O"),
            ended = summary.buildEndedAt.ToUniversalTime().ToString("O") }, true));
    }

    private static void CapturePlatformReport(string message, string stack, LogType type)
    {
        string platform = message.Contains("Building Android Asset bundle") ? "StandaloneWindows64" :
            (message.Contains("Creating package.json file") ? "Android" : null);
        if (platform == null) return;
        var report = BuildReport.GetLatestReport();
        if (report == null || report.summary.platform.ToString() != platform) return;
        SaveSummary(report.summary, "native-build-report-" + platform + "-observed.json");
        string path = Path.Combine(Project, "Library/LastBuild.buildreport");
        if (File.Exists(path)) File.Copy(path, Path.Combine(Output, "native-" + platform + ".buildreport"), true);
    }

    public static void BuildAndExport()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1" ||
            Path.GetFileName(Project) != "FightingCoopVerify")
            throw new InvalidOperationException("Use FightingCoopVerify and Unity 6000.1.9f1 in batch mode.");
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
        var content = GameObject.Find("FightingPortContent");
        if (!content) throw new InvalidOperationException("Missing existing Fighting content.");
        FightingTrainingArt.Apply(content.transform);
        FightingTrainingCoopArt.Apply(content.transform);
        CompanionMarkers.Build(content.transform);
        content.transform.Find("FightingCoopGuide/PartnerInstructions/Words").GetComponent<TextMesh>().text =
            "SOLO BOT JOINS AFTER 1.5S\nREAL PARTNER REPLACES BOT\nBOTH FOLLOW YOUR ROLE";
        content.transform.Find("FightingCoopGuide/TeamInstructions/Words").GetComponent<TextMesh>().text =
            "THREE COUNTERS = NEXT STAGE\nTHREE STAGES = TEAM CLEAR\nSWIPE TO READY OR RETRY";
        string code = File.ReadAllText("Assets/Port/HandHit.txt") + "\n" +
            "build = \"1.6.0-bot-qa\"\n" + File.ReadAllText("Assets/Port/MultiplayerCommon.txt") + "\n" +
            File.ReadAllText("Assets/Port/CompanionCommon.txt") + "\n" + File.ReadAllText(SourcePath) + "\n" +
            File.ReadAllText("Assets/Port/FightingBot/FightingBotActor.txt");
        File.WriteAllText(Path.Combine(Output, "FightingCoop-composed.luau"), code);
        if (!code.Contains("1.6.0-bot-qa") || !code.Contains("PARTNER_COUNTER") || code.Contains("CoopAdventure"))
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
        var status = GameObject.Find("FightingStatus").GetComponent<TextMesh>();
        status.text = "SOLO + BOT OR TWO PLAYERS\nENTER THE MARKED START AREA\nFOLLOW YOUR ROLE AND BOT";
        GameObject.Find("EntryInstruction").GetComponent<TextMesh>().text = "SOLO BOT JOINS AFTER 1.5 SECONDS\nTAKE TURNS BLOCKING AND COUNTERING\nREAL PARTNER REPLACES THE BOT";
        GameObject.Find("HandPanelLabel").GetComponent<TextMesh>().text = "SWIPE TO\nREADY";
        GameObject.Find("HandPanel").GetComponent<MeshRenderer>().enabled = false;
        GameObject.Find("HandPanelLabel").GetComponent<MeshRenderer>().enabled = false;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Configure(script);
        Capture("entry", new Vector3(0,1.62f,.75f), new Vector3(0,1.72f,7));
        Capture("stance", new Vector3(-.9f,1.62f,8.7f), new Vector3(0,1.3f,10));
        Capture("partner", new Vector3(.9f,1.62f,8.7f), new Vector3(0,2.2f,12));
        EditorSceneManager.OpenScene(ScenePath);
        var validator = SdkType("MapValidator");
        if ((bool)Call(validator, "ValidateMap", false, false, false, false))
            throw new InvalidOperationException(ValidationMessages(validator));
        Debug.Log("[Fighting Coop] SDK VALIDATION PASS " + ValidationMessages(validator));
        var exporter = SdkType("MapExporter");
        Application.logMessageReceived += CapturePlatformReport;
        try
        {
            Call(exporter, "CreateMissingProjectFolders");
            Call(exporter, "ResetPerExportValues");
            Call(validator, "Reset");
            Call(exporter, "PackageScene_new", ScenePath);
            if ((bool)Call(validator, "HasErrors")) throw new InvalidOperationException(ValidationMessages(validator));
            string errors = (string)Call(exporter, "GetFormattedExportErrors");
            if (!string.IsNullOrWhiteSpace(errors)) throw new InvalidOperationException(errors);
            Call(exporter, "PackageMap", Path.Combine(Output, "FightingPort.zip"));
            Debug.Log("[Fighting Coop] EXPORT COMPLETE " + Output);
        }
        finally
        {
            Application.logMessageReceived -= CapturePlatformReport;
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
        var rig = new GameObject("Coop verification camera");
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
