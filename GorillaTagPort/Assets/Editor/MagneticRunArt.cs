using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

internal static class MagneticRunArt
{
    internal const string RootName = "MagneticRunLab";
    internal const string ModelFolder = "Assets/Port/MagneticRun/Models";
    private const string ArtFolder = "Assets/Port/MagneticRun";

    [MenuItem("Tools/Magnetic Port/Apply Lab Art to Open Scene")]
    private static void ApplyToOpenScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var content = GameObject.Find("MagneticPortContent");
        if (scene.path != "Assets/Scenes/MagneticPort.unity" || !content || content.scene != scene)
            throw new InvalidOperationException("Open MagneticPort.unity first.");

        Dress(content.transform);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    public static void Dress(Transform content)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + "/MagneticLab.fbx");
        var palette = AssetDatabase.LoadAssetAtPath<TextAsset>(ModelFolder + "/LabPalette.json");
        if (!model || !palette)
            throw new InvalidOperationException("Regenerate the Magnetic Run laboratory in Blender.");

        var materials = LoadMaterials(palette.text);
        foreach (string name in new[] { RootName, "MagneticTrim", "MagneticSurroundings", "MagneticScenery", "EntryArrows" })
        {
            var previous = content.Find(name);
            if (previous)
                UnityEngine.Object.DestroyImmediate(previous.gameObject);
        }

        var lab = (GameObject)PrefabUtility.InstantiatePrefab(model, content);
        lab.name = RootName;
        foreach (var renderer in lab.GetComponentsInChildren<MeshRenderer>())
        {
            int separator = renderer.name.LastIndexOf("__", StringComparison.Ordinal);
            if (separator < 0 || !materials.TryGetValue(renderer.name.Substring(separator + 2), out var material))
                throw new InvalidOperationException("Unknown Magnetic Run material on " + renderer.name);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        for (int i = 0; i < 3; i++)
            content.Find($"MetalGate_{i}").GetComponent<MeshRenderer>().enabled = false;

        // Put the start instruction and the Luau-driven status above the aim line.
        PlaceLabel(content, "EntryInstruction", new Vector3(0, 3.34f, 6.355f), .042f);
        PlaceLabel(content, "MagneticStatus", new Vector3(0, 2.71f, 8.22f), .033f);
        PlaceLabel(content, "MagneticGoal", new Vector3(0, 4.07f, 57.62f), .07f);
    }

    private static void PlaceLabel(Transform content, string name, Vector3 position, float scale)
    {
        var label = content.Find(name);
        label.localPosition = position;
        label.localScale = Vector3.one * scale;
    }

    private static Dictionary<string, Material> LoadMaterials(string json)
    {
        var folder = ArtFolder + "/Materials";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder(ArtFolder, "Materials");
        var shader = Shader.Find("GorillaTag/UberShader");
        if (!shader)
            throw new InvalidOperationException("GorillaTag/UberShader is required.");

        var materials = new Dictionary<string, Material>();
        foreach (var entry in JsonUtility.FromJson<Palette>(json).entries)
        {
            if (!ColorUtility.TryParseHtmlString(entry.hex, out var color))
                throw new InvalidOperationException("Invalid Magnetic Run color " + entry.hex);
            string path = folder + "/" + entry.name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_UseVertexColor", 1f);
            material.EnableKeyword("_USE_VERTEX_COLOR");
            // A small self-lit contribution keeps the palette readable with the SDK's
            // lighting export switched off. Indicators use the stronger palette values.
            material.SetFloat("_EmissionToggle", 1f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * (entry.emission + .20f));
            EditorUtility.SetDirty(material);
            materials.Add(entry.name, material);
        }
        return materials;
    }

    [Serializable]
    private sealed class Palette
    {
        public Swatch[] entries;
    }

    [Serializable]
    private sealed class Swatch
    {
        public string name;
        public string hex;
        public float emission;
    }
}
