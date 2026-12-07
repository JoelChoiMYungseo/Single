// Copy into the existing isolated HoseCleanerVerify/Assets/Editor before running.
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
using Object = UnityEngine.Object;

public static class HoseCleanerMultiplayerCheck
{
    private const string ScenePath = "Assets/Scenes/HoseCleanerPort.unity";
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    [Serializable]
    private class Result
    {
        public string unityVersion;
        public string checkedAtUtc;
        public string scriptSha256;
        public string networkSha256;
        public int maxPlayers;
        public int dirtPanels;
        public int contentColliders;
        public int contentTriangles;
        public string[] sdkMessages;
    }

    public static void Validate()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Run in batch mode using Unity 6000.1.9f1.");
        string project = Path.GetDirectoryName(Application.dataPath);
        if (!Path.GetFullPath(project).Contains("HoseCleanerVerify"))
            throw new InvalidOperationException("Use the HoseCleanerVerify validation copy.");
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            throw new InvalidOperationException("Android Build Support is required.");
        EditorSceneManager.OpenScene(ScenePath);
        var content = GameObject.Find("HoseCleanerPortContent");
        if (content == null) throw new InvalidOperationException("Missing art scene content.");
        string[] geometryBefore = Geometry(content);
        int panels = 0;
        for (int i = 0; i < 5; i++)
        {
            var panel = GameObject.Find("DirtTarget_" + i);
            if (panel == null || panel.GetComponent<Renderer>() == null || panel.GetComponent<Collider>() == null)
                throw new InvalidOperationException("Missing cleaning panel " + i);
            panels++;
        }
        string script = PortBuildCommon.ReadLuau("Assets/Port/HoseCleanerRun.txt", false);
        string assetPath = "Assets/Port/HoseCleanerRun.asset";
        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
        if (asset == null) throw new InvalidOperationException("Missing existing script asset.");
        var updated = new TextAsset(script);
        EditorUtility.CopySerialized(updated, asset);
        EditorUtility.SetDirty(asset);
        Object.DestroyImmediate(updated);
        var descriptor = GameObject.Find("MapRoot").GetComponents<MonoBehaviour>()
            .First(component => component != null && component.GetType().Name == "MapDescriptor");
        var serialized = new SerializedObject(descriptor);
        serialized.FindProperty("CustomGamemode").objectReferenceValue = asset;
        serialized.FindProperty("MaxPlayers").intValue = 4;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

        var sdk = Assembly.Load("GT_CustomMapSupportEditor");
        var settingsType = sdk.GetType("GT_CustomMapSupportEditor.MapExportSettings", true);
        var settings = (Object)settingsType.GetMethod("GetOrCreateSettings", Static).Invoke(null, null);
        void Set(string field, object value) => settingsType.GetField(field, Instance).SetValue(settings, value);
        var modeType = settingsType.GetField("defaultGameMode", Instance).FieldType;
        var custom = Enum.Parse(modeType, "Custom", true);
        var modes = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(modeType));
        modes.Add(custom);
        Set("scenesToExport", new List<string> { ScenePath });
        Set("initialScenes", new List<string> { ScenePath });
        Set("availableGameModes", modes);
        Set("defaultGameMode", custom);
        Set("customGamemode", asset);
        Set("maxPlayers", 4);
        Set("allowTwentyPlayerRooms", false);
        Set("devMode", false);
        Set("modioModId", 0L);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();

        var validator = sdk.GetType("GT_CustomMapSupportEditor.MapValidator", true);
        bool errors = (bool)validator.GetMethod("ValidateMap", Static)
            .Invoke(null, new object[] { false, false, false, false });
        var messages = new List<string>();
        foreach (string field in new[] { "validationErrorsByScene", "validationWarningsByScene" })
            foreach (DictionaryEntry entry in (IDictionary)validator.GetField(field, Static).GetValue(null))
                foreach (object message in (IEnumerable)entry.Value)
                    messages.Add(field + " " + entry.Key + " " + message);
        if (errors || messages.Count > 0)
            throw new InvalidOperationException("SDK validation " + string.Join("\n", messages));
        // The SDK validator reloads the scene, so reacquire its objects.
        content = GameObject.Find("HoseCleanerPortContent");
        if (content == null) throw new InvalidOperationException("SDK did not restore the art scene.");
        if (!geometryBefore.SequenceEqual(Geometry(content)))
            throw new InvalidOperationException("Script attachment changed scene geometry.");
        if (AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath).text != script)
            throw new InvalidOperationException("Composed TextAsset mismatch.");

        var result = new Result
        {
            unityVersion = Application.unityVersion,
            checkedAtUtc = DateTime.UtcNow.ToString("O"),
            scriptSha256 = Hash(System.Text.Encoding.UTF8.GetBytes(script)),
            networkSha256 = Hash(File.ReadAllBytes("Assets/Port/MultiplayerCommon.txt")),
            maxPlayers = 4,
            dirtPanels = panels,
            contentColliders = content.GetComponentsInChildren<Collider>(true).Length,
            contentTriangles = content.GetComponentsInChildren<MeshFilter>(true)
                .Where(filter => filter.sharedMesh != null).Sum(filter => filter.sharedMesh.triangles.Length / 3),
            sdkMessages = messages.ToArray(),
        };
        Directory.CreateDirectory("Reports/HoseCleaner");
        File.WriteAllText("Reports/HoseCleaner/sdk-validation.json", JsonUtility.ToJson(result, true));
        Debug.Log("[Hose Multiplayer] PASS exact Unity SDK Validation, five panels, four players, preserved art geometry. " +
            JsonUtility.ToJson(result));
    }

    private static string[] Geometry(GameObject content) => content.GetComponentsInChildren<Transform>(true)
        .Select(item =>
        {
            var filter = item.GetComponent<MeshFilter>();
            var mesh = filter != null ? filter.sharedMesh : null;
            string colliders = string.Join(",", item.GetComponents<Collider>()
                .Select(collider => collider.GetType().Name + ":" + collider.bounds.ToString("F5") +
                    ":" + collider.enabled + ":" + collider.isTrigger));
            return item.name + "|" + item.localPosition.ToString("F5") + "|" + item.localRotation.ToString("F5") +
                "|" + item.localScale.ToString("F5") + "|" + colliders + "|" +
                (mesh != null ? AssetDatabase.GetAssetPath(mesh) + ":" + mesh.name + ":" + mesh.vertexCount : "none");
        })
        .OrderBy(value => value).ToArray();

    private static string Hash(byte[] bytes)
    {
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
    }
}
