using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Editor-only factory visuals. Campaign builders own markers and colliders.</summary>
public static class CoopMagneticArt
{
    public const string Folder = "Assets/Port/CoopAdventure/Art/MagneticArt";
    private static Dictionary<string,Material> swatches;

    public static void ApplyEntrance(Transform parent)
    {
        swatches = null;
        Remove(parent, "CoopFactoryEntranceArt");
        var root = Model(parent, "FactoryEntrance", "CoopFactoryEntranceArt");
        Label(root, "CoopFactoryTitle", "RESCUE OUR FRIEND", new Vector3(0,3.67f,7.0f), .055f);
        Label(root, "CoopFactoryReadyHint", "TWO FRIENDS / TWO HANDS", new Vector3(0,2.90f,7.0f), .035f);
        foreach (int side in new[] {-1, 1})
        {
            var ready = Model(root, "MagneticTouchConsole", "CoopReadyArt_" + (side < 0 ? "1" : "2"));
            ready.localPosition = new Vector3(side*1.8f,1.2f,4.25f);
            Label(ready, ready.name + "_Label", "READY", new Vector3(0,.63f,-.25f), .035f);
        }
    }

    public static void Apply(Transform parent)
    {
        swatches = null;
        ApplyZone(parent, "CoopMagnetic", false);
    }

    public static void ApplyExit(Transform parent)
    {
        swatches = null;
        ApplyZone(parent, "CoopFinal", true);
    }

    private static void ApplyZone(Transform parent, string prefix, bool exit)
    {
        string rootName = prefix + "EnvironmentArt";
        Remove(parent, rootName);
        if (!exit)
            Model(parent, "MagneticBridgeShell", rootName);

        AttachConsole(Find(parent, prefix + "NearControl"), "RoleTeal", false);
        AttachConsole(Find(parent, prefix + "FarControl"), "RoleYellow", false);
        AttachConsole(Find(parent, prefix + "Retry"), "Orange", true);
        var bridge = Find(parent, prefix + "Bridge");
        if (bridge)
            AttachBridge(bridge, bridge.GetComponent<BoxCollider>().size.z);
        var status = Find(parent, prefix + "Status");
        if (status && status.TryGetComponent<TextMesh>(out var text))
            text.characterSize = .22f;
        var retryLabel = Find(parent,prefix+"RetryLabel");
        if (retryLabel && retryLabel.TryGetComponent<MeshRenderer>(out var labelRenderer))
            labelRenderer.enabled = false;
    }

    private static Transform Find(Transform parent, string name) =>
        parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(item => item.name == name);

    private static void AttachBridge(Transform marker, float length)
    {
        Remove(marker, marker.name + "Visual");
        // Replace the existing renderer so the code's setVisibility continues
        // to address the same object and its independently owned BoxCollider.
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/MagneticBridgeDeck.fbx");
        var meshes = source.GetComponentsInChildren<MeshFilter>();
        var combines = new List<CombineInstance>();
        var materials = new List<Material>();
        foreach (var mesh in meshes)
        {
            var matrix = Matrix4x4.TRS(new Vector3(0,.15f,0), Quaternion.identity,
                new Vector3(1,1,length/6)) * source.transform.worldToLocalMatrix * mesh.transform.localToWorldMatrix;
            combines.Add(new CombineInstance { mesh = mesh.sharedMesh, transform = matrix });
            materials.Add(MaterialFor(mesh.name));
        }
        var combined = new Mesh { name = marker.name + "ArtMesh" };
        combined.CombineMeshes(combines.ToArray(), false, true);
        string meshPath = Folder + "/Meshes/" + combined.name + ".asset";
        Directory.CreateDirectory(Folder + "/Meshes");
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (saved)
        {
            EditorUtility.CopySerialized(combined, saved);
            UnityEngine.Object.DestroyImmediate(combined);
        }
        else
        {
            AssetDatabase.CreateAsset(combined, meshPath);
            saved = combined;
        }
        var filter = marker.GetComponent<MeshFilter>() ?? marker.gameObject.AddComponent<MeshFilter>();
        var renderer = marker.GetComponent<MeshRenderer>() ?? marker.gameObject.AddComponent<MeshRenderer>();
        filter.sharedMesh = saved;
        renderer.sharedMaterials = materials.ToArray();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static void AttachConsole(Transform marker, string role, bool retry)
    {
        if (!marker)
            return;
        string visualName = marker.name + "Visual";
        Remove(marker, visualName);
        var visual = Model(marker, "MagneticTouchConsole", visualName);
        // The visible palm lies on marker-local z=0, centered at the hit surface.
        visual.localPosition = new Vector3(0,0,.25f);
        var markerRenderer = marker.GetComponent<MeshRenderer>();
        if (markerRenderer)
            markerRenderer.enabled = false;
        var oldSurface = marker.Find(marker.name+"Surface");
        if (oldSurface && oldSurface.TryGetComponent<MeshRenderer>(out var surfaceRenderer))
            surfaceRenderer.enabled = false;
        Label(visual, marker.name + "_Hint", retry ? "RETRY" : role == "RoleTeal" ? "HOLD / PARTNER CROSSES" : "UNLOCK / THEN HOLD",
            new Vector3(0,.68f,-.28f), retry ? .032f : .024f);
        var lampModel = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/MagneticConsoleLamp.fbx");
        var ring = lampModel.GetComponentsInChildren<MeshFilter>().First(part => part.name.EndsWith("__Steel", StringComparison.Ordinal));
        foreach (var state in new[] {"Idle", "Held", "Latched", "Paused"})
        {
            var item = new GameObject(marker.name + "_" + state, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(visual,false);
            item.transform.localPosition = new Vector3(0,.04f,-.30f);
            item.transform.localRotation = ring.transform.localRotation;
            item.transform.localScale = Vector3.one*2.7f;
            item.GetComponent<MeshFilter>().sharedMesh = ring.sharedMesh;
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Swatches()[state == "Idle" ? "CreamLight" : state == "Held" ? role : state == "Latched" ? "Green" : "Orange"];
            renderer.enabled = state == "Idle";
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    private static Transform Model(Transform parent, string filename, string name)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/" + filename + ".fbx");
        if (!asset)
            throw new InvalidOperationException("Missing generated Magnetic art " + filename);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        instance.name = name;
        foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
        {
            renderer.sharedMaterial = MaterialFor(renderer.name);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        return instance.transform;
    }

    private static Material MaterialFor(string name) =>
        Swatches()[name.Substring(name.LastIndexOf("__", StringComparison.Ordinal) + 2)];

    private static Dictionary<string,Material> Swatches()
    {
        if (swatches != null)
            return swatches;
        var result = new Dictionary<string,Material>();
        var palette = JsonUtility.FromJson<Palette>(File.ReadAllText(Folder + "/Palette.json"));
        Directory.CreateDirectory(Folder + "/Materials");
        foreach (var entry in palette.entries)
        {
            string path = Folder + "/Materials/" + entry.name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("GorillaTag/UberShader"));
                AssetDatabase.CreateAsset(material,path);
            }
            ColorUtility.TryParseHtmlString(entry.hex,out var color);
            material.SetColor("_BaseColor",color);
            material.EnableKeyword("_USE_VERTEX_COLOR");
            material.SetFloat("_UseVertexColor",1);
            EditorUtility.SetDirty(material);
            result.Add(entry.name,material);
        }
        swatches = result;
        return swatches;
    }

    private static void Label(Transform parent, string name, string value, Vector3 location, float scale)
    {
        var label = new GameObject(name,typeof(TextMesh));
        label.transform.SetParent(parent,false);
        label.transform.localPosition = location;
        label.transform.localScale = Vector3.one*scale;
        var text = label.GetComponent<TextMesh>();
        text.anchor = TextAnchor.MiddleCenter;
        text.fontSize = 48;
        text.text = value;
        text.color = new Color(.09f,.22f,.24f);
    }

    private static void Remove(Transform parent, string name)
    {
        var old = parent.Find(name);
        if (old)
            UnityEngine.Object.DestroyImmediate(old.gameObject);
    }

    [Serializable] private sealed class Palette { public Swatch[] entries; }
    [Serializable] private sealed class Swatch { public string name; public string hex; }
}
