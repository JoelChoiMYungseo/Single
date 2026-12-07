using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Adds the Cart-specific art layer to the existing SDK course.</summary>
internal static class CartDownhillArt
{
    private const string Folder = "Assets/Port/CartDownhill";
    internal const string ModelPath = Folder + "/Models/CartDownhill.fbx";
    internal const string SkyPath = Folder + "/Models/CanyonEvening.png";
    internal const string PrefabPath = Folder + "/CartDownhillScenery.prefab";
    internal const string ScenePath = "Assets/Scenes/CartPort.unity";
    private const string LayerName = "CartDownhillScenery";

    [MenuItem("Tools/Cart Port/Apply Canyon Art to Cart Scene")]
    public static void ApplyAndSave()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException("Open CartPort.unity before applying Cart art.");
        var content = GameObject.Find("MapRoot/CartPortContent");
        if (content == null)
            throw new InvalidOperationException("Run the Cart map builder first.");
        Apply(content.transform);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Could not save the Cart scene.");
        AssetDatabase.SaveAssets();
    }

    internal static void Apply(Transform content)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var sky = AssetDatabase.LoadAssetAtPath<Cubemap>(SkyPath);
        if (model == null || sky == null)
            throw new FileNotFoundException("Regenerate the model and sky with Tools/CartDownhill/build_cart.py.");

        var scenery = SaveSceneryPrefab(model);
        var previous = content.Find(LayerName);
        if (previous != null) Object.DestroyImmediate(previous.gameObject);
        foreach (var name in new[] { "CartScenery", "CartTrim", "CartSurroundings" })
        {
            var placeholder = content.Find(name);
            if (placeholder != null) Object.DestroyImmediate(placeholder.gameObject);
        }

        PrefabUtility.InstantiatePrefab(scenery, content);
        for (int i = 1; i <= 3; i++)
            content.Find($"Checkpoint_{i}").GetComponent<MeshRenderer>().enabled = false;
        content.Find("CartTopTutorial").GetComponent<MeshRenderer>().enabled = false;
        content.Find("FinishSign").GetComponent<MeshRenderer>().enabled = false;
        content.Find("EntryInstruction").localScale = Vector3.one * .052f;
        content.Find("CartStatus").localScale = Vector3.one * .041f;
        content.Find("EntryArrows").GetComponent<MeshRenderer>().sharedMaterial =
            Surface("StartGreen", new Color32(95, 240, 141, 255));
        content.Find("DownhillTrack").GetComponent<MeshRenderer>().sharedMaterial =
            Surface("TrackClay", new Color32(159, 112, 92, 255));
        var rail = Surface("GuardWall", new Color32(133, 94, 99, 255));
        content.Find("LeftRail").GetComponent<MeshRenderer>().sharedMaterial = rail;
        content.Find("RightRail").GetComponent<MeshRenderer>().sharedMaterial = rail;
        content.Find("EntryPad").GetComponent<MeshRenderer>().sharedMaterial =
            Surface("EntryStone", new Color32(109, 100, 112, 255));
        content.Find("FinishPad").GetComponent<MeshRenderer>().sharedMaterial =
            Surface("FinishStone", new Color32(127, 96, 96, 255));
        ConfigureSky(content.parent, sky);
        EditorSceneManager.MarkSceneDirty(content.gameObject.scene);
    }

    private static GameObject SaveSceneryPrefab(GameObject model)
    {
        var root = new GameObject(LayerName);
        try
        {
            var geometry = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            geometry.name = "Blender Meshes";
            var baked = Surface("BlenderFaceColors", Color.white);
            baked.SetFloat("_UseVertexColor", 1);
            baked.EnableKeyword("_USE_VERTEX_COLOR");
            EditorUtility.SetDirty(baked);
            foreach (var renderer in geometry.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = baked;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (prefab == null) throw new IOException($"Could not save {PrefabPath}.");
            return prefab;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static Material Surface(string name, Color color)
    {
        var material = MaterialAsset(name, "GorillaTag/UberShader");
        material.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material MaterialAsset(string name, string shaderName)
    {
        const string materials = Folder + "/Materials";
        if (!AssetDatabase.IsValidFolder(materials)) AssetDatabase.CreateFolder(Folder, "Materials");
        var path = materials + "/" + name + ".mat";
        var asset = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (asset != null) return asset;
        var shader = Shader.Find(shaderName);
        if (shader == null) throw new InvalidOperationException($"Missing shader {shaderName}.");
        asset = new Material(shader) { name = name };
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static void ConfigureSky(Transform mapRoot, Cubemap sky)
    {
        var descriptor = new SerializedObject(mapRoot.GetComponent("MapDescriptor"));
        descriptor.FindProperty("AddSkybox").boolValue = true;
        descriptor.FindProperty("CustomSkybox").objectReferenceValue = sky;
        descriptor.FindProperty("CustomSkyboxTint").colorValue = Color.white;
        descriptor.ApplyModifiedPropertiesWithoutUndo();

        var preview = MaterialAsset("CanyonEvening", "Skybox/Cubemap");
        preview.SetTexture("_Tex", sky);
        preview.SetColor("_Tint", new Color(.5f, .5f, .5f));
        EditorUtility.SetDirty(preview);
        RenderSettings.skybox = preview;
    }
}


