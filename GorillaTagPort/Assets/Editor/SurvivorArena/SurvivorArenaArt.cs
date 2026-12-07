using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal static class SurvivorArenaArt
{
    internal const string Folder = "Assets/Port/SurvivorArena/";
    private const string ScenePath = "Assets/Scenes/SurvivorPort.unity";

    [MenuItem("Tools/Port Maps/Apply Survivor Arena Art")]
    public static void ApplyToScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var content = GameObject.Find("MapRoot/SurvivorPortContent")
            ?? throw new InvalidOperationException("Build the Survivor scene before applying its art.");
        Apply(content.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the Survivor scene.");
        AssetDatabase.SaveAssets();
    }

    // Call instead of DressCourse for Survivor in the shared trial builder.
    internal static void Apply(Transform content)
    {
        if (content.name != "SurvivorPortContent" || content.parent?.name != "MapRoot" ||
            content.gameObject.scene.path != ScenePath)
            throw new InvalidOperationException("Survivor art expects the Survivor port content in SurvivorPort.unity.");

        var grove = Require<GameObject>("Grove.fbx");
        var clearing = Require<GameObject>("Clearing.fbx");
        var lanterns = Require<GameObject>("Lanterns.fbx");
        var enemy = Require<GameObject>("Enemy.fbx").GetComponentInChildren<MeshFilter>().sharedMesh;
        var sky = Require<Cubemap>("Dusk.png");
        var descriptor = new SerializedObject(content.parent.GetComponent("MapDescriptor"));
        var painted = GetMaterial("PaintedFacets", "GorillaTag/UberShader");
        painted.SetColor("_BaseColor", Color.white);
        painted.SetFloat("_UseVertexColor", 1);
        painted.EnableKeyword("_USE_VERTEX_COLOR");
        EditorUtility.SetDirty(painted);

        foreach (string name in new[] { "SurvivorScenery", "SurvivorSurroundings", "SurvivorTrim", "EntryArrows", "SurvivorArenaArt" })
        {
            var obsolete = content.Find(name);
            if (obsolete != null) Object.DestroyImmediate(obsolete.gameObject);
        }

        var art = new GameObject("SurvivorArenaArt").transform;
        art.SetParent(content, false);
        Place(grove, art, painted);
        Place(clearing, art, painted);
        Place(lanterns, art, painted);

        // Keep the same SDK-visible renderer on each Luau object.
        for (int i = 1; i <= 8; i++)
        {
            var target = content.Find("Enemy_" + i);
            target.GetComponent<MeshFilter>().sharedMesh = enemy;
            SetRenderer(target.GetComponent<MeshRenderer>(), painted);
        }

        foreach (string name in new[] { "Entry", "ArenaFloor", "ArenaPost_0", "ArenaPost_1", "ArenaPost_2", "ArenaPost_3" })
            content.Find(name).GetComponent<MeshRenderer>().enabled = false;

        var instruction = content.Find("EntryInstruction");
        instruction.localPosition = new Vector3(0, 1.10f, 4.3f);
        instruction.localScale = Vector3.one * .040f;
        var label = instruction.GetComponent<TextMesh>();
        label.text = "FOLLOW THE GREEN ARROWS";
        label.color = new Color(.72f, 1f, .79f);
        var status = content.Find("SurvivorStatus");
        status.localPosition = new Vector3(0, 2.18f, 5f);
        status.localScale = Vector3.one * .050f;
        status.GetComponent<TextMesh>().text = "SURVIVOR ARENA";

        descriptor.FindProperty("AddSkybox").boolValue = true;
        descriptor.FindProperty("CustomSkybox").objectReferenceValue = sky;
        descriptor.FindProperty("CustomSkyboxTint").colorValue = Color.white;
        descriptor.ApplyModifiedPropertiesWithoutUndo();

        var skyPreview = GetMaterial("DuskPreview", "Skybox/Cubemap");
        skyPreview.SetTexture("_Tex", sky);
        skyPreview.SetColor("_Tint", new Color(.5f, .5f, .5f));
        EditorUtility.SetDirty(skyPreview);
        RenderSettings.skybox = skyPreview;
    }

    private static void Place(GameObject model, Transform parent, Material material)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
            SetRenderer(renderer, material);
    }

    private static void SetRenderer(MeshRenderer renderer, Material material)
    {
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static Material GetMaterial(string name, string shaderName)
    {
        string path = Folder + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var shader = Shader.Find(shaderName) ?? throw new InvalidOperationException("Missing shader " + shaderName);
        material = new Material(shader) { name = name };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static T Require<T>(string name) where T : Object =>
        AssetDatabase.LoadAssetAtPath<T>(Folder + name)
        ?? throw new FileNotFoundException("Run the Survivor Arena Blender generator first.", Folder + name);
}

internal sealed class SurvivorArenaModelImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(SurvivorArenaArt.Folder, StringComparison.Ordinal)) return;
        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.bakeAxisConversion = true;
    }

    private void OnPreprocessTexture()
    {
        if (assetPath != SurvivorArenaArt.Folder + "Dusk.png") return;
        var importer = (TextureImporter)assetImporter;
        importer.textureShape = TextureImporterShape.TextureCube;
        importer.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
        importer.maxTextureSize = 512;
    }
}
