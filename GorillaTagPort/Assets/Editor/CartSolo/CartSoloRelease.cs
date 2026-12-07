using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class CartSoloRelease
{
    private const string ScenePath = "Assets/Scenes/CartPort.unity";
    private const string SourcePath = "Assets/Port/CartSolo/CartSolo.txt";
    private const string ScriptPath = "Assets/Port/CartSolo/CartSolo.asset";
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.GetFullPath(Path.Combine(Project, "../GorillaTagPort/Exports/Cart-1.3.2-qa"));
    private static Assembly Sdk => Assembly.Load("GT_CustomMapSupportEditor");
    private static Type SdkType(string name) => Sdk.GetType("GT_CustomMapSupportEditor." + name, true);
    private static object Call(Type type, string method, params object[] args) => type.GetMethod(method, Static).Invoke(null, args);

    private static void Guard()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1" || Path.GetFileName(Project) != "CartSoloVerify")
            throw new InvalidOperationException("Use isolated CartSoloVerify and Unity 6000.1.9f1.");
    }

    public static void BuildAndExport()
    {
        Guard();
        using (var stream = File.OpenRead(Path.Combine(Application.dataPath, "Scripts/GT_CustomMapSupportEditor.dll")))
        using (var sha = SHA256.Create())
            Require(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "") == "FD6C8C566AE4C65EF0D2F1D4C9EED2296C2A282E399363FD92120B13D9A2756F", "SDK hash changed.");
        Require(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android), "Android support missing.");
        Require(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64), "Windows support missing.");
        Directory.CreateDirectory(Output);
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var content = GameObject.Find("CartPortContent").transform;
        var collisionSignature = PhysicsSignature(content);
        PrepareSolo(content);
        var artType = typeof(CartDownhillArt).Assembly.GetType("CartSoloArt", true);
        CartDownhillArt.Apply(content);
        artType.GetMethod("Apply", Static).Invoke(null, new object[] { content });
        PrepareFonts(content);
        VerifyScene(content, collisionSignature);
        var script = AttachSolo();
        EditorSceneManager.MarkSceneDirty(scene);
        Require(EditorSceneManager.SaveScene(scene), "Scene save failed.");
        Configure(script);
        CaptureStates();
        EditorSceneManager.OpenScene(ScenePath);
        var validator = SdkType("MapValidator");
        Require(!(bool)Call(validator, "ValidateMap", false, false, false, false), ValidationMessages(validator));
        Debug.Log("[Cart Solo] SDK VALIDATION PASS " + ValidationMessages(validator));
        var exporter = SdkType("MapExporter");
        try
        {
            Call(exporter, "CreateMissingProjectFolders");
            Call(exporter, "ResetPerExportValues");
            Call(validator, "Reset");
            Call(exporter, "PackageScene_new", ScenePath);
            Require(!(bool)Call(validator, "HasErrors"), ValidationMessages(validator));
            string errors = (string)Call(exporter, "GetFormattedExportErrors");
            Require(string.IsNullOrWhiteSpace(errors), errors);
            Call(exporter, "PackageMap", Path.Combine(Output, "CartPort.zip"));
            Require(File.Exists(Path.Combine(Output, "CartPort.zip")), "Missing ZIP.");
            Debug.Log("[Cart Solo] EXPORT COMPLETE " + Output);
        }
        finally
        {
            SdkType("SceneChecker").GetField("disabled", Static).SetValue(null, false);
            EditorSceneManager.OpenScene(ScenePath);
        }
    }

    private static void PrepareSolo(Transform content)
    {
        foreach (var child in content.Cast<Transform>().ToArray())
            if (child.name.StartsWith("CartStart_") || child.name.StartsWith("CartReady_") || child.name.StartsWith("CartReadyLabel_") ||
                child.name.StartsWith("CartSlot_") || child.name.StartsWith("HoverboardDispenser_"))
                Object.DestroyImmediate(child.gameObject);
        content.Find("HoverboardDispenser").localPosition = new Vector3(1.6f, 8.7f, 6);
        EnsureText(content, "CartTopStatus", new Vector3(-4.4f,10.15f,8.9f), "TAKE BOARD AND SWIPE START");
        EnsureText(content, "CartFinishStatus", new Vector3(-4.1f,2f,70), "PASS GATES 1 / 2 / 3");
        var start = content.Find("CartStartPanel");
        if (!start)
        {
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "CartStartPanel";
            panel.transform.SetParent(content, false);
            panel.transform.localPosition = new Vector3(0, 9, 7.5f);
            panel.transform.localScale = new Vector3(.7f,.5f,.12f);
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.GetComponent<Renderer>().sharedMaterial = content.Find("HandPanel").GetComponent<Renderer>().sharedMaterial;
        }
        EnsureText(content, "CartStartLabel", new Vector3(0,9,7.38f), "SWIPE TO\nSTART");
    }

    private static void EnsureText(Transform content, string name, Vector3 position, string text)
    {
        if (content.Find(name)) return;
        var label = new GameObject(name, typeof(TextMesh));
        label.transform.SetParent(content, false);
        label.transform.localPosition = position;
        label.transform.localScale = Vector3.one * .08f;
        var mesh = label.GetComponent<TextMesh>();
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.fontSize = 48;
        mesh.text = text;
    }

    private static void PrepareFonts(Transform content)
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        foreach (var text in content.GetComponentsInChildren<TextMesh>(true))
        {
            if (!text.font)
            {
                text.font = font;
                text.GetComponent<Renderer>().sharedMaterial = font.material;
            }
        }
        foreach (var item in new[] { ("HandPanelLabel", "SWIPE FOR\nNEXT LEVEL", .58f, .36f), ("CartStartLabel", "SWIPE TO\nSTART", .62f, .42f) })
        {
            var text = content.Find(item.Item1).GetComponent<TextMesh>();
            text.text = item.Item2;
            text.transform.localRotation = Quaternion.identity;
            text.font.RequestCharactersInTexture(text.text, text.fontSize);
            var size = text.GetComponent<Renderer>().bounds.size;
            float fit = Mathf.Min(1, Mathf.Min(item.Item3 / size.x, item.Item4 / size.y));
            Require(float.IsFinite(fit) && fit > 0, "Invalid " + item.Item1 + " font bounds.");
            text.transform.localScale *= fit;
        }
        foreach (string name in new[] { "CartStartPanel", "CartStartLabel", "HandPanel", "HandPanelLabel" })
            content.Find(name).GetComponent<Renderer>().enabled = false;
        foreach (string name in new[] { "CartStatus", "CartTopStatus", "CartFinishStatus" })
            content.Find(name).GetComponent<TextMesh>().text = "WALK THROUGH GREEN ARROWS\nTO GO TO THE BOARD STATION";
    }

    private static string[] PhysicsSignature(Transform content) => content.GetComponentsInChildren<Collider>(true)
        .Where(c => new[] { "EntryPad", "DownhillTrack", "LeftRail", "RightRail", "FinishPad" }.Contains(c.name))
        .Select(c => c.name + " " + c.transform.localPosition.ToString("F5") + " " + c.transform.localScale.ToString("F5") + " " + c.transform.localRotation.ToString("F5"))
        .OrderBy(s => s).ToArray();

    private static void VerifyScene(Transform content, string[] physics)
    {
        Require(PhysicsSignature(content).SequenceEqual(physics), "Existing gameplay collider transforms changed.");
        var area = content.Find("HoverboardArea").GetComponent<BoxCollider>();
        Physics.SyncTransforms();
        Require(area.isTrigger && area.bounds.Contains(content.Find("HoverboardDispenser").position), "Official board station outside area.");
        Require(content.Cast<Transform>().Count(t => t.name.StartsWith("HoverboardDispenser")) == 1, "Expected shipped solo board count.");
        Require(content.Find("CartDownhillScenery").GetComponentsInChildren<MeshFilter>().Length == 9, "Missing Blender art.");
        Require(content.Find("CartDownhillScenery").GetComponentsInChildren<Collider>().Length == 0, "Visual art affects physics.");
        foreach (var label in new[] { "CartStatus", "CartTopStatus", "CartFinishStatus", "CartStartLabel", "HandPanelLabel" })
            Require(content.Find(label).GetComponent<TextMesh>().font != null, "Font missing for " + label);
        for (int i = 1; i <= 3; i++)
        {
            var bounds = GameObject.Find("RaceGate0" + i).GetComponent<Renderer>().bounds;
            Require(Mathf.Abs(bounds.center.z - i * 20) < 1, "Gate art/rule mismatch.");
        }
        Debug.Log("[Cart Solo] GEOMETRY PASS original course collider transforms, 9 Blender sections, one official board, fitted fonts/panels.");
    }

    private static TextAsset AttachSolo()
    {
        string code = File.ReadAllText(Path.Combine(Project, SourcePath));
        Require(code.Contains("1.3.2-qa") && !code.Contains("PortNet") && !code.Contains("CoopAdventure"), "Solo identity guard failed.");
        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath);
        var updated = new TextAsset(code);
        if (!asset) { AssetDatabase.CreateAsset(updated, ScriptPath); asset = AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath); }
        else { EditorUtility.CopySerialized(updated, asset); EditorUtility.SetDirty(asset); Object.DestroyImmediate(updated); }
        var descriptor = GameObject.Find("MapRoot").GetComponent("MapDescriptor");
        var serialized = new SerializedObject(descriptor);
        serialized.FindProperty("CustomGamemode").objectReferenceValue = asset;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return asset;
    }

    private static void Configure(TextAsset script)
    {
        var type = SdkType("MapExportSettings");
        var settings = (Object)Call(type, "GetOrCreateSettings");
        void Set(string key, object value) => type.GetField(key, Instance).SetValue(settings, value);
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

    public static void InspectBuildReport()
    {
        Guard();
        var report = BuildReport.GetLatestReport();
        Require(report != null, "Missing saved build report.");
        var s = report.summary;
        string json = "{\"result\":\"" + s.result + "\",\"platform\":\"" + s.platform + "\",\"errors\":" + s.totalErrors +
            ",\"warnings\":" + s.totalWarnings + ",\"bytes\":" + s.totalSize + "}";
        File.WriteAllText(Path.Combine(Output, "native-build-report.json"), json);
        Debug.Log("[Cart Solo] FINAL BUILD REPORT " + json);
        Require(s.result == BuildResult.Succeeded && s.totalErrors == 0, "Final native BuildReport failed.");
    }

    private static string ValidationMessages(Type validator)
    {
        var messages = new List<string>();
        foreach (string field in new[] { "validationErrorsByScene", "validationWarningsByScene" })
            foreach (DictionaryEntry entry in (IDictionary)validator.GetField(field, Static).GetValue(null))
                foreach (object item in (IEnumerable)entry.Value)
                    messages.Add(entry.Key + ": " + item.GetType().GetField("_info", Instance)?.GetValue(item));
        return messages.Count == 0 ? "no SDK validation messages" : string.Join(" | ", messages);
    }

    private static void CaptureStates()
    {
        Capture("entry", new Vector3(0,1.65f,.85f), new Vector3(0,1.8f,5));
        foreach (string label in new[] { "CartStatus", "CartTopStatus", "CartFinishStatus" })
            GameObject.Find(label).GetComponent<TextMesh>().text = "TAKE BOARD FROM THE STATION\nSWIPE THE VISIBLE START PANEL\nEITHER HAND - NO BUTTON NEEDED";
        GameObject.Find("CartStartPanel").GetComponent<Renderer>().enabled = true;
        GameObject.Find("CartStartLabel").GetComponent<Renderer>().enabled = true;
        Capture("boarding", new Vector3(0,9.7f,5.2f), new Vector3(0,9.3f,8));
        Capture("gate1", new Vector3(-1.37f,8.83f,13.6f), new Vector3(-.88f,7.34f,24));
        GameObject.Find("HandPanel").transform.localPosition = new Vector3(0,1.2f,68.8f);
        GameObject.Find("HandPanelLabel").transform.localPosition = new Vector3(0,1.2f,68.71f);
        GameObject.Find("HandPanel").GetComponent<Renderer>().enabled = true;
        GameObject.Find("HandPanelLabel").GetComponent<Renderer>().enabled = true;
        GameObject.Find("CartFinishStatus").GetComponent<TextMesh>().text = "LEVEL CLEAR - GREAT RIDE\nSWIPE FLOATING PANEL FOR NEXT";
        Capture("clear", new Vector3(0,1.65f,67), new Vector3(0,1.6f,70));
    }

    private static void Capture(string name, Vector3 eye, Vector3 target)
    {
        var rig = new GameObject("CartSolo verification camera");
        var camera = rig.AddComponent<Camera>();
        camera.transform.position = eye;
        camera.transform.LookAt(target);
        camera.fieldOfView = 78;
        camera.nearClipPlane = .03f;
        camera.farClipPlane = 200;
        var buffer = new RenderTexture(1600,1000,24);
        var image = new Texture2D(1600,1000,TextureFormat.RGB24,false);
        try
        {
            buffer.Create();
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = buffer });
            RenderTexture.active = buffer;
            image.ReadPixels(new Rect(0,0,1600,1000),0,0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = null;
            buffer.Release();
            Object.DestroyImmediate(buffer); Object.DestroyImmediate(image); Object.DestroyImmediate(rig);
        }
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
