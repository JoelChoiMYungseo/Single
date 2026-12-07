using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static PortArt;

internal static class SamuraiPortBuilder
{
    private const string ScenePath = "Assets/Scenes/SamuraiPort.unity";
    private const string RulesPath = "Assets/Port/SamuraiRun.txt";
    private static readonly Vector3 Hidden = new(0, -30, 0);

    [MenuItem("Tools/Port Maps/Build Samurai Bamboo")]
    internal static void Build()
    {
        var scene = PortBuildCommon.OpenOrCopyScene(ScenePath);
        var arena = PortBuildCommon.ResetContent("SamuraiPortContent");
        var ground = Material("Courtyard", new Color(.43f, .28f, .20f));
        var timber = Material("Lacquer", new Color(.34f, .125f, .085f));
        var stone = Material("Stone", new Color(.25f, .245f, .22f));
        var cream = Material("Parchment", new Color(.86f, .67f, .40f));
        var jade = Material("Arrow", new Color(.12f, .82f, .38f));
        var gold = Material("Power", new Color(.96f, .54f, .12f));
        var blue = Material("Reach", new Color(.18f, .65f, .93f));

        PortBuildCommon.Cube(arena, "Entry", new(0,-.25f,3.3f), new(6,.5f,6.6f), ground);
        PortBuildCommon.Cube(arena, "Courtyard", new(0,-.25f,17.2f), new(25,.5f,22.4f), ground);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            PortBuildCommon.Cube(arena, "SideWall", new(sign*12.25f,1.5f,17.2f), new(.45f,3,22.5f), stone);
            PortBuildCommon.Cube(arena, "Sill", new(sign*12.25f,3,17.2f), new(.62f,.24f,22.7f), timber);
            PortBuildCommon.Cube(arena, "GateWing", new(sign*7.65f,1.5f,6.2f), new(9.3f,3,.45f), stone);
        }
        PortBuildCommon.Cube(arena, "RearWall", new(0,1.5f,28.15f), new(24.7f,3,.45f), stone);
        PortBuildCommon.Cube(arena, "RearSill", new(0,3,28.15f), new(24.8f,.24f,.62f), timber);

        var arrows = new List<Part>();
        for (int i = 0; i < 3; i++)
        {
            float z = 2.65f + i*.8f;
            arrows.Add(Slab(-.29f,.025f,z,.68f,.024f,.16f,-27));
            arrows.Add(Slab(.29f,.025f,z,.68f,.024f,.16f,27));
        }
        Scenery(arena, "SamuraiEntryArrows", jade, arrows);
        DressArena(arena, cream);
        ConfigureDusk(arena.parent);

        MakeBoard(arena, 1, new(0,2.68f,5.75f), 0, timber);
        MakeBoard(arena, 2, new(0,2.25f,27.82f), 0, timber);
        MakeBoard(arena, 3, new(-11.95f,2.20f,17.2f), -90, timber);
        MakeBoard(arena, 4, new(11.95f,2.20f,17.2f), 90, timber);
        MakeBoard(arena, 5, new(0,2.68f,6.65f), 180, timber);
        MakeChoice(arena, "Power", -3.7f, "+1 POWER", gold);
        MakeChoice(arena, "Reach", 3.7f, "+32 cm REACH", blue);

        for (int i = 1; i <= 10; i++)
        {
            bool brute = i > 7;
            var enemy = Visual(arena, "SamuraiSpirit_" + i, Hidden, brute
                ? Shaded("Oni", new(.77f,.19f,.13f)) : Shaded("Wisp", new(.48f,.29f,.77f)));
            if (brute)
                SkinShaded(enemy, "SamuraiOni",
                    Orb(0,.74f,0,1.20f,1.35f,.94f), Orb(0,1.24f,.24f,.83f,.63f,.76f),
                    Orb(-.58f,.72f,.12f,.54f,.73f,.60f), Orb(.58f,.72f,.12f,.54f,.73f,.60f),
                    Drum(-.31f,1.6f,.14f,.18f,.50f,.18f,26), Drum(.31f,1.6f,.14f,.18f,.50f,.18f,-26),
                    Orb(-.21f,.26f,.13f,.49f,.51f,.52f), Orb(.21f,.26f,.13f,.49f,.51f,.52f),
                    Orb(-.16f,1.29f,.59f,.18f,.11f,.15f), Orb(.16f,1.29f,.59f,.18f,.11f,.15f),
                    Orb(0,1.10f,.57f,.35f,.16f,.23f));
            else
                SkinShaded(enemy, "SamuraiWisp",
                    Orb(0,.57f,0,.73f,1.04f,.62f), Orb(0,.96f,.15f,.56f,.51f,.49f),
                    Orb(-.37f,.48f,.10f,.35f,.53f,.39f), Orb(.37f,.48f,.10f,.35f,.53f,.39f),
                    Drum(0,1.18f,.06f,.93f,.08f,.84f), Orb(0,1.31f,.04f,.69f,.38f,.67f),
                    Orb(-.11f,1.02f,.37f,.11f,.17f,.12f), Orb(.11f,1.02f,.37f,.11f,.17f,.12f));
        }

        var blade = Visual(arena, "Blade", Hidden, Material("Steel", new(.76f,.90f,1)));
        Skin(blade, "SamuraiWaveBlade",
            Slab(0,0,.47f,.054f,.018f,.83f),
            Slab(-.014f,0,.885f,.039f,.018f,.12f,12),
            Drum(0,0,.04f,.16f,.018f,.10f,pitch:90),
            Drum(0,0,-.061f,.041f,.19f,.041f,pitch:90));

        for (int slot = 2; slot <= 4; slot++)
        {
            var peerBlade = Object.Instantiate(blade, arena);
            peerBlade.name = "Blade_" + slot;
        }

        PortBuildCommon.AttachLuau(RulesPath, "Assets/Port/SamuraiRun.asset");
        PortBuildCommon.SaveAndRegister(scene, ScenePath);
        Debug.Log("[Samurai] Bamboo grove built with 10 pooled spirits and two walk-in choices.");
    }

    private static Material Material(string name, Color color) =>
        PortBuildCommon.Material("Samurai" + name, color);

    private static Material Shaded(string name, Color color)
    {
        Material material = Material(name, color);
        material.SetFloat("_UseVertexColor", 1);
        material.EnableKeyword("_USE_VERTEX_COLOR");
        return material;
    }

    private static GameObject Visual(Transform parent, string name, Vector3 position, Material material)
    {
        GameObject obj = PortBuildCommon.Cube(parent, name, position, Vector3.one, material);
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        var renderer = obj.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return obj;
    }

    private static void MakeBoard(Transform arena, int index, Vector3 position, float yaw, Material timber)
    {
        var mount = new GameObject("DojoBoard_" + index).transform;
        mount.SetParent(arena, false);
        mount.SetLocalPositionAndRotation(position, Quaternion.Euler(0,yaw,0));
        var panel = Visual(mount, "BoardBacking", Vector3.zero, timber);
        panel.transform.localScale = new Vector3(5.35f,1.22f,.12f);
        string text = index == 1 ? "SAMURAI BAMBOO\nFOLLOW THE GREEN ARROWS" : "";
        PortBuildCommon.Text(mount, "SamuraiStatus_" + index, text,
            new(0,0,-.075f), .062f);
        mount.Find("SamuraiStatus_" + index).GetComponent<TextMesh>().alignment = TextAlignment.Center;
    }

    private static void MakeChoice(Transform arena, string key, float x, string text, Material color)
    {
        var pad = Visual(arena, "Samurai" + key + "Pad", new(x,-30,9), color);
        Skin(pad, "Samurai" + key + "Circle", Drum(0,0,0,2.7f,.04f,2.7f));
        PortBuildCommon.Text(arena, "Samurai" + key + "Label", text, new(x,-30,7.52f), .072f);
        arena.Find("Samurai" + key + "Label").localRotation = Quaternion.Euler(0,180,0);
    }

    private static void DressArena(Transform arena, Material cream)
    {
        var palette = new Dictionary<string, Material>
        {
            ["RoofSlate"] = Shaded("RoofSlate", new(.28f,.26f,.30f)),
            ["RoofRib"] = Shaded("RoofRib", new(.38f,.33f,.35f)),
            ["RoofEdge"] = Shaded("RoofEdge", new(.25f,.19f,.19f)),
            ["RoofShadow"] = Shaded("RoofShadow", new(.25f,.18f,.15f)),
            ["Timber"] = Shaded("TimberBeam", new(.37f,.21f,.15f)),
            ["Vermilion"] = Shaded("Vermilion", new(.72f,.25f,.14f)),
            ["VermilionLight"] = Shaded("VermilionLight", new(.86f,.39f,.22f)),
            ["Brass"] = Shaded("Brass", new(.87f,.59f,.27f)),
            ["Paper"] = Material("LanternPaper", new(1f,.76f,.37f)),
            ["Bamboo"] = Shaded("BambooStem", new(.45f,.54f,.23f)),
            ["BambooLight"] = Shaded("BambooLight", new(.58f,.63f,.27f)),
            ["BambooDark"] = Shaded("BambooDark", new(.26f,.37f,.21f)),
            ["BambooJoint"] = Shaded("BambooJoint", new(.66f,.69f,.34f)),
            ["Leaves"] = Shaded("BambooLeaf", new(.32f,.48f,.21f)),
            ["LeafLight"] = Shaded("BambooLeafLight", new(.51f,.61f,.27f))
        };

        PlaceModel(arena, "DojoPavilion", "SamuraiEntrancePosts", new(0,0,6.15f), new(.85f,.84f,.85f), palette);
        PlaceModel(arena, "DojoRoof", "SamuraiEntranceRoof", new(0,3.97f,6.15f), new(.85f,.66f,.77f), palette);
        PlaceModel(arena, "DojoPavilion", "SamuraiRearPosts", new(0,0,27.62f), Vector3.one, palette);
        PlaceModel(arena, "DojoRoof", "SamuraiRearRoof", new(0,4.77f,27.62f), Vector3.one, palette);
        PlaceModel(arena, "DojoRoof", "SamuraiUpperRoof", new(0,6.57f,31.25f), new(1.2f,1.08f,1.36f), palette);
        PlaceModel(arena, "DojoBamboo", "SamuraiGrove", Vector3.zero, Vector3.one, palette);

        var timber = new List<Part>();
        var plaster = new List<Part>();
        var windows = new List<Part>();
        var rocks = new List<Part>();
        var paving = new List<Part>();
        var beds = new List<Part>();
        plaster.Add(Slab(0,4.26f,31.25f,8.35f,4.56f,2.87f));
        timber.Add(Slab(0,4.46f,29.77f,8.5f,.19f,.18f));
        timber.Add(Slab(0,6.46f,31.25f,9.10f,.33f,3.02f));
        for (int i = -2; i <= 2; i++)
        {
            float x = i*1.55f;
            timber.Add(Slab(x,5.53f,29.755f,1.31f,1.34f,.115f));
            windows.Add(Slab(x,5.53f,29.685f,1.11f,1.13f,.055f));
            for (int bar = -1; bar <= 1; bar++)
                timber.Add(Slab(x+bar*.28f,5.53f,29.64f,.045f,1.16f,.045f));
            timber.Add(Slab(x,5.53f,29.64f,1.16f,.047f,.045f));
        }

        // Place the garden beds below the edge of the walkway.
        // Keep the lane, choice circles, and inner edge of each combat wall clear.
        for (int side = -1; side <= 1; side += 2)
        {
            beds.Add(Slab(side*5.33f,-.42f,2.45f,4.70f,.45f,7.80f));
            for (int i = 0; i < 9; i++)
            {
                float z = 7.24f+i*2.47f;
                timber.Add(Slab(side*11.99f,1.48f,z,.12f,2.68f,.22f));
                plaster.Add(Slab(side*12f,1.62f,z+1.23f,.10f,1.80f,2.24f));
                rocks.Add(Orb(side*13.25f,.47f,z,2.9f,1.73f,2.38f));
            }
            timber.Add(Slab(side*11.94f,.68f,17.28f,.14f,.16f,22.12f));
            timber.Add(Slab(side*11.94f,2.64f,17.28f,.14f,.16f,22.12f));
            for (int i = 0; i < 4; i++)
            {
                float x = side*(3.36f+i*2.39f);
                timber.Add(Slab(x,1.49f,5.942f,.19f,2.78f,.14f));
                timber.Add(Slab(x,1.49f,6.458f,.19f,2.78f,.14f));
                plaster.Add(Slab(x+side*1.15f,1.55f,5.96f,2.05f,1.83f,.09f));
                plaster.Add(Slab(x+side*1.15f,1.55f,6.44f,2.05f,1.83f,.09f));
                rocks.Add(Orb(side*(3.3f+i*.92f),.17f,.87f+i*1.23f,1.67f,1.01f,1.53f));
            }
            for (int i = 0; i < 10; i++)
            {
                float z = .42f+i*.58f;
                paving.Add(Slab(side*1.92f,.006f,z,.25f,.012f,.51f,side*(i%3-1)*4));
                if (i%3 == 0) rocks.Add(Orb(side*2.88f,.11f,z,.59f,.52f,.42f));
            }
        }

        var path = new List<Part>();
        for (int i = 0; i < 13; i++)
            path.Add(Slab(0,.003f,.27f+i*.51f,3.52f,.008f,.50f));
        Scenery(arena, "SamuraiApproach", Material("ApproachStone", new(.52f,.36f,.27f)), path);
        Scenery(arena, "SamuraiApproachEdging", Shaded("ApproachEdging", new(.64f,.47f,.33f)), paving, shade: true);
        Scenery(arena, "SamuraiDojoTrim", Shaded("DojoTrim", new(.46f,.26f,.19f)), timber, shade: true);
        Scenery(arena, "SamuraiDojoPlaster", Material("DojoPlaster", new(.43f,.34f,.27f)), plaster);
        Scenery(arena, "SamuraiDojoWindows", Material("DojoWindow", new(.91f,.57f,.32f)), windows);
        Scenery(arena, "SamuraiGardenBeds", Material("GardenEarth", new(.29f,.225f,.17f)), beds);
        Scenery(arena, "SamuraiGardenStones", Shaded("GardenStone", new(.37f,.39f,.30f)), rocks, shade: true);
        Scenery(arena, "SamuraiMoon", Material("Moon", new(1,.80f,.50f)),
            new List<Part> { Disc(3.6f,15.2f,49f,6.4f,.1f,6.4f) });

        var inlay = new List<Part>();
        for (int i = 0; i < 20; i++)
        {
            float angle = i * Mathf.PI / 10;
            inlay.Add(Slab(Mathf.Sin(angle)*10,.012f,17.1f+Mathf.Cos(angle)*9.2f,2.45f,.015f,.11f,angle*Mathf.Rad2Deg));
        }
        Scenery(arena, "SamuraiCourtyardInlay", cream, inlay);
    }

    private static void ConfigureDusk(Transform mapRoot)
    {
        const string texturePath = "Assets/Port/ArtModels/DojoDusk.png";
        var sky = AssetDatabase.LoadAssetAtPath<Cubemap>(texturePath);
        if (sky == null)
            throw new System.IO.FileNotFoundException("Run Tools/build_samurai_roof.py in Blender first.", texturePath);

        var descriptor = new SerializedObject(mapRoot.GetComponent("MapDescriptor"));
        descriptor.FindProperty("AddSkybox").boolValue = true;
        descriptor.FindProperty("CustomSkybox").objectReferenceValue = sky;
        descriptor.FindProperty("CustomSkyboxTint").colorValue = Color.white;
        descriptor.ApplyModifiedPropertiesWithoutUndo();

        // The SDK uses the descriptor in game. RenderSettings previews the same cubemap locally.
        const string materialPath = "Assets/Port/Materials/SamuraiDusk.mat";
        var preview = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (preview == null)
        {
            preview = new Material(Shader.Find("Skybox/Cubemap")) { name = "SamuraiDusk" };
            AssetDatabase.CreateAsset(preview, materialPath);
        }
        preview.SetTexture("_Tex", sky);
        preview.SetColor("_Tint", new Color(.5f,.5f,.5f));
        EditorUtility.SetDirty(preview);
        RenderSettings.skybox = preview;
    }

    private static void PlaceModel(Transform parent, string model, string name, Vector3 position, Vector3 scale,
        IReadOnlyDictionary<string, Material> palette)
    {
        string path = "Assets/Port/ArtModels/" + model + ".obj";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null)
            throw new System.IO.FileNotFoundException("Run Tools/build_samurai_roof.py in Blender first.", path);

        var instance = Object.Instantiate(asset, parent);
        instance.name = name;
        instance.transform.localPosition = position;
        instance.transform.localScale = scale;
        foreach (var filter in instance.GetComponentsInChildren<MeshFilter>())
        {
            var renderer = filter.GetComponent<MeshRenderer>();
            if (!palette.TryGetValue(filter.name, out var material) &&
                !palette.TryGetValue(filter.sharedMesh.name, out material))
                throw new System.InvalidOperationException($"Unknown OBJ group {filter.name}/{filter.sharedMesh.name} in {path}.");
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            GameObjectUtility.SetStaticEditorFlags(filter.gameObject, StaticEditorFlags.BatchingStatic);
        }
    }
}
