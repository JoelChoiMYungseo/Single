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
public static class SamuraiBotRelease
{
    private const string ScenePath = "Assets/Scenes/SamuraiPort.unity";
    private const string SourcePath = "Assets/Port/SamuraiBot/SamuraiBot.txt";
    private const string ScriptPath = "Assets/Port/SamuraiBot/SamuraiBot.asset";
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.GetFullPath(Path.Combine(Project, "../GorillaTagPort/Exports/Samurai-1.5.0-bot-qa"));
    private static Assembly Sdk => Assembly.Load("GT_CustomMapSupportEditor");
    private static Type SdkType(string name) => Sdk.GetType("GT_CustomMapSupportEditor." + name, true);
    private static object Call(Type type, string method, params object[] args) =>
        type.GetMethod(method, Static).Invoke(null, args);

    public static void InspectBuildReport()
    {
        if (Path.GetFileName(Project) != "SamuraiCoopVerify" || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Use the isolated pinned editor.");
        Debug.Log("[Samurai Coop] BuildResult.Succeeded numeric=" + (int)BuildResult.Succeeded);
        var report = BuildReport.GetLatestReport();
        if (report == null) throw new InvalidOperationException("Missing final build report.");
        var summary = report.summary;
        Debug.Log("[Samurai Coop] FINAL BUILD REPORT result=" + summary.result + " errors=" + summary.totalErrors +
            " warnings=" + summary.totalWarnings + " platform=" + summary.platform + " size=" + summary.totalSize);
        Directory.CreateDirectory(Output);
        File.WriteAllText(Path.Combine(Output,"native-build-report.json"),
            "{\"result\":\"" + summary.result + "\",\"platform\":\"" + summary.platform +
            "\",\"totalErrors\":" + summary.totalErrors + ",\"totalWarnings\":" + summary.totalWarnings + "}");
        if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0)
            throw new InvalidOperationException("Final native asset-bundle build report failed.");
    }

    [Serializable]
    private sealed class PlatformEvidence
    {
        public string platform;
        public string result;
        public int errors;
        public int warnings;
        public string scene;
        public string bundle;
        public string source;
    }

    [Serializable]
    private sealed class PlatformEvidenceList { public PlatformEvidence[] reports; }

    public static void AuditNativePlatforms()
    {
        if(Path.GetFileName(Project)!="SamuraiCoopVerify" || Application.unityVersion!="6000.1.9f1")
            throw new InvalidOperationException("Use the isolated pinned editor.");
        EditorSceneManager.OpenScene(ScenePath);
        var content=GameObject.Find("SamuraiCoopArt");
        if(!content) throw new InvalidOperationException("Missing final cooperative art.");
        var script=AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath);
        if(!script || script.text!=ComposeSource()) throw new InvalidOperationException("Final source differs.");
        var evidence=new List<PlatformEvidence>();
        foreach(var platform in new[]{BuildTarget.StandaloneWindows64,BuildTarget.Android})
        {
            string directory=Path.Combine(Project,"TempSamuraiBotSDK","NativePlatformAudit",platform.ToString());
            Directory.CreateDirectory(directory);
            string bundle=platform==BuildTarget.Android ? "samurai_android_audit" : "samurai_windows_audit";
            var builds=new[]{new AssetBundleBuild{assetBundleName=bundle,assetNames=new[]{ScenePath}}};
            var manifest=BuildPipeline.BuildAssetBundles(directory,builds,BuildAssetBundleOptions.ChunkBasedCompression,platform);
            var report=BuildReport.GetLatestReport();
            if(!manifest || report==null) throw new InvalidOperationException("Missing native platform report "+platform);
            var summary=report.summary;
            evidence.Add(new PlatformEvidence{
                platform=platform.ToString(),result=summary.result.ToString(),errors=(int)summary.totalErrors,
                warnings=(int)summary.totalWarnings,scene=ScenePath,bundle=Path.Combine(directory,bundle),
                source="Independent native bundle build of the final saved cooperative scene; SDK ZIP audited separately."
            });
            if(summary.result!=BuildResult.Succeeded || summary.totalErrors!=0)
                throw new InvalidOperationException("Native platform audit failed "+platform);
            Debug.Log("[Samurai Coop] NATIVE PLATFORM PASS "+platform+" errors="+summary.totalErrors+" warnings="+summary.totalWarnings);
        }
        File.WriteAllText(Path.Combine(Output,"native-platform-reports.json"),
            JsonUtility.ToJson(new PlatformEvidenceList{reports=evidence.ToArray()},true));
    }

    public static string ComposeSource()
    {
        return File.ReadAllText(Path.Combine(Application.dataPath,"Port/HandHit.txt")) + "\n" +
            File.ReadAllText(Path.Combine(Application.dataPath,"Port/MultiplayerCommon.txt")) + "\n" +
            File.ReadAllText(Path.Combine(Application.dataPath,"Port/CompanionCommon.txt")) + "\n" +
            File.ReadAllText(Path.Combine(Application.dataPath,"Port/SamuraiBot/SamuraiBotMotion.txt")) + "\n" +
            File.ReadAllText(Path.Combine(Project,SourcePath));
    }

    public static void BuildMap()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1" ||
            Path.GetFileName(Project) != "SamuraiCoopVerify")
            throw new InvalidOperationException("Use SamuraiCoopVerify and Unity 6000.1.9f1 in batch mode.");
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
        SamuraiPortBuilder.Build();
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var content = GameObject.Find("SamuraiPortContent");
        if (!content) throw new InvalidOperationException("Missing existing Samurai content.");
        for (int slot=2;slot<=4;slot++)
        {
            var peerBlade=GameObject.Find("Blade_"+slot);
            if(peerBlade) UnityEngine.Object.DestroyImmediate(peerBlade);
        }
        var originalBlade=GameObject.Find("Blade");
        if(!originalBlade) throw new InvalidOperationException("Missing original katana mesh.");
        originalBlade.name="SamuraiCoopBlade_1";
        var secondBlade=UnityEngine.Object.Instantiate(originalBlade,content.transform);
        secondBlade.name="SamuraiCoopBlade_2";
        SamuraiCoopArt.Apply(content.transform);
        CompanionMarkers.Build(content.transform);
        string code=ComposeSource();
        if(!code.Contains("SingleSamuraiTwoRoles") || code.Contains("SingleSamuraiNet") ||
            code.Contains("CoopAdventure")) throw new InvalidOperationException("Two-role source identity guard failed.");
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
        PrepareGuidance();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Configure(script);
        Capture("entry",new Vector3(0,1.62f,1.25f),new Vector3(0,2.2f,6));
        Capture("arena",new Vector3(0,1.62f,11),new Vector3(0,1.65f,22));
        Capture("help",new Vector3(-2,1.62f,10.7f),new Vector3(-7.5f,1.9f,7.7f));
        EditorSceneManager.OpenScene(ScenePath);
    }

    public static void BuildAndExport()
    {
        BuildMap();
        var validator = SdkType("MapValidator");
        if ((bool)Call(validator, "ValidateMap", false, false, false, false))
            throw new InvalidOperationException(ValidationMessages(validator));
        Debug.Log("[Samurai Coop] SDK VALIDATION PASS " + ValidationMessages(validator));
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
            Call(exporter, "PackageMap", Path.Combine(Output, "SamuraiPort.zip"));
            Debug.Log("[Samurai Coop] EXPORT COMPLETE " + Output);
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

    private static void PrepareGuidance()
    {
        string[] required={"PortOrigin","SamuraiCoopBlade_1","SamuraiCoopBlade_2","SamuraiHelp","SamuraiPowerPad","SamuraiPowerLabel","SamuraiReachPad","SamuraiReachLabel"};
        foreach(string name in required)
            if(!GameObject.Find(name)) throw new InvalidOperationException("Missing required solo object "+name);
        GameObject.Find("SamuraiSwordGuide").GetComponent<TextMesh>().text=
            "SOLO + BOT OR TWO PLAYERS\nBOT JOINS AFTER 1.5 SECONDS\nENTER YOUR READY CIRCLE";
        GameObject.Find("SamuraiCoopGuide").GetComponent<TextMesh>().text=
            "GOLD: BREAK THE SHIELD\nCYAN: CUT THE EXPOSED CORE\nREAL PLAYER REPLACES THE BOT";
        Font font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        for(int i=1;i<=5;i++)
        {
            var board=GameObject.Find("SamuraiStatus_"+i);
            if(!board) throw new InvalidOperationException("Missing status board "+i);
            board.GetComponent<TextMesh>().text=i==1 ? "SOLO + BOT OR TWO PLAYERS\nENTER YOUR READY CIRCLE" : "";
        }
        GameObject.Find("SamuraiHelp").GetComponent<TextMesh>().text=
            "BOT JOINS AFTER 1.5 SECONDS\nGOLD SHIELD THEN BLUE CORE\nSWAP ROLES BETWEEN WAVES";
        foreach(var text in GameObject.Find("SamuraiPortContent").GetComponentsInChildren<TextMesh>(true))
        {
            if(text.font==null)
            {
                text.font=font;
                text.GetComponent<MeshRenderer>().sharedMaterial=font.material;
            }
            if(text.font==null || text.GetComponent<MeshRenderer>().sharedMaterial==null)
                throw new InvalidOperationException("Text lacks font/material "+text.name);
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

