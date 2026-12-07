using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Applies the Blender art to the existing Echo scene and Luau-bound renderers.</summary>
public static class EchoEscapeArt
{
    public const string ScenePath = "Assets/Scenes/EchoPort.unity";
    private const string Folder = "Assets/Port/EchoEscape";
    public const string TrialPath = Folder + "/EchoEscapeArtTrial.unity";
    private const string CaveName = "EchoCrystalCavern";

    public static void ApplyDuo(Transform content) => EchoDuoArt.Apply(content);

    [Serializable]
    private class ModelSet { public Model[] models; }

    [Serializable]
    private class Model
    {
        public string name;
        public Vector3[] points;
        public int[] triangles;
        public string[] colors;
    }

    [MenuItem("Tools/Port Maps/Build Echo Escape Art Trial")]
    public static void BuildTrial()
    {
        var scene = PortBuildCommon.OpenOrCopyScene(ScenePath);
        var content = GameObject.Find("EchoPortContent");
        if (content == null)
            throw new InvalidOperationException("Build the Echo Escape base scene first.");
        Apply(content.transform);
        if (!EditorSceneManager.SaveScene(scene, TrialPath, saveAsCopy: true))
            throw new IOException("Could not save the Echo art trial.");
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(TrialPath);
    }

    public static void Apply(Transform content)
    {
        if (content.name != "EchoPortContent")
            throw new ArgumentException("Expected EchoPortContent.", nameof(content));
        var models = AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + "/EchoCave.meshes.json");
        if (models == null)
            throw new FileNotFoundException("Run Tools/EchoEscape/build_echo_cave.py in Blender first.");
        var meshes = new Dictionary<string, Mesh>();
        foreach (var model in JsonUtility.FromJson<ModelSet>(models.text).models)
            meshes.Add(model.name, BakeMesh(model));

        var facet = Material("CavernFacets", Color.white, true);
        var floor = Material("CavernFloor", new Color32(52, 31, 70, 255));
        var exit = Material("EscapePad", new Color32(24, 104, 124, 255));
        foreach (string oldName in new[] { "EchoScenery", "EchoTrim", "EchoSurroundings", "EntryArrows", CaveName })
        {
            var old = content.Find(oldName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        }

        var cavern = new GameObject(CaveName).transform;
        cavern.SetParent(content, false);
        foreach (string zone in new[] { "CavernEntry", "CavernMiddle", "CavernExit" })
        {
            var chunk = new GameObject(zone, typeof(MeshFilter), typeof(MeshRenderer));
            chunk.transform.SetParent(cavern, false);
            SetModel(chunk.transform, meshes[zone], facet);
        }
        for (int i = 0; i < 5; i++)
            SetModel(Require(content, "SoundCover_" + i), meshes["SoundCover"], facet);
        SetModel(Require(content, "Opponent"), meshes["Hunter"], facet);
        foreach (string part in new[] { "Entry", "CourseFloor" })
            Require(content, part).GetComponent<MeshRenderer>().sharedMaterial = floor;
        Require(content, "GoalPad").GetComponent<MeshRenderer>().sharedMaterial = exit;

        PortBuildCommon.Text(cavern, "EntryTitle", "ECHO ESCAPE", new Vector3(0, 3.34f, 5.58f), .067f);
        var instruction = Require(content, "EntryInstruction");
        instruction.localPosition = new Vector3(0, 3.02f, 5.58f);
        instruction.localScale = Vector3.one * .034f;
        var entryText = instruction.GetComponent<TextMesh>();
        entryText.text = "FOLLOW THE GREEN ARROWS";
        entryText.color = new Color32(126, 255, 183, 255);
        var status = Require(content, "EchoStatus");
        status.localPosition = new Vector3(0, 2.28f, 5.55f);
        status.localScale = Vector3.one * .024f;
        var statusText = status.GetComponent<TextMesh>();
        statusText.text = "FOLLOW GREEN ARROWS\nENTER TO START";
        statusText.alignment = TextAlignment.Center;
        statusText.lineSpacing = 1.12f;
        var priorPlate = status.Find("EchoStatusBacking");
        if (priorPlate != null) UnityEngine.Object.DestroyImmediate(priorPlate.gameObject);
        var board = Material("InstructionBacking", new Color32(25, 16, 39, 255));
        // Child geometry follows the existing Luau label and never receives collision.
        Backing(status, "EchoStatusBacking", new Vector3(0, 0, .055f),
            new Vector3(3.15f, .86f, .045f) / status.localScale.x, board);
        Sign(cavern, "EchoEntryGuide", new Vector3(-2.22f, 1.63f, 7.9f),
            "RIGHT HAND: SWING TO REVEAL\nFAST MOVEMENT DRAWS THE HUNTER\nHIDE BEHIND THE PINK CRYSTALS", .025f,
            new Vector2(2.92f, .78f), board);
        Sign(cavern, "EchoRecoveryGuide", new Vector3(2.18f, 1.63f, 7.9f),
            "REACH THE CYAN EXIT\nCAUGHT? FOLLOW GREEN ARROWS\nCLEAR? SWIPE THE RESULT PANEL", .025f,
            new Vector2(2.92f, .78f), board);
        Sign(cavern, "EchoExitGuide", new Vector3(0, 2.5f, 50.2f),
            "CYAN EXIT\nREACH THIS PAD TO CLEAR", .036f, new Vector2(2.5f, .63f), board);
        var resultLabel = Require(content, "HandPanelLabel").GetComponent<TextMesh>();
        resultLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        resultLabel.characterSize = .55f;
        resultLabel.alignment = TextAlignment.Center;
        resultLabel.GetComponent<MeshRenderer>().sharedMaterial = resultLabel.font.material;
        foreach (var text in content.GetComponentsInChildren<TextMesh>(true))
        {
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
        }
    }

    private static void Sign(Transform parent, string name, Vector3 position, string message,
        float scale, Vector2 size, Material backing)
    {
        PortBuildCommon.Text(parent, name, message, position, scale);
        var label = parent.Find(name);
        var text = label.GetComponent<TextMesh>();
        text.alignment = TextAlignment.Center;
        text.lineSpacing = 1.12f;
        Backing(label, name + "Backing", new Vector3(0, 0, .055f),
            new Vector3(size.x, size.y, .045f) / scale, backing);
    }

    private static void Backing(Transform parent, string name, Vector3 position,
        Vector3 size, Material material)
    {
        var backing = PortBuildCommon.Cube(parent, name, position / parent.localScale.x, size, material);
        UnityEngine.Object.DestroyImmediate(backing.GetComponent<Collider>());
    }

    private static Transform Require(Transform parent, string name) =>
        parent.Find(name) ?? throw new InvalidOperationException("Missing Echo scene object " + name);

    private static void SetModel(Transform target, Mesh mesh, Material material)
    {
        target.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = target.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    private static Material Material(string name, Color tint, bool vertexColor = false)
    {
        string path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("GorillaTag/UberShader");
            if (shader == null)
                throw new InvalidOperationException("GorillaTag/UberShader is missing.");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_UseVertexColor", vertexColor ? 1 : 0);
        if (vertexColor) material.EnableKeyword("_USE_VERTEX_COLOR");
        else material.DisableKeyword("_USE_VERTEX_COLOR");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Mesh BakeMesh(Model source)
    {
        if (source.triangles.Length != source.colors.Length * 3)
            throw new InvalidDataException("Mismatched triangle and face color counts for " + source.name);
        var vertices = new Vector3[source.triangles.Length];
        var colors = new Color[vertices.Length];
        var indices = new int[vertices.Length];
        for (int face = 0; face < source.colors.Length; face++)
        {
            if (!ColorUtility.TryParseHtmlString("#" + source.colors[face], out var tint))
                throw new InvalidDataException("Invalid Blender color: " + source.colors[face]);
            for (int corner = 0; corner < 3; corner++)
            {
                int index = face * 3 + corner;
                vertices[index] = source.points[source.triangles[index]];
                colors[index] = tint.linear;
                indices[index] = index;
            }
        }

        // Separate face vertices retain the Blender hard normals and exact facet palette.
        var mesh = new Mesh { name = source.name, vertices = vertices, colors = colors, triangles = indices };
        mesh.RecalculateNormals();
        string path = Folder + "/" + source.name + ".asset";
        var prior = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (prior == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, prior);
        EditorUtility.SetDirty(prior);
        UnityEngine.Object.DestroyImmediate(mesh);
        return prior;
    }
}
