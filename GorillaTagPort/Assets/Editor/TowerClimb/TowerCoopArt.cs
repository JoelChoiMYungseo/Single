using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Presentation for the separate two-person Tower cooperation builder.</summary>
internal static class TowerCoopArt
{
    internal const string ArtPath = "Assets/Port/TowerCoopArt";
    private static readonly string[] Palette =
        { "Ruin", "Joint", "Paving", "Green", "Sandstone", "Clay", "Ledge", "Edge", "Jade", "Mint",
          "CliffShade", "Cliff", "CliffLight", "Distant", "Scrub", "Banner", "Ochre" };

    internal static void ApplyCoop(Transform content)
    {
        if (content == null || content.name != "TowerPortContent")
            throw new ArgumentException("Cooperative art requires TowerPortContent.", nameof(content));
        foreach (string name in new[] { "TowerClimbArt", "TowerCoopArt", "TowerSoloGuidance" })
        {
            Transform previous = content.Find(name);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
        }
        var root = new GameObject("TowerCoopArt").transform;
        root.SetParent(content, false);
        Dictionary<string, Material> palette = Palette.ToDictionary(name => name, name =>
            AssetDatabase.LoadAssetAtPath<Material>($"Assets/Port/TowerClimb/{name}.mat")
            ?? throw new FileNotFoundException("Missing Tower palette " + name));
        Material blue = Material("HoldBlue", new Color(.20f, .63f, 1f));
        Material gold = Material("LockGold", new Color(1f, .69f, .24f));
        Material text = FontMaterial();
        Material backing = palette["Joint"];
        Material mint = palette["Mint"];
        foreach (string model in new[] { "CanyonRim", "DistantMesas" })
            InstantiateModel("Assets/Port/TowerClimb/" + model + ".obj", root, palette);

        Mesh grip = GripMesh(palette, out Material[] gripMaterials);
        for (int stage = 1; stage <= 3; stage++)
        {
            float x = (stage - 1) * 12f;
            float top = 13.5f + (stage - 1) * 2.6f;
            InstantiateModel($"{ArtPath}/CoopTower{stage:00}.obj", root, palette);
            int count = 20 + (stage - 1) * 4;
            for (int i = 1; i <= count; i++)
            {
                Transform step = content.Find($"CoopStep_L{stage}_{i}");
                if (step == null)
                    throw new InvalidOperationException($"Missing cooperative step CoopStep_L{stage}_{i}.");
                step.GetComponent<MeshFilter>().sharedMesh = grip;
                step.GetComponent<MeshRenderer>().sharedMaterials = gripMaterials;
            }

            TextMesh status = RequiredText(content, "CoopStatus_L" + stage);
            StatusBoard(root, status, new Vector3(x + 1.95f, 1.55f, 3.92f), text, backing, mint);
            TextMesh summit = RequiredText(content, "CoopSummitStatus_L" + stage);
            StatusBoard(root, summit, new Vector3(x, top + 2.3f, 7.9f), text, backing, mint);
            Board(root, "CoopTutorial_L" + stage, new Vector3(x - 2.1f, 2.42f, 3.9f),
                new Vector2(2.7f, 1.16f), backing, mint);
            Text(root, "CoopTutorialText_L" + stage,
                "HOLDER: KEEP HAND ON BLUE PANEL\nCLIMBER: TOUCH GOLD LOCK AT TOP\nTHEN BOTH CLIMB TO MINT SUMMIT\nCONFIRM TOGETHER - SWAP ROLES",
                new Vector3(x - 2.1f, 2.42f, 3.9f), new Vector2(2.44f, .92f), 32, 4, text);

            PanelFrame(root, Required(content, "HoldPanel_L" + stage), blue);
            PanelFrame(root, Required(content, "LockPanel_L" + stage), gold);
            foreach (string panelPrefix in new[] { "HoldPanel_L", "LockPanel_L", "NextA_L", "NextB_L" })
            {
                string name = panelPrefix + stage;
                Required(content, name).GetComponent<MeshRenderer>().sharedMaterial =
                    panelPrefix is "HoldPanel_L" or "NextA_L" ? blue : gold;
                Transform label = content.Find(name + "Label");
                if (label != null)
                    Style(label.GetComponent<TextMesh>(), text, new Vector2(.58f, .38f), 16, 2);
            }
            Text(root, "CoopHoldHint_L" + stage, "HOLDER\nKEEP HAND ON PANEL",
                new Vector3(x - 2.4f, 1.86f, 4.48f), new Vector2(1.72f, .39f), 20, 2, text);
            Text(root, "CoopLockHint_L" + stage, "LOCK PATH\nCLIMBER",
                new Vector3(x, top + .64f, 6.70f), new Vector2(.75f, .29f), 12, 2, text);
        }
        // Legacy geometry is absent from the new release. Hide remaining visual remnants when upgrading a copied scene.
        foreach (Transform child in content)
        {
            bool legacy = child.name.StartsWith("Step_", StringComparison.Ordinal) ||
                          child.name.StartsWith("L2_Step_", StringComparison.Ordinal) ||
                          child.name.StartsWith("L3_Step_", StringComparison.Ordinal) ||
                          child.name.StartsWith("TowerStatus", StringComparison.Ordinal) ||
                          child.name.StartsWith("HandPanelLabel", StringComparison.Ordinal) ||
                          child.name.StartsWith("StartGround", StringComparison.Ordinal) ||
                          child.name.StartsWith("GoalPlatform", StringComparison.Ordinal) || child.name == "EntryBridge";
            if (legacy && child.TryGetComponent(out MeshRenderer renderer)) renderer.enabled = false;
        }
        AssetDatabase.SaveAssets();
    }

    private static Transform Required(Transform content, string name) =>
        content.Find(name) ?? throw new InvalidOperationException("Missing cooperative interaction " + name);

    private static TextMesh RequiredText(Transform content, string name) =>
        Required(content, name).GetComponent<TextMesh>() ?? throw new InvalidOperationException("Missing text on " + name);

    private static Material Material(string name, Color color)
    {
        string path = $"{ArtPath}/{name}.mat";
        Material result = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (result == null)
        {
            result = new Material(Shader.Find("GorillaTag/UberShader")) { name = name };
            AssetDatabase.CreateAsset(result, path);
        }
        result.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(result);
        return result;
    }

    private static Material FontMaterial()
    {
        const string path = ArtPath + "/CoopText.mat";
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("GUI/Depth Text Shader")) { name = "CoopText" };
            AssetDatabase.CreateAsset(material, path);
        }
        material.mainTexture = font.material.mainTexture;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject InstantiateModel(string path, Transform parent, IReadOnlyDictionary<string, Material> palette)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (source == null) throw new FileNotFoundException("Regenerate Tower cooperation models in Blender.", path);
        GameObject instance = Object.Instantiate(source, parent, false);
        instance.name = Path.GetFileNameWithoutExtension(path);
        foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>())
        {
            if (!palette.TryGetValue(filter.name, out Material material) &&
                !palette.TryGetValue(filter.sharedMesh.name, out material))
                throw new InvalidOperationException("Unknown Tower mesh palette group " + filter.name);
            MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        return instance;
    }

    private static Mesh GripMesh(IReadOnlyDictionary<string, Material> palette, out Material[] materials)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPath + "/CoopGrip.obj");
        if (source == null) throw new FileNotFoundException("Generate CoopGrip.obj in Blender.");
        MeshFilter[] filters = source.GetComponentsInChildren<MeshFilter>();
        var pieces = filters.Select(filter => new CombineInstance
        {
            mesh = filter.sharedMesh,
            transform = source.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix
        }).ToArray();
        materials = filters.Select(filter =>
        {
            string group = palette.ContainsKey(filter.name) ? filter.name : filter.sharedMesh.name;
            string green = group switch { "Clay" => "Jade", "Ledge" => "Green", "Edge" => "Mint", _ => group };
            return palette[green];
        }).ToArray();
        var mesh = new Mesh { name = "CooperativeGrip" };
        mesh.CombineMeshes(pieces, false, true);
        const string path = ArtPath + "/CooperativeGrip.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    private static void StatusBoard(Transform root, TextMesh label, Vector3 position, Material text, Material backing, Material edge)
    {
        Board(root, label.name + "Board", position, new Vector2(3.05f, 1.05f), backing, edge);
        label.transform.localPosition = position;
        Style(label, text, new Vector2(2.79f, .79f), 36, 3);
    }

    private static void PanelFrame(Transform root, Transform panel, Material color)
    {
        Vector3 size = panel.localScale;
        Vector3 center = panel.localPosition + new Vector3(0, 0, -size.z * .5f - .014f);
        Cube(root, panel.name + "TopRim", center + new Vector3(0, size.y * .5f + .024f, 0), new Vector3(size.x + .12f, .048f, .025f), color);
        Cube(root, panel.name + "BottomRim", center - new Vector3(0, size.y * .5f + .024f, 0), new Vector3(size.x + .12f, .048f, .025f), color);
        foreach (float side in new[] { -1f, 1f })
            Cube(root, panel.name + (side < 0 ? "LeftRim" : "RightRim"), center + new Vector3(side * (size.x * .5f + .036f), 0, 0),
                new Vector3(.048f, size.y, .025f), color);
    }

    private static void Board(Transform root, string name, Vector3 position, Vector2 size, Material backing, Material edge)
    {
        Cube(root, name, position + Vector3.forward * .10f, new Vector3(size.x, size.y, .14f), backing);
        Cube(root, name + "Edge", position + new Vector3(0, size.y * .5f - .025f, .023f),
            new Vector3(size.x, .028f, .02f), edge);
    }

    private static void Cube(Transform root, string name, Vector3 position, Vector3 size, Material material)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(root, false);
        cube.transform.localPosition = position;
        cube.transform.localScale = size;
        Object.DestroyImmediate(cube.GetComponent<Collider>());
        cube.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void Text(Transform root, string name, string value, Vector3 position, Vector2 size, int columns, int rows, Material material)
    {
        var label = new GameObject(name, typeof(TextMesh)).GetComponent<TextMesh>();
        label.transform.SetParent(root, false);
        label.transform.localPosition = position;
        label.text = value;
        Style(label, material, size, columns, rows);
    }

    private static void Style(TextMesh label, Material material, Vector2 size, int columns, int rows)
    {
        string saved = label.text;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 48;
        label.fontStyle = FontStyle.Normal;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.white;
        label.transform.localScale = Vector3.one * .2f;
        label.transform.localRotation = Quaternion.identity;
        label.characterSize = 1;
        label.text = string.Join("\n", Enumerable.Repeat(new string('W', columns), rows));
        label.GetComponent<MeshRenderer>().sharedMaterial = material;
        Vector3 bounds = label.GetComponent<MeshRenderer>().bounds.size;
        label.characterSize *= Mathf.Min(size.x / Mathf.Max(.001f, bounds.x), size.y / Mathf.Max(.001f, bounds.y));
        label.text = saved;
    }
}

internal sealed class TowerCoopModelImporter : AssetPostprocessor
{
    private bool IsCoop => assetPath.StartsWith(TowerCoopArt.ArtPath + "/", StringComparison.Ordinal) &&
                            assetPath.EndsWith(".obj", StringComparison.Ordinal);

    private void OnPreprocessModel()
    {
        if (!IsCoop) return;
        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.addCollider = false;
    }

    private void OnPostprocessModel(GameObject root)
    {
        if (!IsCoop) return;
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            PortArt.BakeDirectionalShade(filter.sharedMesh);
    }
}
