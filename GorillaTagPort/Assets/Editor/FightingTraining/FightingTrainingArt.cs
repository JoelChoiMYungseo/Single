using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

internal static class FightingTrainingArt
{
    internal const string ScenePath = "Assets/Scenes/FightingPort.unity";
    private const string AssetDirectory = "Assets/Port/FightingTraining/";
    private const string ArtRoot = "FightingTrainingArt";
    private static readonly string[] Scenery = { "Architecture", "Bleachers", "Ring", "Fixtures" };
    private static readonly string[] LegacyArt = { "FightingScenery", "FightingTrim", "FightingSurroundings" };
    internal static readonly Color Idle = new(.30f, .50f, .80f);
    internal static readonly Color Windup = new(1f, .10f, .10f);

    [MenuItem("Tools/Port Maps/Apply Fighting Training Art")]
    internal static void ApplyToScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException("Open FightingPort before applying its art.");
        var content = Array.Find(scene.GetRootGameObjects(), root => root.name == "MapRoot")?.transform.Find("FightingPortContent");
        if (content == null)
            throw new InvalidOperationException("The Fighting Training gameplay content is missing.");

        Apply(content);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Couldn't save " + ScenePath);
        AssetDatabase.SaveAssets();
    }

    internal static void Apply(Transform content)
    {
        var sceneryMeshes = Array.ConvertAll(Scenery, LoadMesh);
        var opponentMesh = LoadMesh("Opponent");
        var opponent = RequireChild(content, "Opponent");
        var opponentFilter = opponent.GetComponent<MeshFilter>();
        var opponentRenderer = opponent.GetComponent<MeshRenderer>();
        if (opponentFilter == null || opponentRenderer == null)
            throw new InvalidOperationException("Opponent must keep its gameplay renderer.");

        var staticMaterial = GetMaterial("ArenaVertexColor", Color.white, vertexColors: true);
        var dummyMaterial = GetMaterial("SparringDummy", Idle, vertexColors: true);
        var floorMaterial = GetMaterial("ArenaFloor", Html("#30283E"), vertexColors: false);
        var arrowsMaterial = GetMaterial("StartArrows", Html("#68FFC0"), vertexColors: false);

        Remove(content, ArtRoot);
        foreach (string legacy in LegacyArt)
            Remove(content, legacy);
        var art = new GameObject(ArtRoot).transform;
        art.SetParent(content, false);
        for (int index = 0; index < Scenery.Length; index++)
        {
            var model = new GameObject(Scenery[index], typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(art, false);
            model.GetComponent<MeshFilter>().sharedMesh = sceneryMeshes[index];
            SetMaterial(model.GetComponent<MeshRenderer>(), staticMaterial);
        }

        // Authored at the first round's reset position. Keep the renderer on the Luau-named object.
        opponent.localPosition = new Vector3(0, 1, 10);
        opponent.localScale = Vector3.one;
        opponentFilter.sharedMesh = opponentMesh;
        SetMaterial(opponentRenderer, dummyMaterial);

        foreach (string floor in new[] { "Entry", "ArenaFloor" })
            RequireChild(content, floor).GetComponent<MeshRenderer>().sharedMaterial = floorMaterial;
        var arrows = RequireChild(content, "EntryArrows");
        var arrowCenter = arrows.GetComponent<MeshFilter>().sharedMesh.bounds.center;
        // The template chevrons point back toward the door. Rotate around their authored center.
        arrows.localRotation = Quaternion.Euler(0, 180, 0);
        arrows.localPosition = arrowCenter - arrows.localRotation * arrowCenter;
        arrows.GetComponent<MeshRenderer>().sharedMaterial = arrowsMaterial;
        var instruction = RequireChild(content, "EntryInstruction").GetComponent<TextMesh>();
        instruction.transform.localPosition = new Vector3(0, 1.02f, 4);
        instruction.characterSize = .21f;
        instruction.color = Html("#B5FFD8");

        var status = RequireChild(content, "FightingStatus").GetComponent<TextMesh>();
        status.transform.localPosition = new Vector3(0, 3.45f, 13.3f);
        status.characterSize = .18f;
        status.color = Html("#FFE1BC");
        status.text = "TRAINING READY";
    }

    private static Transform RequireChild(Transform parent, string name) =>
        parent.Find(name) ?? throw new InvalidOperationException("Missing Fighting Training object: " + name);

    private static Mesh LoadMesh(string name) =>
        AssetDatabase.LoadAssetAtPath<Mesh>(AssetDirectory + name + ".fightmesh")
        ?? throw new FileNotFoundException("Generate the Fighting Training Blender meshes first.", name);

    private static void Remove(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child != null)
            UnityEngine.Object.DestroyImmediate(child.gameObject);
    }

    private static void SetMaterial(MeshRenderer renderer, Material material)
    {
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
    }

    private static Color Html(string value) =>
        ColorUtility.TryParseHtmlString(value, out Color color) ? color : throw new ArgumentException(value);

    private static Material GetMaterial(string name, Color color, bool vertexColors)
    {
        string path = AssetDirectory + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("GorillaTag/UberShader");
            if (shader == null)
                throw new InvalidOperationException("Missing GorillaTag/UberShader.");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_UseVertexColor", vertexColors ? 1 : 0);
        if (vertexColors)
            material.EnableKeyword("_USE_VERTEX_COLOR");
        else
            material.DisableKeyword("_USE_VERTEX_COLOR");
        EditorUtility.SetDirty(material);
        return material;
    }
}
