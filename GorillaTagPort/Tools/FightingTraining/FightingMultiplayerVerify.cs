using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FightingMultiplayerVerify
{
    public static void Validate()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Use Unity 6000.1.9f1 batch mode in the isolated Fighting verification copy.");
        const string scenePath = "Assets/Scenes/FightingPort.unity";
        const string combined = "Assets/Port/FightingMultiplayerCombined.txt";
        string expected = PortBuildCommon.ReadLuau("Assets/Port/FightingRun.txt", false);
        // Use the coordinator's manifest composition, including the diagnostic build identifier.
        File.WriteAllText(combined, expected);
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene(scenePath);
        const string scriptPath = "Assets/Port/FightingRun.asset";
        var script = AssetDatabase.LoadAssetAtPath<TextAsset>(scriptPath);
        if (script == null) throw new InvalidOperationException("Missing baseline Fighting TextAsset.");
        var replacement = new TextAsset(expected);
        EditorUtility.CopySerialized(replacement, script);
        UnityEngine.Object.DestroyImmediate(replacement);
        EditorUtility.SetDirty(script);
        var descriptor = GameObject.Find("MapRoot").GetComponents<MonoBehaviour>()
            .First(component => component != null && component.GetType().Name == "MapDescriptor");
        var serialized = new SerializedObject(descriptor);
        serialized.FindProperty("CustomGamemode").objectReferenceValue = script;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        if (GameObject.Find("FightingTrainingArt") == null || GameObject.Find("Opponent") == null)
            throw new InvalidOperationException("The baseline Blender ring or training dummy is missing.");
        foreach (string name in new[] { "HandPanel", "HandPanelLabel", "EntryInstruction", "EntryArrows" })
            if (GameObject.Find(name) == null) throw new InvalidOperationException("Missing gesture UI object " + name);
        var origin = GameObject.Find("PortOrigin").transform.position;
        Physics.SyncTransforms();
        foreach (float side in new[] { -1f, 1f })
        {
            var start = origin + new Vector3(side * 1.1f, .25f, 10.65f);
            if (!Physics.Raycast(start, Vector3.down, .5f))
                throw new InvalidOperationException("Missing floor under fighter spawn " + start);
        }
        EditorSceneManager.SaveScene(scene);
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        var sdk = Assembly.Load("GT_CustomMapSupportEditor");
        Type Sdk(string name) => sdk.GetType("GT_CustomMapSupportEditor." + name, true);
        var settingsType = Sdk("MapExportSettings");
        var settings = (UnityEngine.Object)settingsType.GetMethod("GetOrCreateSettings", flags).Invoke(null, null);
        void Set(string name, object value) => settingsType.GetField(name, flags).SetValue(settings, value);
        var modeType = settingsType.GetField("defaultGameMode", flags).FieldType;
        var custom = Enum.Parse(modeType, "Custom", true);
        var modes = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(modeType));
        modes.Add(custom);
        Set("scenesToExport", new List<string> { scenePath });
        Set("initialScenes", new List<string> { scenePath });
        Set("availableGameModes", modes);
        Set("defaultGameMode", custom);
        Set("customGamemode", script);
        Set("maxPlayers", 4);
        Set("allowTwentyPlayerRooms", false);
        Set("devMode", false);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        if (script.text != expected) throw new InvalidOperationException("CUSTOM text does not match the tested source.");
        var validator = Sdk("MapValidator");
        bool errors = (bool)validator.GetMethod("ValidateMap", flags).Invoke(null, new object[] { false, false, false, false });
        string messages = (string)typeof(PortBatchExporter).GetMethod("ValidationMessages", flags).Invoke(null, new object[] { validator });
        if (errors) throw new InvalidOperationException(messages);
        Debug.Log("[FightingMultiplayer] Unity6000.1.9f1 SDK validation PASS; maxPlayers=4; Blender art and both fighter floor spawns verified; " + messages);
    }
}
