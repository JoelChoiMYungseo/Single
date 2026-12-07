using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class TowerClimbArt
{
    internal const string ScenePath = "Assets/Scenes/TowerPort.unity";
    internal const string ArtPath = "Assets/Port/TowerClimb";
    private const string RootName = "TowerClimbArt";
    private static readonly string[] Legacy = { "TowerScenery", "TowerTrim", "TowerSurroundings" };

    [Serializable]
    internal sealed class Layout
    {
        public string[] models;
        public GripBox[] boxes;
        public Swatch[] palette;
    }

    [Serializable]
    internal sealed class GripBox
    {
        public string name;
        public Vector3 center;
        public Vector3 size;
    }

    [Serializable]
    internal sealed class Swatch
    {
        public string name;
        public string rgb;
    }

    [MenuItem("Tools/Tower Port/Apply Canyon Art")]
    private static void ApplyToOpenScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException("Open TowerPort.unity before applying canyon art.");
        Transform content = scene.GetRootGameObjects().Single(root => root.name == "MapRoot")
            .transform.Find("TowerPortContent");
        Apply(content);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
    }

    internal static Layout ReadLayout()
    {
        string path = ArtPath + "/TowerClimbLayout.json";
        var layout = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
        if (layout == null)
            throw new FileNotFoundException("Run Tools/TowerClimb/build_tower_climb.py in Blender.", path);
        return JsonUtility.FromJson<Layout>(layout.text);
    }

    internal static void Apply(Transform content)
    {
        if (content == null || content.name != "TowerPortContent" || content.gameObject.scene.path != ScenePath)
            throw new ArgumentException("Canyon art requires TowerPortContent in TowerPort.unity.", nameof(content));
        Layout layout = ReadLayout();
        MeshRenderer[] originals = layout.boxes.Select(box => CheckBox(content, box)).ToArray();
        Dictionary<string, Material> palette = layout.palette.ToDictionary(swatch => swatch.name, MakeMaterial);

        var art = new GameObject(RootName);
        art.transform.SetParent(content, false);
        try
        {
            foreach (string model in layout.models)
                PlaceModel(model, art.transform, palette);
            if (art.GetComponentInChildren<Collider>(true) != null)
                throw new InvalidOperationException("Tower Climb visuals must use the course's existing colliders.");
            ConfigureSky(content.parent);
        }
        catch
        {
            Object.DestroyImmediate(art);
            throw;
        }

        foreach (Transform child in content.Cast<Transform>().ToArray())
            if (child != art.transform && (child.name == RootName || Legacy.Contains(child.name)))
                Object.DestroyImmediate(child.gameObject);
        foreach (MeshRenderer original in originals)
            original.enabled = false;
        DressLabels(content);
    }

    private static MeshRenderer CheckBox(Transform content, GripBox box)
    {
        Transform surface = content.Find(box.name);
        BoxCollider collider = surface != null ? surface.GetComponent<BoxCollider>() : null;
        MeshRenderer renderer = surface != null ? surface.GetComponent<MeshRenderer>() : null;
        if (renderer == null || collider == null || !collider.enabled || collider.isTrigger ||
            (surface.localPosition - box.center).sqrMagnitude > .000001f ||
            (Vector3.Scale(surface.localScale, collider.size) - box.size).sqrMagnitude > .000001f ||
            collider.center.sqrMagnitude > .000001f || Quaternion.Angle(surface.localRotation, Quaternion.identity) > .05f)
            throw new InvalidOperationException($"Tower collision layout changed at {box.name}. Update the Blender source before applying.");
        return renderer;
    }

    private static Material MakeMaterial(Swatch swatch)
    {
        string path = $"{ArtPath}/{swatch.name}.mat";
        if (!ColorUtility.TryParseHtmlString("#" + swatch.rgb, out Color color))
            throw new InvalidOperationException($"Invalid Tower Climb color {swatch.rgb}.");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("GorillaTag/UberShader");
            if (shader == null)
                throw new InvalidOperationException("The official Gorilla Tag UberShader was not found.");
            material = new Material(shader) { name = swatch.name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_UseVertexColor", 1);
        material.EnableKeyword("_USE_VERTEX_COLOR");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void DressLabels(Transform content)
    {
        const string fontPath = ArtPath + "/CanyonSignText.mat";
        Material depthText = AssetDatabase.LoadAssetAtPath<Material>(fontPath);
        for (int i = 0; i < 3; i++)
        {
            string suffix = i == 0 ? "" : $"_L{i + 1}";
            TextMesh status = content.Find("TowerStatus" + suffix).GetComponent<TextMesh>();
            // The visible backing is authored beside the start ramp in the Blender model.
            status.transform.localPosition = new Vector3(12 * i + 1.90f, .99f, 3.905f);
            status.characterSize = .091f;
            status.alignment = TextAlignment.Center;
            if (depthText == null)
            {
                depthText = new Material(status.font.material)
                {
                    name = "CanyonSignText",
                    shader = Shader.Find("GUI/Depth Text Shader"),
                    mainTexture = status.font.material.mainTexture
                };
                AssetDatabase.CreateAsset(depthText, fontPath);
            }
            status.GetComponent<MeshRenderer>().sharedMaterial = depthText;
            Transform panelLabel = content.Find($"HandPanelLabel_L{i + 1}");
            if (panelLabel == null) continue;
            TextMesh panel = panelLabel.GetComponent<TextMesh>();
            panel.characterSize = .23f;
            panel.alignment = TextAlignment.Center;
            panel.GetComponent<MeshRenderer>().sharedMaterial = depthText;
        }
    }

    /// <summary>Apply after creating the solo status labels and all three touch panels.</summary>
    internal static void ApplySoloGuidance(Transform content)
    {
        if (content == null || content.name != "TowerPortContent")
            throw new ArgumentException("Solo guidance requires TowerPortContent.", nameof(content));
        Transform old = content.Find("TowerSoloGuidance");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("TowerSoloGuidance").transform;
        root.SetParent(content, false);
        Material backing = AssetDatabase.LoadAssetAtPath<Material>(ArtPath + "/Joint.mat");
        Material edge = AssetDatabase.LoadAssetAtPath<Material>(ArtPath + "/Mint.mat");
        Material textMaterial = AssetDatabase.LoadAssetAtPath<Material>(ArtPath + "/CanyonSignText.mat");
        if (backing == null || edge == null || textMaterial == null)
            throw new InvalidOperationException("Apply TowerClimbArt before the solo guidance.");

        for (int stage = 1; stage <= 3; stage++)
        {
            float x = (stage - 1) * 12f;
            float top = 13.5f + (stage - 1) * 2.6f;
            string suffix = stage == 1 ? "" : $"_L{stage}";
            TextMesh status = content.Find("TowerStatus" + suffix).GetComponent<TextMesh>();
            Vector3 statusPosition = new Vector3(x + 1.9f, 1.39f, 3.87f);
            Board(root, "StartStatusBoard_L" + stage, statusPosition, new Vector2(2.94f, .98f), backing, edge);
            status.transform.localPosition = statusPosition;
            StyleText(status, textMaterial, 36, 3, new Vector2(2.70f, .74f));

            Vector3 tutorialPosition = new Vector3(x - 2f, 1.35f, 3.96f);
            Board(root, "TutorialBoard_L" + stage, tutorialPosition, new Vector2(2.60f, 1.32f), backing, edge);
            var tutorial = new GameObject("TowerSoloTutorial_L" + stage, typeof(TextMesh)).GetComponent<TextMesh>();
            tutorial.transform.SetParent(root, false);
            tutorial.transform.localPosition = tutorialPosition;
            tutorial.text = "FOLLOW GREEN ARROWS\nCLIMB WITH EITHER HAND\nREACH THE GREEN SUMMIT\nFALL? RETURN AND TRY AGAIN";
            StyleText(tutorial, textMaterial, 28, 4, new Vector2(2.38f, 1.08f));

            string summitName = "TowerSummitStatus_L" + stage;
            Transform existing = content.Find(summitName);
            TextMesh summit;
            if (existing != null)
                summit = existing.GetComponent<TextMesh>();
            else
            {
                summit = new GameObject(summitName, typeof(TextMesh)).GetComponent<TextMesh>();
                summit.transform.SetParent(content, false);
                summit.text = "REACH THIS GREEN SUMMIT\nTHEN TOUCH THE GREEN PANEL\nEITHER HAND";
            }
            Vector3 summitPosition = new Vector3(x, top + 2.10f, 7.90f);
            Board(root, "SummitStatusBoard_L" + stage, summitPosition, new Vector2(2.94f, .98f), backing, edge);
            summit.transform.localPosition = summitPosition;
            StyleText(summit, textMaterial, 36, 3, new Vector2(2.70f, .74f));

            Transform panel = content.Find("HandPanelLabel_L" + stage);
            if (panel != null)
                StyleText(panel.GetComponent<TextMesh>(), textMaterial, 12, 2, new Vector2(.58f, .39f));
        }
    }

    private static void Board(Transform parent, string name, Vector3 textPosition, Vector2 size,
        Material backing, Material edge)
    {
        var frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frame.name = name;
        frame.transform.SetParent(parent, false);
        frame.transform.localPosition = textPosition + Vector3.forward * .10f;
        frame.transform.localScale = new Vector3(size.x, size.y, .14f);
        Object.DestroyImmediate(frame.GetComponent<Collider>());
        frame.GetComponent<MeshRenderer>().sharedMaterial = backing;

        var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
        stripe.name = name + "MintEdge";
        stripe.transform.SetParent(parent, false);
        stripe.transform.localPosition = textPosition + new Vector3(0, size.y * .5f - .025f, .023f);
        stripe.transform.localScale = new Vector3(size.x, .028f, .02f);
        Object.DestroyImmediate(stripe.GetComponent<Collider>());
        stripe.GetComponent<MeshRenderer>().sharedMaterial = edge;
    }

    private static void StyleText(TextMesh label, Material material, int columns, int rows, Vector2 usableSize)
    {
        string saved = label.text;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 48;
        label.fontStyle = FontStyle.Normal;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.white;
        label.transform.localRotation = Quaternion.identity;
        label.transform.localScale = Vector3.one * .2f;
        label.characterSize = 1f;
        label.text = string.Join("\n", Enumerable.Repeat(new string('W', columns), rows));
        MeshRenderer renderer = label.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        Vector3 size = renderer.bounds.size;
        label.characterSize *= Mathf.Min(usableSize.x / Mathf.Max(size.x, .001f),
            usableSize.y / Mathf.Max(size.y, .001f));
        label.text = saved;
    }

    private static void ConfigureSky(Transform mapRoot)
    {
        const string skyPath = ArtPath + "/CanyonSky.png";
        const string materialPath = ArtPath + "/CanyonSky.mat";
        var sky = AssetDatabase.LoadAssetAtPath<Cubemap>(skyPath);
        if (sky == null)
            throw new FileNotFoundException("Generate the Tower Climb sky in Blender.", skyPath);
        Material preview = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (preview == null)
        {
            preview = new Material(Shader.Find("Skybox/Cubemap")) { name = "CanyonSky" };
            AssetDatabase.CreateAsset(preview, materialPath);
        }
        preview.SetTexture("_Tex", sky);
        preview.SetColor("_Tint", Color.white * .5f);
        EditorUtility.SetDirty(preview);
        var descriptor = new SerializedObject(mapRoot.GetComponent("MapDescriptor"));
        descriptor.FindProperty("AddSkybox").boolValue = true;
        descriptor.FindProperty("CustomSkybox").objectReferenceValue = sky;
        descriptor.FindProperty("CustomSkyboxTint").colorValue = Color.white;
        descriptor.ApplyModifiedPropertiesWithoutUndo();
        RenderSettings.skybox = preview;
    }

    private static void PlaceModel(string model, Transform parent, IReadOnlyDictionary<string, Material> palette)
    {
        string path = $"{ArtPath}/{model}.obj";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null)
            throw new FileNotFoundException("Generate the Tower Climb models in Blender.", path);
        var instance = Object.Instantiate(asset, parent, false);
        instance.name = model;
        foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>())
        {
            if (!palette.TryGetValue(filter.name, out Material material) &&
                !palette.TryGetValue(filter.sharedMesh.name, out material))
                throw new InvalidOperationException($"Unknown OBJ group {filter.name}/{filter.sharedMesh.name} in {path}.");
            var renderer = filter.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            GameObjectUtility.SetStaticEditorFlags(filter.gameObject, StaticEditorFlags.BatchingStatic);
        }
    }
}

internal sealed class TowerClimbModelImporter : AssetPostprocessor
{
    private bool IsTowerModel => assetPath.StartsWith(TowerClimbArt.ArtPath + "/", StringComparison.Ordinal) &&
                                 assetPath.EndsWith(".obj", StringComparison.Ordinal);

    private void OnPreprocessModel()
    {
        if (!IsTowerModel) return;
        var model = (ModelImporter)assetImporter;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.addCollider = false;
    }

    private void OnPreprocessTexture()
    {
        if (assetPath != TowerClimbArt.ArtPath + "/CanyonSky.png") return;
        var texture = (TextureImporter)assetImporter;
        texture.textureShape = TextureImporterShape.TextureCube;
        texture.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
    }

    private void OnPostprocessModel(GameObject root)
    {
        if (!IsTowerModel) return;
        var sun = new Vector3(-.43f, .79f, -.42f).normalized;
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
        {
            Mesh mesh = filter.sharedMesh;
            bool navigation = filter.name is "Green" or "Mint" or "Jade";
            bool distant = filter.name == "Distant";
            mesh.colors32 = mesh.normals.Select(normal =>
            {
                float diffuse = Mathf.Max(0f, Vector3.Dot(normal, sun));
                byte value = (byte)Mathf.RoundToInt(Mathf.Lerp(navigation ? 205 : distant ? 185 : 128, 255, diffuse));
                return new Color32(value, value, value, 255);
            }).ToArray();
        }
    }
}
