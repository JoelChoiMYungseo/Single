using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Export the independent two-player pump-and-spray game.</summary>
public static class HoseCleanerBotRelease
{
    private const string ScenePath = "Assets/Scenes/HoseCleanerPort.unity";
    private const string SourcePath = "Assets/Port/HoseCleanerBot/HoseCleanerBot.txt";
    private const string ScriptPath = "Assets/Port/HoseCleanerBot/HoseCleanerBot.asset";
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.GetFullPath(Path.Combine(Project, "../GorillaTagPort/Exports/HoseCleaner-1.6.0-bot-qa"));
    private static Assembly Sdk => Assembly.Load("GT_CustomMapSupportEditor");
    private static Type SdkType(string name) => Sdk.GetType("GT_CustomMapSupportEditor." + name, true);
    private static object Call(Type type, string method, params object[] args) =>
        type.GetMethod(method, Static).Invoke(null, args);

    public static void InspectBuildReport()
    {
        if (Path.GetFileName(Project) != "HoseCleanerBotVerify" || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Use the isolated pinned editor.");
        Debug.Log("[HoseCleaner Coop] BuildResult.Succeeded numeric=" + (int)BuildResult.Succeeded);
        var report = BuildReport.GetLatestReport();
        if (report == null) throw new InvalidOperationException("Missing final build report.");
        var summary = report.summary;
        Debug.Log("[HoseCleaner Coop] FINAL BUILD REPORT result=" + summary.result + " errors=" + summary.totalErrors +
            " warnings=" + summary.totalWarnings + " platform=" + summary.platform + " size=" + summary.totalSize);
        File.WriteAllText(Path.Combine(Output,"native-build-report.json"), "{\"result\":\""+summary.result+"\",\"errors\":"+summary.totalErrors+",\"warnings\":"+summary.totalWarnings+",\"platform\":\""+summary.platform+"\"}");
        if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0)
            throw new InvalidOperationException("Final native asset-bundle build report failed.");
    }

    public static void VerifyWindowsReport()
    {
        if (Path.GetFileName(Project)!="HoseCleanerBotVerify" || Application.unityVersion!="6000.1.9f1")
            throw new InvalidOperationException("Use the isolated pinned editor.");
        const string scene="Assets/Scenes/Exported/HoseCleanerPort.unity";
        string directory=Path.Combine(Output,"NativeWindowsCheck");
        Directory.CreateDirectory(directory);
        var checker=SdkType("SceneChecker").GetField("disabled",Static);
        try
        {
            checker.SetValue(null,true);
            var manifest=BuildPipeline.BuildAssetBundles(directory,new[]{new AssetBundleBuild
            {
                assetBundleName="hosecleanerport_win64",assetNames=new[]{scene}
            }},BuildAssetBundleOptions.None,BuildTarget.StandaloneWindows64);
            if (!manifest) throw new InvalidOperationException("Native Windows bundle check failed.");
            var summary=BuildReport.GetLatestReport().summary;
            if (summary.result!=BuildResult.Succeeded || summary.totalErrors!=0)
                throw new InvalidOperationException("Windows native report failed: "+summary.result);
            string bundle=Path.Combine(directory,"hosecleanerport_win64");
            byte[] packaged;
            using (var zip=ZipFile.OpenRead(Path.Combine(Output,"HoseCleanerPort.zip")))
            using (var stream=zip.GetEntry("HoseCleanerPort_win64").Open())
            using (var memory=new MemoryStream()) {stream.CopyTo(memory); packaged=memory.ToArray();}
            string nativeHash,packageHash;
            using (var sha=SHA256.Create())
            {
                nativeHash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(bundle))).Replace("-","").ToLowerInvariant();
                packageHash=BitConverter.ToString(sha.ComputeHash(packaged)).Replace("-","").ToLowerInvariant();
            }
            string json="{\"result\":\""+summary.result+"\",\"result_enum\":"+(int)summary.result+
                ",\"errors\":"+summary.totalErrors+",\"warnings\":"+summary.totalWarnings+
                ",\"platform\":\""+summary.platform+"\",\"bundle_sha256\":\""+nativeHash+
                "\",\"zip_bundle_sha256\":\""+packageHash+"\",\"bundle_bytes\":"+new FileInfo(bundle).Length+"}";
            File.WriteAllText(Path.Combine(Output,"native-windows-report.json"),json);
            if (nativeHash!=packageHash) throw new InvalidOperationException("Independent Windows bundle differs from the SDK ZIP. "+json);
            Debug.Log("[Hose Coop] WINDOWS REPORT AND EXACT ZIP BUNDLE PASS "+json);
        }
        finally {checker.SetValue(null,false);}
    }

    public static void BuildAndExport()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1" ||
            Path.GetFileName(Project) != "HoseCleanerBotVerify")
            throw new InvalidOperationException("Use HoseCleanerBotVerify and Unity 6000.1.9f1 in batch mode.");
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(Path.Combine(Application.dataPath, "Scripts/GT_CustomMapSupportEditor.dll")))
        {
            string hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            if (hash != "FD6C8C566AE4C65EF0D2F1D4C9EED2296C2A282E399363FD92120B13D9A2756F")
                throw new InvalidOperationException("Pinned SDK editor hash differs.");
        }
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            throw new InvalidOperationException("Android Build Support is required.");
        PlayerSettings.companyName="HoseCleanerBotVerify";
        PlayerSettings.productName="HoseCleanerBotVerify";
        Directory.CreateDirectory(Output);
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var content = GameObject.Find("HoseCleanerPortContent");
        if (!content) throw new InvalidOperationException("Missing existing HoseCleaner content.");
        HoseCleanerCoopBuilder.Build(content.transform);
        CompanionMarkers.Build(content.transform);
        SetGuide("EntryInstruction","SOLO + BOT OR TWO PLAYERS");
        SetGuide("HoseRightHandGuide","ALONE? BOT JOINS AFTER A MOMENT\nYOU AND BOT SWAP PUMP AND SPRAY\nA REAL PARTNER REPLACES THE BOT");
        SetGuide("HoseRecoveryGuide","PARTNER LEFT? BOT WILL JOIN\nRETRY FROM THIS PLATE");
        string code = ComposeSource();
        if (!code.Contains("1.6.0-bot-qa") || !code.Contains("HoseCleanerDuo") || !code.Contains("PortNet") || code.Contains("CoopAdventure"))
            throw new InvalidOperationException("Coop source identity guard failed.");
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
        serialized.FindProperty("MaxPlayers").intValue=2;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var status = GameObject.Find("HoseCleanerStatus").GetComponent<TextMesh>();
        status.text = "SOLO + BOT OR TWO PLAYERS\nENTER YOUR COLORED READY ZONE\nSWAP JOBS AFTER EACH CLEAN PLATE";
        foreach (var text in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.font=font;
            if (!text.GetComponent<MeshRenderer>().sharedMaterial)
                throw new InvalidOperationException("Missing art text material: "+text.name);
        }
        PrepareHandPanel();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Configure(script);
        Capture("entry", new Vector3(0,1.62f,.75f), new Vector3(0,1.72f,7));
        Capture("plate", new Vector3(-.33f,1.55f,8.3f), new Vector3(-1.77f,1.47f,12.3f));
        Capture("exit", new Vector3(0,1.55f,46), new Vector3(0,1.3f,51));
        EditorSceneManager.OpenScene(ScenePath);
        var validator = SdkType("MapValidator");
        if ((bool)Call(validator, "ValidateMap", false, false, false, false))
            throw new InvalidOperationException(ValidationMessages(validator));
        Debug.Log("[HoseCleaner Coop] SDK VALIDATION PASS " + ValidationMessages(validator));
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
            Call(exporter, "PackageMap", Path.Combine(Output, "HoseCleanerPort.zip"));

            Debug.Log("[HoseCleaner Coop] EXPORT COMPLETE " + Output);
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

    public static string ComposeSource()
    {
        return File.ReadAllText(Path.Combine(Project,"Assets/Port/HandHit.txt"))+"\n"+
            File.ReadAllText(Path.Combine(Project,"Assets/Port/MultiplayerCommon.txt"))+"\n"+
            File.ReadAllText(Path.Combine(Project,"Assets/Port/CompanionCommon.txt"))+"\n"+
            File.ReadAllText(Path.Combine(Project,SourcePath));
    }
    private static void SetGuide(string name,string value)
    {
        var item=GameObject.Find(name);
        if (!item || !item.GetComponent<TextMesh>()) throw new InvalidOperationException("Missing tutorial "+name);
        item.GetComponent<TextMesh>().text=value;
    }

    private static void PrepareHandPanel()
    {
        for (int i=1;i<=2;i++)
        {
            var label=GameObject.Find("HoseNextLabel_"+i);
            label.GetComponent<TextMesh>().text="SWIPE FOR\nNEXT AREA";
            var bounds=label.GetComponent<Renderer>().bounds;
            if (bounds.size.x>.581f || bounds.size.y>.361f)
                throw new InvalidOperationException("Next panel text does not fit "+i+" "+bounds.size);
            label.GetComponent<Renderer>().enabled=false;
            GameObject.Find("HoseNext_"+i).GetComponent<Renderer>().enabled=false;
        }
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
