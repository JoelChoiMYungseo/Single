using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Run in the existing art verification copy, leaving the shared scene and QA ZIP intact.
public static class SquishyMultiplayerVerification
{
    public static void Validate()
    {
        string project = Path.GetDirectoryName(Application.dataPath);
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1" ||
            Path.GetFileName(project) != "SquishyVerify")
            throw new InvalidOperationException("Use SquishyVerify with Unity 6000.1.9f1 in batch mode.");
        EditorSceneManager.OpenScene("Assets/Scenes/SquishyPort.unity");
        if (GameObject.Find("SquishySquadArt") == null)
            throw new InvalidOperationException("Expected the existing Blender art baseline.");
        string code = string.Join("\n", Array.ConvertAll(
            new[] { "HandHit", "MultiplayerCommon", "SquishyRun" },
            name => File.ReadAllText(Path.Combine(Application.dataPath, "Port", name + ".txt"))));
        string assetPath = "Assets/Port/SquishyRun.asset";
        var script = AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
        var updated = new TextAsset(code);
        EditorUtility.CopySerialized(updated, script);
        UnityEngine.Object.DestroyImmediate(updated);
        EditorUtility.SetDirty(script);
        var sdk = Assembly.Load("GT_CustomMapSupportEditor");
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        const BindingFlags instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        Type settingsType = sdk.GetType("GT_CustomMapSupportEditor.MapExportSettings", true);
        var settings = (UnityEngine.Object)settingsType.GetMethod("GetOrCreateSettings", flags).Invoke(null, null);
        void Set(string name, object value) => settingsType.GetField(name, instance).SetValue(settings, value);
        var modeType = settingsType.GetField("defaultGameMode", instance).FieldType;
        object custom = Enum.Parse(modeType, "Custom", true);
        var modes = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(modeType));
        modes.Add(custom);
        Set("scenesToExport", new List<string> { "Assets/Scenes/SquishyPort.unity" });
        Set("initialScenes", new List<string> { "Assets/Scenes/SquishyPort.unity" });
        Set("availableGameModes", modes);
        Set("defaultGameMode", custom);
        Set("customGamemode", script);
        Set("maxPlayers", 4);
        Set("allowTwentyPlayerRooms", false);
        Set("devMode", false);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        Type validator = sdk.GetType("GT_CustomMapSupportEditor.MapValidator", true);
        bool errors = (bool)validator.GetMethod("ValidateMap", flags).Invoke(null,
            new object[] { false, false, false, false });
        string messages = (string)typeof(PortBatchExporter).GetMethod("ValidationMessages", flags)
            .Invoke(null, new object[] { validator });
        if (errors) throw new InvalidOperationException(messages);
        Debug.Log("[Squishy Multiplayer] SDK VALIDATION PASS, maxPlayers=4, Blender art present, " + messages);
    }
}
