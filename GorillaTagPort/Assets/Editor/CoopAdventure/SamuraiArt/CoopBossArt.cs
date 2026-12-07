using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CoopBossArt
{
    public const string ArtPath = "Assets/Port/CoopAdventure/Art/SamuraiArt";
    public const string BossRoot = "CoopGuardianArt";
    public const string ExitRoot = "CoopExitArt";

    [Serializable] private sealed class Swatch { public string name; public string rgb; }
    [Serializable] private sealed class Layout { public Swatch[] palette; public string[] models; }

    /// <summary>Parents are the two zone origins. All model coordinates are zone local.</summary>
    public static void Apply(Transform parent)
    {
        Replace(parent, BuildBoss(MakePalette()), BossRoot);
        foreach (var marker in parent.GetComponentsInChildren<Transform>(true))
            if (marker.name == "CoopBlade_1" || marker.name == "CoopBlade_2") ApplyBlade(marker);
    }

    public static void ApplyBlade(Transform marker)
    {
        var model = Place(marker, "ToySword", marker.name + "Art", MakePalette());
        var renderer = marker.GetComponent<MeshRenderer>();
        var filter = marker.GetComponent<MeshFilter>();
        if (renderer != null && filter != null)
        {
            filter.sharedMesh = model.GetComponent<MeshFilter>().sharedMesh;
            renderer.sharedMaterial = model.GetComponent<MeshRenderer>().sharedMaterial;
            Object.DestroyImmediate(model);
        }
    }

    public static void ApplyExit(Transform parent) => Replace(parent, BuildExit(MakePalette()), ExitRoot);

    [MenuItem("Tools/Coop Adventure/Build Guardian Art Prefabs")]
    public static void BuildPrefabs()
    {
        var materials = MakePalette();
        SavePrefab(BuildBoss(materials), "GuardianArt");
        SavePrefab(BuildExit(materials), "ExitArt");
        var sword = new GameObject("CoopToySwordArt");
        Place(sword.transform, "ToySword", "CoopToySwordMesh", materials);
        SavePrefab(sword, "ToySwordArt");
        AssetDatabase.SaveAssets();
    }

    private static Dictionary<string, Material> MakePalette()
    {
        var source = AssetDatabase.LoadAssetAtPath<TextAsset>(ArtPath + "/SamuraiArtLayout.json");
        if (source == null) throw new FileNotFoundException("Run build_samurai_adventure.py in Blender.");
        var layout = JsonUtility.FromJson<Layout>(source.text);
        var palette = new Dictionary<string, Material>();
        foreach (var swatch in layout.palette)
        {
            string path = ArtPath + "/" + swatch.name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("GorillaTag/UberShader");
                if (shader == null) throw new InvalidOperationException("Missing official Gorilla Tag shader.");
                material = new Material(shader) { name = "CoopGuardian" + swatch.name };
                AssetDatabase.CreateAsset(material, path);
            }
            if (!ColorUtility.TryParseHtmlString("#" + swatch.rgb, out var color))
                throw new InvalidOperationException("Invalid palette color.");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_UseVertexColor", 1);
            material.EnableKeyword("_USE_VERTEX_COLOR");
            EditorUtility.SetDirty(material);
            palette.Add(swatch.name, material);
        }
        return palette;
    }

    private static GameObject BuildBoss(IReadOnlyDictionary<string, Material> materials)
    {
        var root = new GameObject(BossRoot);
        Place(root.transform, "GuardianBody", "CoopGuardianBody", materials);
        Place(root.transform, "ShieldIntact", "CoopGuardianShieldIntact", materials);
        Place(root.transform, "ShieldBroken", "CoopGuardianShieldBroken", materials).GetComponent<MeshRenderer>().enabled = false;
        Place(root.transform, "WeakLocked", "CoopGuardianWeakLocked", materials);
        Place(root.transform, "WeakExposed", "CoopGuardianWeakExposed", materials).GetComponent<MeshRenderer>().enabled = false;
        Place(root.transform, "WeakCut", "CoopGuardianWeakCut", materials).GetComponent<MeshRenderer>().enabled = false;
        Place(root.transform, "RolesRound1", "CoopGuardianRolesRound1", materials);
        Place(root.transform, "RolesRound2", "CoopGuardianRolesRound2", materials).GetComponent<MeshRenderer>().enabled = false;
        Label(root.transform, "CoopGuardianInstruction", "THROW FRIEND  >  CUT CORE",
            new Vector3(0,3.23f,13.40f), .035f);
        return root;
    }

    private static GameObject BuildExit(IReadOnlyDictionary<string, Material> materials)
    {
        var root = new GameObject(ExitRoot);
        Place(root.transform, "ExitFrame", "CoopExitFrame", materials);
        Place(root.transform, "ExitClosed", "CoopExitClosed", materials);
        Place(root.transform, "ExitOpen", "CoopExitOpen", materials).GetComponent<MeshRenderer>().enabled = false;
        Place(root.transform, "ExitSuccess", "CoopExitSuccess", materials).GetComponent<MeshRenderer>().enabled = false;
        Label(root.transform, "CoopExitInstruction", "BRING YOUR FRIEND",
            new Vector3(0,4.91f,12.37f), .028f);
        return root;
    }

    private static GameObject Place(Transform parent, string model, string name,
        IReadOnlyDictionary<string, Material> materials)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPath + "/" + model + ".obj");
        if (source == null) throw new FileNotFoundException("Missing Blender model " + model);
        var meshes = source.GetComponentsInChildren<MeshFilter>();
        var combines = new List<CombineInstance>();
        var tintedMeshes = new List<Mesh>();
        foreach (var filter in meshes)
        {
            if (!materials.TryGetValue(filter.name, out var material))
                throw new InvalidOperationException("Unknown model palette group " + filter.name);
            var tinted = Object.Instantiate(filter.sharedMesh);
            var colors = tinted.colors;
            Color tint = material.GetColor("_BaseColor");
            for (int i = 0; i < colors.Length; i++) colors[i] *= tint;
            tinted.colors = colors;
            tintedMeshes.Add(tinted);
            combines.Add(new CombineInstance { mesh = tinted, transform = filter.transform.localToWorldMatrix });
        }
        var combined = new Mesh { name = model + "Visual" };
        combined.CombineMeshes(combines.ToArray(), true);
        foreach (var mesh in tintedMeshes) Object.DestroyImmediate(mesh);
        string meshPath = ArtPath + "/" + model + "Visual.asset";
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (saved == null) { AssetDatabase.CreateAsset(combined, meshPath); saved = combined; }
        else
        {
            EditorUtility.CopySerialized(combined, saved);
            Object.DestroyImmediate(combined);
            EditorUtility.SetDirty(saved);
        }
        string materialPath = ArtPath + "/VertexPalette.mat";
        var vertexPalette = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (vertexPalette == null)
        {
            vertexPalette = new Material(Shader.Find("GorillaTag/UberShader")) { name = "GuardianVertexPalette" };
            AssetDatabase.CreateAsset(vertexPalette, materialPath);
        }
        vertexPalette.SetColor("_BaseColor", Color.white);
        vertexPalette.SetFloat("_UseVertexColor", 1);
        vertexPalette.EnableKeyword("_USE_VERTEX_COLOR");
        EditorUtility.SetDirty(vertexPalette);
        var instance = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        instance.transform.SetParent(parent, false);
        instance.GetComponent<MeshFilter>().sharedMesh = saved;
        var renderer = instance.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = vertexPalette;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return instance;
    }

    private static void Label(Transform parent, string name, string text, Vector3 position, float size)
    {
        var label = new GameObject(name, typeof(TextMesh));
        label.transform.SetParent(parent, false);
        label.transform.localPosition = position;
        var mesh = label.GetComponent<TextMesh>();
        mesh.text = text;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.fontSize = 64;
        mesh.characterSize = size;
        mesh.color = new Color(1,.94f,.77f);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        mesh.font = font;
        string path = ArtPath + "/InstructionText.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(font.material) { name = "CoopGuardianInstructionText" };
            material.shader = Shader.Find("GUI/Depth Text Shader");
            material.mainTexture = font.material.mainTexture;
            AssetDatabase.CreateAsset(material, path);
        }
        label.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void SavePrefab(GameObject root, string name)
    {
        try { PrefabUtility.SaveAsPrefabAsset(root, ArtPath + "/" + name + ".prefab"); }
        finally { Object.DestroyImmediate(root); }
    }

    private static void Replace(Transform parent, GameObject replacement, string name)
    {
        if (parent == null) throw new ArgumentNullException(nameof(parent));
        var old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        replacement.transform.SetParent(parent, false);
    }
}

internal sealed class CoopBossArtImporter : AssetPostprocessor
{
    private bool IsModel => assetPath.StartsWith(CoopBossArt.ArtPath + "/", StringComparison.Ordinal) &&
        assetPath.EndsWith(".obj", StringComparison.Ordinal);

    private void OnPreprocessModel()
    {
        if (IsModel)
            ((ModelImporter)assetImporter).materialImportMode = ModelImporterMaterialImportMode.None;
    }

    private void OnPostprocessModel(GameObject root)
    {
        if (!IsModel) return;
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            PortArt.BakeDirectionalShade(filter.sharedMesh);
    }
}
