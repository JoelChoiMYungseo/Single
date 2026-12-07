using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Run in the existing isolated Survivor validation copy, preserving the art scene.
public static class SurvivorMultiplayerVerify
{
    public static void Validate()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Use Unity 6000.1.9f1 batch mode.");
        const string scenePath = "Assets/Scenes/SurvivorPort.unity";
        var scene = EditorSceneManager.OpenScene(scenePath);
        PortBuildCommon.AttachLuau("Assets/Port/SurvivorRun.txt", "Assets/Port/SurvivorRun.asset", false);
        EditorSceneManager.SaveScene(scene);
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        Type Sdk(string name) => AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(assembly => assembly.GetTypes()).First(type => type.Name == name);
        typeof(PortBatchExporter).GetMethod("Configure", flags).Invoke(null, new object[] { "Survivor" });
        var script = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Port/SurvivorRun.asset");
        if (!script.text.Contains("1.4.0-mp-qa"))
            throw new InvalidOperationException("Missing integrated multiplayer build identity.");
        var validator = Sdk("MapValidator");
        bool errors = (bool)validator.GetMethod("ValidateMap", flags).Invoke(null, new object[] { false, false, false, false });
        var describe = typeof(PortBatchExporter).GetMethod("ValidationMessages", flags);
        string messages = (string)describe.Invoke(null, new object[] { validator });
        if (errors) throw new InvalidOperationException(messages);
        if (GameObject.Find("SurvivorArenaArt") == null || GameObject.Find("Enemy_8") == null)
            throw new InvalidOperationException("Missing baseline Survivor Blender art or enemy pool.");
        Debug.Log("[SurvivorMultiplayer] SDK validation passed, maxPlayers=4; " + messages);
    }
}
