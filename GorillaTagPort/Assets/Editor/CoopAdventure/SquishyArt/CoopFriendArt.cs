using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class CoopFriendModelImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(CoopFriendArt.Folder + "/Models/", StringComparison.Ordinal)) return;
        var importer = (ModelImporter)assetImporter;
        importer.bakeAxisConversion = true;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.isReadable = true;
    }
}

/// <summary>Editor-only presentation for campaign-owned markers. No gameplay colliders or rules.</summary>
public static class CoopFriendArt
{
    public const string Folder = "Assets/Port/CoopAdventure/Art/SquishyArt";
    public static readonly Vector3 CarryAnchor = new(0, -.27f, .09f);
    public static readonly Vector3 LeftCheekAnchor = new(-.205f, .008f, -.32f);
    public static readonly Vector3 RightCheekAnchor = new(.205f, .008f, -.32f);

    public static void Apply(Transform parent)
    {
        // Marker creation belongs to CoopFriendBuilder. Calling Apply again replaces only our visuals.
        Transform[] markers = parent.GetComponentsInChildren<Transform>(true);
        foreach (Transform marker in markers)
        {
            if (marker.name == "CoopFriend") AttachFriend(marker);
            else if (marker.name.StartsWith("CoopFriendPedestal_", StringComparison.Ordinal))
                AttachPedestal(marker);
            else if (marker.name is "CoopFriendTutorialTarget" or "CoopFriendExitTarget")
                AttachTarget(marker);
        }
    }

    public static void AttachFriend(Transform marker)
    {
        ResetVisuals(marker);
        Skin(marker, "Friend");
        Overlay(marker, "Charge", false);
        Overlay(marker, "Happy", false);
    }

    public static void AttachPedestal(Transform marker)
    {
        ResetVisuals(marker);
        // Code pedestal markers are friend return centres at y=1.10, not floor anchors.
        Skin(marker, "Pedestal", new Vector3(0, -1.10f, 0));
        Overlay(marker, "PedestalReady", true, new Vector3(0, -1.10f, 0));
        Overlay(marker, "PedestalSuccess", false, new Vector3(0, -1.10f, 0));
    }

    public static void AttachTarget(Transform marker)
    {
        ResetVisuals(marker);
        Skin(marker, "TargetFrame");
        Overlay(marker, "TargetIdle", true);
        Overlay(marker, "TargetReady", false);
        Overlay(marker, "TargetSuccess", false);
    }

    public static void CreatePrefabs()
    {
        Directory.CreateDirectory(Folder + "/Prefabs");
        foreach (string kind in new[] { "Friend", "Pedestal", "Target" })
        {
            var root = new GameObject("CoopFriend" + (kind == "Friend" ? "" : kind == "Pedestal" ? "Pedestal_1" : "TutorialTarget"));
            try
            {
                if (kind == "Friend") AttachFriend(root.transform);
                else if (kind == "Pedestal") AttachPedestal(root.transform);
                else AttachTarget(root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Prefabs/" + kind + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        AssetDatabase.SaveAssets();
    }

    private static void ResetVisuals(Transform marker)
    {
        var old = new List<GameObject>();
        foreach (Transform child in marker)
            if (child.name.StartsWith(marker.name + "_Art_", StringComparison.Ordinal))
                old.Add(child.gameObject);
        foreach (GameObject item in old) UnityEngine.Object.DestroyImmediate(item);
    }

    private static void Overlay(Transform marker, string model, bool visible, Vector3 offset = default)
    {
        var overlay = new GameObject(marker.name + "_Art_" + model);
        overlay.transform.SetParent(marker, false);
        Skin(overlay.transform, model, offset);
        overlay.GetComponent<MeshRenderer>().enabled = visible;
    }

    private static void Skin(Transform marker, string model, Vector3 offset = default)
    {
        var filter = marker.GetComponent<MeshFilter>() ?? marker.gameObject.AddComponent<MeshFilter>();
        var renderer = marker.GetComponent<MeshRenderer>() ?? marker.gameObject.AddComponent<MeshRenderer>();
        filter.sharedMesh = Mesh(model, offset);
        renderer.sharedMaterial = CandyMaterial();
        renderer.enabled = true;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static Material CandyMaterial()
    {
        string path = Folder + "/FactoryCandy.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            var shader = Shader.Find("GorillaTag/UberShader");
            if (!shader) throw new InvalidOperationException("Missing official GorillaTag UberShader.");
            material = new Material(shader) { name = "FactoryCandy" };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_UseVertexColor", 1);
        material.EnableKeyword("_USE_VERTEX_COLOR");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Mesh Mesh(string name, Vector3 offset)
    {
        string path = Folder + "/Models/" + name + ".fbx";
        GameObject imported = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!imported) throw new FileNotFoundException("Run Tools/CoopAdventure/SquishyArt/build_art.py", path);
        MeshFilter source = imported.GetComponentInChildren<MeshFilter>();
        if (!source || source.sharedMesh.subMeshCount != 1 ||
            source.sharedMesh.colors32.Length != source.sharedMesh.vertexCount)
            throw new InvalidOperationException("Expected a single vertex-coloured mesh in " + path);
        string bakedPath = Folder + "/" + name + "Mesh.asset";
        var baked = new Mesh { name = "Coop" + name };
        baked.CombineMeshes(new[] { new CombineInstance {
            mesh = source.sharedMesh, transform = Matrix4x4.Translate(offset) * source.transform.localToWorldMatrix
        } });
        Mesh asset = AssetDatabase.LoadAssetAtPath<Mesh>(bakedPath);
        if (!asset)
        {
            AssetDatabase.CreateAsset(baked, bakedPath);
            return baked;
        }
        EditorUtility.CopySerialized(baked, asset);
        EditorUtility.SetDirty(asset);
        UnityEngine.Object.DestroyImmediate(baked);
        return asset;
    }
}
