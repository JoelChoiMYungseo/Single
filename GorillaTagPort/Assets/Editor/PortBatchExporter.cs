using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Runs the pinned SDK's validation and packaging stages without its save dialog.</summary>
public static class PortBatchExporter
{
    private static readonly string[] Games =
        { "Tower", "Magnetic", "Cart", "Survivor", "Samurai", "Echo", "HoseCleaner", "Plunger", "Squishy", "Fighting" };
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private const string EditorSdkSha256 = "FD6C8C566AE4C65EF0D2F1D4C9EED2296C2A282E399363FD92120B13D9A2756F";
    private static Assembly Sdk => Assembly.Load("GT_CustomMapSupportEditor");
    private static Type SdkType(string name) => Sdk.GetType("GT_CustomMapSupportEditor." + name, true);
    private static object Call(Type type, string method, params object[] args) =>
        (type.GetMethod(method, Static) ?? throw new MissingMethodException(type.FullName, method)).Invoke(null, args);

    [MenuItem("Tools/Port Maps/Prepare Open Port Scene for SDK Export")]
    public static void PrepareOpenScene()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        foreach (string game in Games)
        {
            if (scene.path != ScenePath(game)) continue;
            Configure(game);
            Debug.Log("[PortExport] " + game + " selected. Open Tools > Export Maps.");
            return;
        }
        throw new InvalidOperationException("Open a scene in Assets/Scenes named <Game>Port first.");
    }

    public static void ExportAll() => ExportMaps(Games);

    // Refresh the externally packaged rules without regenerating the art scenes.
    public static void ValidateAndSyncAll()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Use Unity 6000.1.9f1 in batch mode.");
        foreach (string game in Games)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath(game));
            PortBuildCommon.AttachLuau("Assets/Port/" + game + "Run.txt", "Assets/Port/" + game + "Run.asset",
                game != "Tower" && game != "Samurai");
            PortBuildCommon.SaveAndRegister(scene, ScenePath(game));
            Configure(game);
            var validator = SdkType("MapValidator");
            if ((bool)Call(validator, "ValidateMap", false, false, false, false))
                throw new InvalidOperationException(game + ": " + ValidationMessages(validator));
            Debug.Log("[PortRelease] " + game + " scripts synced; " + ValidationMessages(validator));
        }
    }

    private static void ExportMaps(IReadOnlyList<string> games)
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Run this command in batch mode using Unity 6000.1.9f1.");
        using (var stream = File.OpenRead(Path.Combine(Application.dataPath, "Scripts/GT_CustomMapSupportEditor.dll")))
        using (var sha = SHA256.Create())
        {
            string hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            if (hash != EditorSdkSha256)
                throw new InvalidOperationException("SDK changed. Use the official Export Maps window until the batch adapter is verified.");
        }
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android) ||
            !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            throw new InvalidOperationException("The SDK needs Android and Windows build support.");
        string output = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Exports",
            "PortSuite-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(output);
        var failures = new List<string>();
        foreach (string game in games)
        {
            try { Export(game, output); }
            catch (Exception e) { failures.Add(game); Debug.LogError("[PortExport] " + game + " failed: " + e); }
        }
        if (failures.Count != 0) throw new InvalidOperationException("Failed exports: " + string.Join(", ", failures));
        Debug.Log($"[PortExport] All {games.Count} maps exported to {output}");
    }

    public static void RebuildAndExportAll()
    {
        if (!Application.isBatchMode)
            throw new InvalidOperationException("Use an isolated project copy in batch mode.");
        PortSuiteBuilder.BuildImplementedMaps();
        ExportAll();
    }

    public static void RebuildAndExportSamurai()
    {
        if (!Application.isBatchMode)
            throw new InvalidOperationException("Use an isolated project copy in batch mode.");
        SevenPortBuilders.BuildSamurai();
        ExportMaps(new[] { "Samurai" });
    }

    public static void RebuildAndExportRemainingSeven()
    {
        if (!Application.isBatchMode)
            throw new InvalidOperationException("Use an isolated project copy in batch mode.");
        SevenPortBuilders.BuildAll();
        ExportMaps(new ArraySegment<string>(Games, 3, 7));
    }

    private static string ScenePath(string game) => "Assets/Scenes/" + game + "Port.unity";

    private static void Configure(string game)
    {
        Type type = SdkType("MapExportSettings");
        var settings = (UnityEngine.Object)Call(type, "GetOrCreateSettings");
        void Set(string field, object value) =>
            (type.GetField(field, Instance) ?? throw new MissingFieldException(type.FullName, field)).SetValue(settings, value);
        string path = ScenePath(game);
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            throw new FileNotFoundException("Missing port scene", path);
        TextAsset script = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Port/" + game + "Run.asset");
        string expected = PortBuildCommon.ReadLuau("Assets/Port/" + game + "Run.txt", game != "Tower" && game != "Samurai");
        if (script == null || script.text != expected)
            throw new InvalidOperationException("Rebuild the map to generate the CUSTOM script: " + game);
        Type modeType = type.GetField("defaultGameMode", Instance).FieldType;
        object custom = Enum.Parse(modeType, "Custom", true);
        var modes = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(modeType));
        modes.Add(custom);
        Set("scenesToExport", new List<string> { path });
        Set("initialScenes", new List<string> { path });
        Set("availableGameModes", modes);
        Set("defaultGameMode", custom);
        Set("customGamemode", script);
        Set("devMode", false);
        Set("maxPlayers", PortBuildCommon.MultiplayerPlayerLimit);
        Set("allowTwentyPlayerRooms", false);
        Set("modioModId", 0L);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
    }

    private static void Export(string game, string output)
    {
        EditorSceneManager.OpenScene(ScenePath(game));
        Configure(game);
        var validator = SdkType("MapValidator");
        var exporter = SdkType("MapExporter");
        var sceneCheck = SdkType("SceneChecker").GetField("disabled", Static);
        // In this SDK ValidateMap returns hasErrors, including when warnings are allowed.
        if ((bool)Call(validator, "ValidateMap", false, false, false, false))
            throw new InvalidOperationException("SDK validation errors: " + ValidationMessages(validator));
        Debug.Log("[PortExport] " + game + " validated: " + ValidationMessages(validator));
        try
        {
            Call(exporter, "CreateMissingProjectFolders");
            Call(exporter, "ResetPerExportValues");
            Call(validator, "Reset");
            Call(exporter, "PackageScene_new", ScenePath(game));
            if ((bool)Call(validator, "HasErrors"))
                throw new InvalidOperationException("SDK scene packaging errors: " + ValidationMessages(validator));
            string sdkErrors = (string)Call(exporter, "GetFormattedExportErrors");
            if (!string.IsNullOrWhiteSpace(sdkErrors)) throw new InvalidOperationException(sdkErrors);
            var origin = GameObject.Find("PortOrigin");
            if (origin == null || Quaternion.Angle(origin.transform.rotation, Quaternion.identity) > .1f)
                throw new InvalidOperationException("The exported scene needs an unrotated PortOrigin for its Luau rules.");
            string path = Path.Combine(output, game + "Port.zip");
            Call(exporter, "PackageMap", path);
            if (!File.Exists(path) || new FileInfo(path).Length == 0) throw new IOException("Missing ZIP: " + path);
            Debug.Log("[PortExport] " + game + " ZIP " + new FileInfo(path).Length + " bytes. " + ValidationMessages(validator));
        }
        finally
        {
            sceneCheck.SetValue(null, false);
            EditorSceneManager.OpenScene(ScenePath(game));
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
                    messages.Add($"{entry.Key}: {item.GetType().GetField("_info", Instance)?.GetValue(item)}");
        }
        return messages.Count == 0 ? "no SDK validation messages" : string.Join(" | ", messages);
    }
}
