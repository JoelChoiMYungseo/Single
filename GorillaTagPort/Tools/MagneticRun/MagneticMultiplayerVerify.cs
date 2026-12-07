using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Run only in MagneticArtVerify. The saved art scene is the geometry baseline.
public static class MagneticMultiplayerVerify
{
    public static void Run()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Use Unity 6000.1.9f1 batch mode.");
        EditorSceneManager.OpenScene("Assets/Scenes/MagneticPort.unity");
        var root = GameObject.Find("MagneticPortContent");
        if (root == null || GameObject.Find("MagneticRunLab") == null)
            throw new InvalidOperationException("Saved Blender art scene is required.");
        string[] baseline = Colliders(root);
        string source = PortBuildCommon.ReadLuau("Assets/Port/MagneticRun.txt", false);
        PortBuildCommon.AttachLuau("Assets/Port/MagneticRun.txt", "Assets/Port/MagneticRun.asset", false);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();

        const BindingFlags statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        typeof(PortBatchExporter).GetMethod("Configure", statics).Invoke(null, new object[] { "Magnetic" });
        if (PortBuildCommon.MultiplayerPlayerLimit != 4)
            throw new InvalidOperationException("The integration manifest must configure four players.");
        var sdk = Assembly.Load("GT_CustomMapSupportEditor");
        var validator = sdk.GetType("GT_CustomMapSupportEditor.MapValidator", true);
        bool errors = (bool)validator.GetMethod("ValidateMap", statics)
            .Invoke(null, new object[] { false, false, false, false });
        string messages = (string)typeof(PortBatchExporter).GetMethod("ValidationMessages", statics)
            .Invoke(null, new object[] { validator });
        Debug.Log("[MagneticMultiplayer] SDK Validation " + messages);
        if (errors) throw new InvalidOperationException("SDK validation failed " + messages);
        root = GameObject.Find("MagneticPortContent");
        if (root == null || !baseline.SequenceEqual(Colliders(root)))
            throw new InvalidOperationException("Collider baseline changed.");
        for (int i = 0; i < 3; i++)
        {
            var zone = GameObject.Find("GravityZone_" + i);
            var gravity = zone.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "BasicGravityZoneSettings");
            float value = new SerializedObject(gravity).FindProperty("gravityStrength").floatValue;
            if (value != (i == 1 ? -3 : -6)) throw new InvalidOperationException("Gravity baseline changed.");
        }
        Debug.Log($"[MagneticMultiplayer] PASS Unity {Application.unityVersion}, CUSTOM, maxPlayers=4, " +
            $"{baseline.Length} collider signatures preserved, gravity -6/-3/-6, script {source.Length} chars.");
    }

    private static string[] Colliders(GameObject root) => root.GetComponentsInChildren<Collider>(true)
        .Select(c => $"{c.name}:{c.GetType().Name}:{c.isTrigger}:{c.bounds.center:F4}:{c.bounds.size:F4}")
        .OrderBy(value => value, StringComparer.Ordinal).ToArray();
}
