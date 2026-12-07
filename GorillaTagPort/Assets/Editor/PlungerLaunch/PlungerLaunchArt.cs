using System;
using System.Linq;
using UnityEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlungerLaunchArt
{
    private const string ScenePath = "Assets/Scenes/PlungerPort.unity";
    internal const string ModelFolder = "Assets/Port/ArtModels/PlungerLaunch";
    private const string ArtRoot = "PlungerLaunchArt";

    [MenuItem("Tools/Port Maps/Apply Plunger Launch Art")]
    public static void Rebuild()
    {
        var scene = PortBuildCommon.OpenOrCopyScene(ScenePath);
        var map = scene.GetRootGameObjects().Single(root => root.name == "MapRoot");
        Apply(map.transform.Find("PlungerPortContent"));
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the Plunger scene.");
        AssetDatabase.SaveAssets();
    }

    // Call after DressCourse when the shared builder generates the Plunger content.
    public static void Apply(Transform content)
    {
        if (content == null || content.name != "PlungerPortContent" || content.gameObject.scene.path != ScenePath)
            throw new ArgumentException("Expected the Plunger scene's generated content.", nameof(content));

        var anchors = Enumerable.Range(0, 5).Select(i => RequireChild(content, $"Anchor_{i}")).ToArray();
        var floors = new[] { RequireChild(content, "Entry"), RequireChild(content, "CourseFloor") };
        var instruction = RequireChild(content, "EntryInstruction");
        var status = RequireChild(content, "PlungerStatus");
        var tunnel = LoadModel("MaintenanceTunnel");
        var socket = LoadModel("FixedSocket");
        var material = PortBuildCommon.Material("PlungerTunnelVertexColor", Color.white);
        material.SetFloat("_UseVertexColor", 1);
        material.EnableKeyword("_USE_VERTEX_COLOR");
        EditorUtility.SetDirty(material);

        ReplaceModel(content, ArtRoot, tunnel, material);
        foreach (string name in new[] { "PlungerScenery", "PlungerTrim", "PlungerSurroundings", "EntryArrows" })
            RequireChild(content, name).GetComponent<MeshRenderer>().enabled = false;
        foreach (var floor in floors)
            floor.GetComponent<MeshRenderer>().enabled = false;

        for (int i = 0; i < anchors.Length; i++)
        {
            var anchor = anchors[i];
            anchor.GetComponent<MeshRenderer>().enabled = false;
            var art = ReplaceModel(anchor, "SocketVisual", socket, material);
            // The parent is the original scaled Cube. Cancel render scale so the
            // imported part stays in metres and still fits the gameplay volume.
            var scale = anchor.localScale;
            art.localScale = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
            art.localRotation = Quaternion.Euler(0, i % 2 == 0 ? 0 : 90, 0);
            Label(art, "SocketNumberFront", "SOCKET " + (i + 1),
                new Vector3(0, -.72f, -.758f), .019f, Color.white);
            var sideLabel = Label(art, "SocketNumberSide", "SOCKET " + (i + 1),
                new Vector3(.758f, -.72f, 0), .019f, Color.white);
            sideLabel.transform.localRotation = Quaternion.Euler(0, -90, 0);
        }
        var artRoot = content.Find(ArtRoot);
        var ink = PortBuildCommon.Material("PlungerSignInk", new Color(.045f, .075f, .10f));
        var green = PortBuildCommon.Material("PlungerSignGreen", new Color(.10f, .43f, .29f));
        Box(artRoot, "EntryStatusBacking", new Vector3(0, 3.12f, 3.97f),
            new Vector3(5.25f, 1.80f, .08f), ink);
        instruction.localPosition = new Vector3(0, 3.77f, 3.915f);
        ConfigureLabel(instruction.GetComponent<TextMesh>(), .052f, new Color(.65f, 1, .77f));
        instruction.GetComponent<TextMesh>().text = "PLUNGER | TWO PLAYER CO-OP";
        status.localPosition = new Vector3(0, 2.98f, 3.915f);
        ConfigureLabel(status.GetComponent<TextMesh>(), .028f, Color.white);
        status.GetComponent<TextMesh>().text =
            "WAITING FOR A PARTNER\nONE TEAM | SHARED PROGRESS\nTWO PLAYERS TO CONTINUE";

        InstructionBoard(artRoot, "RightHandTutorial", new Vector3(-4.25f, 1.72f, 6.4f), -90,
            "WORK AS A PAIR", "SECURE THE SAFETY ANCHOR\nHELP YOUR PARTNER LAUNCH\nSWAP ROLES AT CHECKPOINTS", ink);
        InstructionBoard(artRoot, "GoalTutorial", new Vector3(4.25f, 1.72f, 6.4f), 90,
            "SHARED PROGRESS", "WATCH YOUR ROLE ON THE BOARD\nHELP YOUR PARTNER REACH THE DOCK\nBRING BOTH PLAYERS TO THE EXIT", ink);
        InstructionBoard(artRoot, "RecoveryTutorial", new Vector3(4.25f, 1.72f, 1.2f), 90,
            "STAY TOGETHER", "PARTNER MISSING?\nWAIT FOR YOUR PARTNER\nRESUME AT THE SHARED CHECKPOINT", ink);
        Box(artRoot, "GoalSignBacking", new Vector3(0, 3.53f, 49.08f),
            new Vector3(4.35f, .86f, .10f), ink);
        Label(artRoot, "GoalZoneInstruction", "TEAM EXIT\nBRING BOTH PLAYERS",
            new Vector3(0, 3.53f, 49.018f), .048f, new Color(.65f, 1, .77f));
        foreach (float x in new[] { -3f, 3f })
            Box(artRoot, "ExitSideBoundary", new Vector3(x, .066f, 51),
                new Vector3(.08f, .018f, 4), green);
        foreach (float z in new[] { 49f, 53f })
            Box(artRoot, "ExitCrossBoundary", new Vector3(0, .066f, z),
                new Vector3(6, .018f, .08f), green);
        Label(artRoot, "ExitHeader", "EXIT", new Vector3(0, 3.46f, 54.535f), .095f, Color.white);

        var plate = RequireChild(content, "HandPanel");
        plate.GetComponent<MeshRenderer>().sharedMaterial = green;
        var panelLabel = RequireChild(content, "HandPanelLabel").GetComponent<TextMesh>();
        ConfigureLabel(panelLabel, .021f, Color.white);
        panelLabel.text = "TEAM\nRESTART";
    }

    internal static void ConfigureLabel(TextMesh text, float scale, Color color)
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.font = font;
        text.fontSize = 48;
        text.characterSize = 1;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;
        text.transform.localScale = Vector3.one * scale;
        text.transform.localRotation = Quaternion.identity;
        text.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        font.RequestCharactersInTexture("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 /|?-.:", 48);
        const string materialPath = "Assets/Port/Materials/PlungerDepthText.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            var shader = Shader.Find("GUI/Depth Text Shader");
            if (shader == null) throw new InvalidOperationException("Missing SDK depth text shader.");
            material = new Material(shader) { name = "PlungerDepthText" };
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.mainTexture = font.material.mainTexture;
        EditorUtility.SetDirty(material);
        text.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    internal static TextMesh Label(Transform parent, string name, string value, Vector3 position,
        float scale, Color color)
    {
        var label = new GameObject(name, typeof(TextMesh));
        label.transform.SetParent(parent, false);
        label.transform.localPosition = position;
        var text = label.GetComponent<TextMesh>();
        ConfigureLabel(text, scale, color);
        text.text = value;
        return text;
    }

    internal static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var box = PortBuildCommon.Cube(parent, name, position, size, material);
        UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
    }

    internal static void InstructionBoard(Transform parent, string name, Vector3 position,
        float rotation, string title, string body, Material material)
    {
        var board = new GameObject(name).transform;
        board.SetParent(parent, false);
        board.localPosition = position;
        board.localRotation = Quaternion.Euler(0, rotation, 0);
        Box(board, "Background", Vector3.zero, new Vector3(3.15f, 1.55f, .08f), material);
        Label(board, "Title", title, new Vector3(0, .49f, -.051f), .040f, new Color(.53f, .88f, 1));
        Label(board, "Instruction", body, new Vector3(0, -.14f, -.051f), .026f, Color.white);
    }

    private static Transform RequireChild(Transform parent, string name) =>
        parent.Find(name) ?? throw new InvalidOperationException($"Missing generated Plunger object {name}.");

    private static GameObject LoadModel(string name)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{name}.fbx");
        if (model == null || model.GetComponentsInChildren<MeshFilter>().Length == 0)
            throw new InvalidOperationException($"Missing Blender model {name}.");
        return model;
    }

    private static Transform ReplaceModel(Transform parent, string name, GameObject model, Material material)
    {
        var previous = parent.Find(name);
        if (previous != null)
            UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, group);
        foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterial = material;
        return group;
    }
}
