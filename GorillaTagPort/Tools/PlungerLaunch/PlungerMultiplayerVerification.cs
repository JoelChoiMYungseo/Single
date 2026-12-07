// Copy into Assets/Editor in the isolated PlungerArtVerify project.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlungerMultiplayerVerification
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static void Run()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Use Unity 6000.1.9f1 batch mode in the isolated project.");
        const string scenePath = "Assets/Scenes/PlungerPort.unity";
        var scene = EditorSceneManager.OpenScene(scenePath);
        var root = scene.GetRootGameObjects().Single(item => item.name == "MapRoot");
        if (root.transform.Find("PlungerPortContent/PlungerLaunchArt") == null)
            throw new InvalidOperationException("The Blender Plunger art is missing.");
        string collisions = ColliderSignature(root);
        foreach (string name in new[] { "PortOrigin", "AimMarker", "HandPanel", "HandPanelLabel", "PlungerStatus" })
            if (GameObject.Find(name) == null) throw new InvalidOperationException("Missing gameplay object " + name);
        for (int i = 0; i < 5; i++)
        {
            var anchor = GameObject.Find("Anchor_" + i);
            if (anchor == null || anchor.GetComponent<BoxCollider>() == null)
                throw new InvalidOperationException("Missing socket collider " + i);
        }
        string script = PortBuildCommon.ReadLuau("Assets/Port/PlungerRun.txt", false);
        if (!script.Contains("1.4.0-mp-qa") || script.Contains("local Trial ="))
            throw new InvalidOperationException("The integrated multiplayer composition is missing.");
        PortBuildCommon.AttachLuau("Assets/Port/PlungerRun.txt", "Assets/Port/PlungerRun.asset", false);
        PortBuildCommon.SaveAndRegister(scene, scenePath);
        PortBatchExporter.PrepareOpenScene();
        var settingsType = SdkType("MapExportSettings");
        var settings = (UnityEngine.Object)settingsType.GetMethod("GetOrCreateSettings", Static).Invoke(null, null);
        if ((int)settingsType.GetField("maxPlayers", Instance).GetValue(settings) != 4)
            throw new InvalidOperationException("Expected four-player SDK settings.");
        var validator = SdkType("MapValidator");
        bool errors = (bool)validator.GetMethod("ValidateMap", Static).Invoke(null, new object[] { false, false, false, false });
        var messages = new List<string>();
        foreach (string field in new[] { "validationErrorsByScene", "validationWarningsByScene" })
        {
            var entries = (IDictionary)validator.GetField(field, Static).GetValue(null);
            foreach (DictionaryEntry entry in entries)
                foreach (object item in (IEnumerable)entry.Value)
                    messages.Add(entry.Key + ": " + item.GetType().GetField("_info", Instance)?.GetValue(item));
        }
        if (errors || messages.Count != 0) throw new InvalidOperationException(string.Join("\n", messages));
        var validatedScene = EditorSceneManager.OpenScene(scenePath);
        var validatedRoot = validatedScene.GetRootGameObjects().Single(item => item.name == "MapRoot");
        if (ColliderSignature(validatedRoot) != collisions) throw new InvalidOperationException("Gameplay colliders changed.");
        using var hash = SHA256.Create();
        string digest = BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(script))).Replace("-", "").ToLowerInvariant();
        string output = Path.Combine(Application.dataPath, "../multiplayer-validation.txt");
        File.WriteAllText(output, "Unity=" + Application.unityVersion + "\nSDK messages=0\nmaxPlayers=4\nBlender art=present\nColliders=preserved\nScript SHA256=" + digest + "\nQuest=not tested\n");
        Debug.Log("[PlungerMultiplayer] SDK validation passed, 0 messages, maxPlayers 4, art and colliders preserved, script " + digest);
    }

    private static Type SdkType(string name) => Assembly.Load("GT_CustomMapSupportEditor")
        .GetType("GT_CustomMapSupportEditor." + name, true);

    private static string ColliderSignature(GameObject root) => string.Join("\n", root.GetComponentsInChildren<Collider>(true)
        .Select(item => item.name + "|" + item.GetType().Name + "|" + item.transform.position + "|" + item.transform.lossyScale)
        .OrderBy(value => value));
}
