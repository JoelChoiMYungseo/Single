using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class SquishySquadModelImporter : AssetPostprocessor
{
    private const string Models = SquishySquadArt.Folder + "/Models/";

    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Models, StringComparison.Ordinal)) return;
        var importer = (ModelImporter)assetImporter;
        importer.bakeAxisConversion = true;
        importer.importCameras = false;
        importer.importLights = false;
        importer.isReadable = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
    }

    private void OnPreprocessTexture()
    {
        if (assetPath != Models + "CandySky.png") return;
        var importer = (TextureImporter)assetImporter;
        importer.textureShape = TextureImporterShape.TextureCube;
        importer.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
        importer.mipmapEnabled = false;
    }
}

internal static class SquishySquadArt
{
    internal const string Folder = "Assets/Port/SquishySquad";
    internal const string ScenePath = "Assets/Scenes/SquishyPort.unity";
    private const string ArtRoot = "SquishySquadArt";
    // Root-relative metres. Ally uses scale .5, already included in these offsets.
    internal static readonly Vector3 LeftCheek = new(-.155f, .0075f, -.245f);
    internal static readonly Vector3 RightCheek = new(.155f, .0075f, -.245f);

    [MenuItem("Tools/Port Maps/Apply Squishy Squad Art to Open Scene")]
    public static void ApplyToOpenScene()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException("Open " + ScenePath + " first.");
        var root = GameObject.Find("SquishyPortContent");
        if (!root) throw new InvalidOperationException("Build the Squishy scene first.");
        Apply(root.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    internal static void Apply(Transform content)
    {
        Material candy = Material("CandyVertexColor", "GorillaTag/UberShader");
        candy.SetColor("_BaseColor", Color.white);
        candy.SetFloat("_UseVertexColor", 1);
        candy.EnableKeyword("_USE_VERTEX_COLOR");
        EditorUtility.SetDirty(candy);

        Material floor = Material("ApricotFloor", "GorillaTag/UberShader");
        floor.SetColor("_BaseColor", new Color32(235, 173, 153, 255));
        EditorUtility.SetDirty(floor);

        Transform previous = content.Find(ArtRoot);
        if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var art = new GameObject(ArtRoot).transform;
        art.SetParent(content, false);
        foreach (string name in new[] { "Entry", "Landing", "LeftCandy", "RightCandy", "RearCandy" })
        {
            var decoration = new GameObject("Candy_" + name, typeof(MeshFilter), typeof(MeshRenderer));
            decoration.transform.SetParent(art, false);
            Skin(decoration.transform, name, candy);
            GameObjectUtility.SetStaticEditorFlags(decoration, StaticEditorFlags.BatchingStatic);
        }

        foreach (string name in new[] { "SquishyScenery", "SquishyTrim", "SquishySurroundings",
                                       "EntryArrows", "Battlefield" })
            Require(content, name).GetComponent<MeshRenderer>().enabled = false;
        foreach (string name in new[] { "Entry", "ArenaFloor" })
            Require(content, name).GetComponent<MeshRenderer>().sharedMaterial = floor;
        for (int i = 0; i < 4; i++)
            Skin(Require(content, "ArenaPost_" + i), "ArenaPost", candy);

        // Luau owns the transforms and visibility of these original objects.
        Skin(Require(content, "Ally"), "Ally", candy);
        for (int i = 1; i <= 8; i++)
            Skin(Require(content, "Enemy_" + i), "Enemy", candy);

        var ink = new Color32(66, 38, 69, 255);
        PortBuildCommon.Text(art, "GateTitle", "SQUISHY SQUAD", new Vector3(0, 3.39f, 7.045f), .23f);
        SetLabel(Require(art, "GateTitle"), new Vector3(0, 3.39f, 7.045f), .23f, ink);

        Transform instruction = Require(content, "EntryInstruction");
        SetLabel(instruction, new Vector3(0, 2.92f, 7.045f), .097f, ink);
        instruction.GetComponent<TextMesh>().text = "TWO PLAYERS - JOIN YOUR READY ZONES";

        Transform status = Require(content, "SquishyStatus");
        SetLabel(status, new Vector3(2.60f, 1.46f, 6.185f), .080f, Color.white);
        status.GetComponent<TextMesh>().text = "PARTNER NEEDED\n2 PLAYERS REQUIRED FOR CO-OP\nJOIN THE TWO READY ZONES";
        PortBuildCommon.Text(art, "LiveHelpTitle", "TEAM STATUS / NEXT ACTION", new Vector3(2.60f, 1.99f, 6.185f), .09f);
        SetLabel(Require(art, "LiveHelpTitle"), new Vector3(2.60f, 1.99f, 6.185f),
            .09f, new Color32(217,255,160,255));

        // The carrier and cheek charger are different players. Runtime status assigns the roles.
        Guide(art, "GestureGuide", "2 PLAYER CO-OP  2.0.0-coop-qa", 2.12f, .20f, new Color32(217,255,160,255));
        Guide(art, "CoopStep1", "1  BOTH PLAYERS GET READY\nStep into your marked zones", 1.84f, .27f, Color.white);
        Guide(art, "CoopStep2", "2  CARRIER PICKS UP\nPartner pulls a yellow cheek", 1.49f, .29f, Color.white);
        Guide(art, "CoopStep3", "3  PARTNER CHARGE LASTS 12s\nCarrier throws into green", 1.16f, .25f, Color.white);
        Guide(art, "CoopStep4", "4  CLEAR TOGETHER\nBoth confirm NEXT - swap roles", .85f, .20f, Color.white);
        ApplyInteractions(content, art);
        ConfigureSky(content.parent);
        Debug.Log("[SquishyArt] Two-player co-op guide applied. Carrier touches the body; partner charges a cheek. " +
                  "Guide front faces -Z at (-2.5,1.48,6.185). Live HUD at (2.6,1.46,6.185), " +
                  "scale .08, ASCII max3 lines x36 characters. Font checked. Gameplay rules remain code-owned.");
    }

    private static void ApplyInteractions(Transform content, Transform art)
    {
        var blue = Material("CoopSlot1", new Color32(45, 184, 193, 255));
        var yellow = Material("CoopSlot2", new Color32(255, 212, 88, 255));
        var dark = Material("CoopRoleBackground", new Color32(87, 46, 118, 255));
        foreach (int slot in new[] { 1, 2 })
        {
            Material color = slot == 1 ? blue : yellow;
            foreach (string prefix in new[] { "SquishyReady_", "SquishyPanel_" })
            {
                Transform marker = content.Find(prefix + slot);
                if (marker && marker.TryGetComponent(out MeshRenderer renderer))
                {
                    if (prefix == "SquishyPanel_") Skin(marker, "CoopTouchPanel", color);
                    else renderer.sharedMaterial = color;
                }
            }
            Transform role = content.Find("SquishyRole_" + slot);
            if (!role) continue; // Gameplay builder creates these markers before the final Apply.
            var plate = PortBuildCommon.Cube(art, "SquishyRoleBack_" + slot,
                new Vector3(slot == 1 ? -1.3f : 1.3f, .55f, 4.02f),
                new Vector3(1.75f, .72f, .08f), dark);
            UnityEngine.Object.DestroyImmediate(plate.GetComponent<Collider>());
            SetLabel(role, new Vector3(slot == 1 ? -1.3f : 1.3f, .55f, 3.965f), .055f,
                slot == 1 ? new Color32(105, 236, 242, 255) : new Color32(255, 225, 125, 255));
        }
        Transform shield = content.Find("SquishyShield");
        if (shield)
            Skin(shield, "CoopShield", AssetDatabase.LoadAssetAtPath<Material>(Folder + "/CandyVertexColor.mat"));
    }

    private static Material Material(string name, Color color)
    {
        Material material = Material(name, "GorillaTag/UberShader");
        material.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void Guide(Transform parent, string name, string value, float height,
        float maxHeight, Color color)
    {
        Vector3 position = new(-2.5f, height, 6.185f);
        PortBuildCommon.Text(parent, name, value, position, .1f);
        Transform label = Require(parent, name);
        SetLabel(label, position, .1f, color);
        Bounds bounds = label.GetComponent<Renderer>().bounds;
        float fit = Mathf.Min(1, Mathf.Min(2.18f / bounds.size.x, maxHeight / bounds.size.y));
        label.localScale *= fit;
        if (label.localScale.x <= 0 || !float.IsFinite(fit))
            throw new InvalidOperationException("Invalid co-op guide bounds for " + name);
    }

    private static void SetLabel(Transform label, Vector3 position, float size, Color color)
    {
        label.localPosition = position;
        label.localRotation = Quaternion.identity;
        label.localScale = Vector3.one * size;
        var text = label.GetComponent<TextMesh>();
        text.color = color;
        text.characterSize = .42f;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (!font) throw new InvalidOperationException("Missing built-in Latin font for Squishy signs.");
        text.font = font;
        label.GetComponent<MeshRenderer>().sharedMaterial = DepthFont(font);
        foreach (char character in text.text)
            if (!char.IsWhiteSpace(character) && (character > 126 || !font.HasCharacter(character)))
                throw new InvalidOperationException("Unsupported Squishy sign character " + (int)character);
    }

    private static Material DepthFont(Font font)
    {
        const string path = Folder + "/CoopDepthFont.mat";
        var shader = Shader.Find("GUI/Depth Text Shader");
        if (!shader) throw new InvalidOperationException("Missing SDK depth-tested text shader.");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(shader) { name = "SquishyCoopDepthFont" };
            AssetDatabase.CreateAsset(material, path);
        }
        font.RequestCharactersInTexture(
            new string(Enumerable.Range(32, 95).Select(code => (char)code).ToArray()), 48);
        material.mainTexture = font.material.mainTexture;
        material.SetColor("_Color", Color.white);
        material.renderQueue = 3000;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Transform Require(Transform parent, string name)
    {
        Transform result = parent.Find(name);
        return result ? result : throw new InvalidOperationException("Missing Squishy object " + name);
    }

    private static Material Material(string name, string shaderName)
    {
        string path = Folder + "/" + name + ".mat";
        Material asset = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (asset) return asset;
        Shader shader = Shader.Find(shaderName);
        if (!shader) throw new InvalidOperationException("Missing shader " + shaderName);
        asset = new Material(shader) { name = name };
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static void Skin(Transform target, string name, Material material)
    {
        string path = Folder + "/Models/" + name + ".fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!model) throw new FileNotFoundException("Generate the Squishy models with Blender first.", path);
        var filter = model.GetComponentInChildren<MeshFilter>();
        if (!filter || !filter.sharedMesh)
            throw new InvalidOperationException("Missing mesh in " + path);
        Mesh mesh = filter.sharedMesh;
        if (mesh.subMeshCount != 1 || mesh.colors32.Length != mesh.vertexCount)
            throw new InvalidOperationException($"{path}: {mesh.subMeshCount} submeshes, " +
                $"{mesh.colors32.Length}/{mesh.vertexCount} coloured vertices.");
        if (filter.transform.localToWorldMatrix != Matrix4x4.identity)
        {
            string bakedPath = Folder + "/" + name + "Mesh.asset";
            var baked = new Mesh { name = name };
            baked.CombineMeshes(new[] { new CombineInstance {
                mesh = mesh, transform = filter.transform.localToWorldMatrix
            }});
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(bakedPath);
            if (existing)
            {
                EditorUtility.CopySerialized(baked, existing);
                UnityEngine.Object.DestroyImmediate(baked);
                mesh = existing;
                EditorUtility.SetDirty(mesh);
            }
            else
            {
                AssetDatabase.CreateAsset(baked, bakedPath);
                mesh = baked;
            }
        }
        target.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = target.GetComponent<MeshRenderer>();
        renderer.sharedMaterials = new[] { material };
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static void ConfigureSky(Transform mapRoot)
    {
        var sky = AssetDatabase.LoadAssetAtPath<Cubemap>(Folder + "/Models/CandySky.png");
        if (!sky) throw new InvalidOperationException("Missing imported Squishy cubemap.");
        var descriptor = new SerializedObject(mapRoot.GetComponent("MapDescriptor"));
        descriptor.FindProperty("AddSkybox").boolValue = true;
        descriptor.FindProperty("CustomSkybox").objectReferenceValue = sky;
        descriptor.FindProperty("CustomSkyboxTint").colorValue = Color.white;
        descriptor.ApplyModifiedPropertiesWithoutUndo();

        Material preview = Material("CandySkyPreview", "Skybox/Cubemap");
        preview.SetTexture("_Tex", sky);
        preview.SetColor("_Tint", new Color(.5f, .5f, .5f));
        EditorUtility.SetDirty(preview);
        RenderSettings.skybox = preview;
    }
}
