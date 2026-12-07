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
public static class EchoSoloRelease
{
    private const string ScenePath = "Assets/Scenes/EchoPort.unity";
    private const string SourcePath = "Assets/Port/EchoSolo/EchoSolo.txt";
    private const string ScriptPath = "Assets/Port/EchoSolo/EchoSolo.asset";
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.GetFullPath(Path.Combine(Project, "../GorillaTagPort/Exports/Echo-1.3.2-qa"));
    private static Assembly Sdk => Assembly.Load("GT_CustomMapSupportEditor");
    private static Type SdkType(string name) => Sdk.GetType("GT_CustomMapSupportEditor." + name, true);
    private static object Call(Type type, string method, params object[] args) =>
        type.GetMethod(method, Static).Invoke(null, args);

    public static void InspectBuildReport()
    {
        if (Path.GetFileName(Project) != "EchoSoloVerify" || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Use the isolated pinned editor.");
        Debug.Log("[Echo Solo] BuildResult.Succeeded numeric=" + (int)BuildResult.Succeeded);
        var report = BuildReport.GetLatestReport();
        if (report == null) throw new InvalidOperationException("Missing final build report.");
        var summary = report.summary;
        Debug.Log("[Echo Solo] FINAL BUILD REPORT result=" + summary.result + " errors=" + summary.totalErrors +
            " warnings=" + summary.totalWarnings + " platform=" + summary.platform + " size=" + summary.totalSize);
        Directory.CreateDirectory(Output);
        File.WriteAllText(Path.Combine(Output,"native-build-report.json"),
            "{\"result\":\""+summary.result+"\",\"resultValue\":"+(int)summary.result+
            ",\"errors\":"+summary.totalErrors+",\"warnings\":"+summary.totalWarnings+
            ",\"platform\":\""+summary.platform+"\",\"bytes\":"+summary.totalSize+"}");
        if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0)
            throw new InvalidOperationException("Final native asset-bundle build report failed.");
    }

    public static void BuildAndExport()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1" ||
            Path.GetFileName(Project) != "EchoSoloVerify")
            throw new InvalidOperationException("Use EchoSoloVerify and Unity 6000.1.9f1 in batch mode.");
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
        var content = GameObject.Find("EchoPortContent");
        if (!content) throw new InvalidOperationException("Missing existing Echo content.");
        EchoEscapeArt.Apply(content.transform);
        string code = File.ReadAllText(Path.Combine(Project, SourcePath));
        if (!code.Contains("1.3.2-solo-qa") || code.Contains("SingleEchoNet") || code.Contains("PortNet") || code.Contains("CoopAdventure"))
            throw new InvalidOperationException("Solo source identity guard failed.");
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
        var status = GameObject.Find("EchoStatus").GetComponent<TextMesh>();
        status.text = "FOLLOW GREEN ARROWS\nENTER THE CAVE TO START";
        PrepareHandPanel();
        foreach (string name in new[] { "PortOrigin", "Opponent", "SoundCover_0", "SoundCover_1", "SoundCover_2", "SoundCover_3", "SoundCover_4", "EchoStatus", "HandPanel", "HandPanelLabel" })
            if (!GameObject.Find(name)) throw new InvalidOperationException("Missing required Echo object " + name);
        for (int i=0; i<5; i++)
        {
            var cover=GameObject.Find("SoundCover_"+i);
            if (!cover.GetComponent<BoxCollider>() || !cover.GetComponent<BoxCollider>().enabled)
                throw new InvalidOperationException("Missing hidden-cover collision.");
        }
        if (!GameObject.Find("EchoCrystalCavern")) throw new InvalidOperationException("Missing final cavern art.");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Configure(script);
        Capture("entry", new Vector3(0,1.62f,.75f), new Vector3(0,1.72f,7));
        Capture("pulse", new Vector3(0,1.62f,8.1f), new Vector3(-1,1.25f,18));
        Capture("exit", new Vector3(0,1.62f,44), new Vector3(0,1.5f,51));
        EditorSceneManager.OpenScene(ScenePath);
        var validator = SdkType("MapValidator");
        if ((bool)Call(validator, "ValidateMap", false, false, false, false))
            throw new InvalidOperationException(ValidationMessages(validator));
        Debug.Log("[Echo Solo] SDK VALIDATION PASS " + ValidationMessages(validator));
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
            Call(exporter, "PackageMap", Path.Combine(Output, "EchoPort.zip"));
            Debug.Log("[Echo Solo] EXPORT COMPLETE " + Output);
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
        Set("maxPlayers", 1);
        Set("allowTwentyPlayerRooms", false);
        Set("devMode", false);
        Set("modioModId", 0L);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
    }

    private static void PrepareHandPanel()
    {
        var label = GameObject.Find("HandPanelLabel");
        var text = label.GetComponent<TextMesh>();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.font = font;
        text.characterSize = .42f;
        text.fontSize = 48;
        text.anchor = TextAnchor.MiddleCenter;
        label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        label.transform.localRotation = Quaternion.identity;
        label.transform.localScale = Vector3.one * .08f;
        text.text = "SWIPE FOR\nNEXT LEVEL";
        font.RequestCharactersInTexture(text.text, text.fontSize);
        Bounds bounds = label.GetComponent<Renderer>().bounds;
        float fit = Mathf.Min(1, Mathf.Min(.58f / bounds.size.x, .36f / bounds.size.y));
        label.transform.localScale *= fit;
        if (!float.IsFinite(fit) || fit <= 0) throw new InvalidOperationException("Invalid hand panel text bounds.");
        GameObject.Find("HandPanel").GetComponent<MeshRenderer>().enabled = false;
        label.GetComponent<MeshRenderer>().enabled = false;
        Debug.Log("[Echo Solo] Hand panel font/direction/fitted two-line text verified.");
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
