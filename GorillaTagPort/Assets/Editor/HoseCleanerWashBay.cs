using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal static class HoseCleanerWashBay
{
    internal const string ScenePath = "Assets/Scenes/HoseCleanerPort.unity";
    internal const string Folder = "Assets/Port/HoseCleaner";
    internal const string ContentName = "HoseCleanerPortContent";
    private const string Decoration = "HoseCleanerWashHall";
    private const string PlateTrim = "HoseCleanerPlateTrim";

    private static readonly Dictionary<string, Color> Colors = new()
    {
        ["Frame"] = new(.19f, .33f, .36f), ["Wall"] = new(.16f, .49f, .50f),
        ["Panel"] = new(.24f, .59f, .60f), ["Deck"] = new(.31f, .45f, .47f),
        ["Grate"] = new(.39f, .56f, .57f), ["Shadow"] = new(.075f, .15f, .18f),
        ["Pipe"] = new(.20f, .70f, .72f), ["Amber"] = new(.99f, .65f, .23f),
        ["Lamp"] = new(1, .89f, .63f), ["Glass"] = new(.50f, .83f, .87f),
        ["White"] = new(.84f, .92f, .90f), ["Jade"] = new(.32f, .96f, .51f),
        ["Face"] = new(.40f, .22f, .10f),
        ["Ink"] = new(.045f, .10f, .12f),
    };

    [MenuItem("Tools/Port Maps/Apply Hose Cleaner Wash Bay Art")]
    internal static void ApplyToScene()
    {
        var scene = PortBuildCommon.OpenOrCopyScene(ScenePath);
        Transform content = GameObject.Find("MapRoot").transform.Find(ContentName);
        Apply(content);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save HoseCleanerPort.");
        AssetDatabase.SaveAssets();
    }

    // Call after DressCourse in the HoseCleaner branch of SevenPortBuilders.Build.
    internal static void Apply(Transform content)
    {
        if (content == null || content.name != ContentName)
            throw new ArgumentException("Hose Cleaner content is required.", nameof(content));

        GameObject hall = LoadModel("WashHall");
        GameObject plate = LoadModel("WashPlate");
        var targets = new Transform[5];
        for (int i = 0; i < targets.Length; i++)
            targets[i] = RequiredChild(content, "DirtTarget_" + i);

        Mesh faceMesh = SaveFaceMesh(plate.transform, targets[0].localScale);
        Material faceMaterial = MaterialFor("Face");
        foreach (string name in new[] { Decoration, PlateTrim, "HoseCleanerScenery",
                     "HoseCleanerTrim", "HoseCleanerSurroundings", "EntryArrows" })
        {
            Transform previous = content.Find(name);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
        }

        Transform hallInstance = Place(hall, content, Decoration, Vector3.zero);
        Style(hallInstance);

        Transform trims = new GameObject(PlateTrim).transform;
        trims.SetParent(content, false);
        foreach (Transform target in targets)
        {
            // Luau sets the color of this direct renderer. Keep its name, transform and collider.
            target.GetComponent<MeshFilter>().sharedMesh = faceMesh;
            target.GetComponent<MeshRenderer>().sharedMaterial = faceMaterial;
            Transform trim = Place(plate, trims, target.name + "_Mount", target.localPosition);
            Object.DestroyImmediate(RequiredChild(trim, "WashPlate_Face").gameObject);
            Style(trim);
        }

        Material floor = MaterialFor("Deck", vertexColor: false);
        RequiredChild(content, "Entry").GetComponent<MeshRenderer>().sharedMaterial = floor;
        RequiredChild(content, "CourseFloor").GetComponent<MeshRenderer>().sharedMaterial = floor;

        Transform status = RequiredChild(content, "HoseCleanerStatus");
        FormatText(status, .029f, Color.white);
        status.GetComponent<TextMesh>().anchor=TextAnchor.LowerCenter;
        Backing(hallInstance, "HoseStatusBacking", status.localPosition+Vector3.up*.20f, new(4.25f,.60f,.10f));
        Sign(hallInstance, "HoseCleanerWashTitle", "HOSE CLEANER",
            status.localPosition + new Vector3(0,.78f,0), .060f, Colors["White"]);
        Transform start = RequiredChild(content, "EntryInstruction");
        FormatText(start, .041f, Colors["Jade"]);
        Backing(hallInstance, "HoseStartBacking", start.localPosition, new(3.9f,.30f,.10f));
        bool cooperative = content.Find("HoseReady_1") != null;
        if(cooperative) start.GetComponent<TextMesh>().text="BOTH ENTER READY ZONES";
        Guide(hallInstance, "HoseRightHandGuide", cooperative
            ? "ONE PLAYER HOLDS THE PUMP\nPARTNER SWEEPS RIGHT HAND\nSWAP ROLES AT THE NEXT PLATE"
            : "RIGHT HAND SWEEP\nAIM AT ROUND PLATES\nPAUSE TO REFILL",
            new(-2.60f,1.85f,4.60f), new(2.34f,.80f,.12f));
        Guide(hallInstance, "HoseGoalGuide", cooperative
            ? "CLEAN 5 PLATES TOGETHER\nBOTH ENTER THE GREEN EXIT\nBOTH SWIPE TO CONTINUE"
            : "CLEAN ALL 5 PLATES\nTHEN ENTER GREEN EXIT",
            new(2.60f,1.85f,4.60f), new(2.34f,.80f,.12f));
        Guide(hallInstance, "HoseRecoveryGuide", cooperative
            ? "PARTNER LOST? WAIT TO REJOIN\nRETRY FROM THIS PLATE"
            : "FELL OFF THE WALKWAY?\nRETURN AT GREEN ARROWS",
            new(2.80f,1.70f,7.15f), new(2.18f,.48f,.10f));
        // Place recovery copy on the rear face so it is read on return toward the entry.
        Transform recovery = hallInstance.Find("HoseRecoveryGuide");
        recovery.localRotation = Quaternion.Euler(0,180,0);
        recovery.localPosition = new(2.80f,1.70f,7.28f);
        FormatText(recovery,.023f,Colors["White"]);
        hallInstance.Find("HoseRecoveryGuideBacking").localPosition = new(2.80f,1.70f,7.20f);
        Sign(hallInstance, "HoseExitLabel", cooperative
            ? "CLEAN ALL 5 TOGETHER\nBOTH ENTER GREEN EXIT"
            : "CLEAN ALL 5\nENTER GREEN EXIT", new(0,1.55f,53.13f),
            .065f, Colors["Jade"]);
        if (cooperative) ApplyCooperativeFixtures(content, hallInstance);
        else StyleResultPanel(content);
        Font font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        foreach(TextMesh label in content.GetComponentsInChildren<TextMesh>(true))
        {
            label.font=font;
            label.GetComponent<Renderer>().sharedMaterial=FontMaterial(font);
        }
    }

    private static void ApplyCooperativeFixtures(Transform content, Transform art)
    {
        // Code creates all these markers before Apply. Their transforms and collider state stay intact.
        for (int slot=1; slot<=2; slot++)
        {
            Transform ready=RequiredChild(content,"HoseReady_"+slot);
            SkinModel(ready,"HoseReadyPad",new(0,-ready.localPosition.y,0));
            Sign(art,"HoseReadyGuide_"+slot,"PLAYER "+slot+"\nSTAND IN THIS ZONE",
                new(ready.localPosition.x,.18f,ready.localPosition.z-.80f),.031f,Colors["White"]);
            Transform next=RequiredChild(content,"HoseNext_"+slot);
            next.GetComponent<MeshRenderer>().sharedMaterial=MaterialFor("Jade",vertexColor:false);
            FormatText(RequiredChild(content,"HoseNextLabel_"+slot),.018f,Colors["Ink"]);
        }
        for (int i=0; i<5; i++)
        {
            Transform pump=RequiredChild(content,"HosePump_"+i);
            SkinModel(pump,"HoseSupplyPump",Vector3.zero);
            Vector3 at=pump.localPosition;
            Guide(art,"HosePumpGuide_"+i,"PUMP "+(i+1)+" / 5\nHOLD HAND HERE",
                at+new Vector3(0,-.50f,-.35f),new(1.15f,.34f,.08f),.018f);
            Transform target=RequiredChild(content,"DirtTarget_"+i);
            Vector3 tag=target.localPosition+new Vector3(0,-.72f,-.23f);
            Backing(art,"HosePlateTagBacking_"+i,tag,new(1.4f,.20f,.08f));
            Sign(art,"HosePlateTag_"+i,"PLATE "+(i+1)+" / 5",tag,.026f,Colors["White"]);
            Transform station=content.Find("HoseStationStatus_"+i);
            if(station!=null)
            {
                FormatText(station,.029f,Colors["White"]);
                station.GetComponent<TextMesh>().anchor=TextAnchor.LowerCenter;
                Backing(art,"HoseStationStatus_"+i+"Backing",station.localPosition+Vector3.up*.20f,new(4.25f,.60f,.10f));
            }
        }
    }

    private static void SkinModel(Transform marker,string modelName,Vector3 offset)
    {
        Transform model=LoadModel(modelName).transform;
        MeshFilter[] filters=model.GetComponentsInChildren<MeshFilter>();
        Vector3 scale=marker.localScale;
        Matrix4x4 toMarker=Matrix4x4.Scale(new(1/scale.x,1/scale.y,1/scale.z)) *
            Matrix4x4.Translate(offset);
        var parts=filters.Select(filter=>new CombineInstance
        {
            mesh=filter.sharedMesh,
            transform=toMarker*model.worldToLocalMatrix*filter.transform.localToWorldMatrix
        }).ToArray();
        var mesh=new Mesh {name=marker.name+"Art"};
        mesh.CombineMeshes(parts,false);
        string path=Folder+"/"+marker.name+"Art.asset";
        Mesh saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved==null) { AssetDatabase.CreateAsset(mesh,path); saved=mesh; }
        else
        {
            EditorUtility.CopySerialized(mesh,saved);
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(mesh);
        }
        marker.GetComponent<MeshFilter>().sharedMesh=saved;
        MeshRenderer renderer=marker.GetComponent<MeshRenderer>();
        renderer.sharedMaterials=filters.Select(filter=>
            MaterialFor(filter.name[(filter.name.IndexOf('_')+1)..])).ToArray();
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
    }

    private static void FormatText(Transform marker, float effectiveSize, Color color)
    {
        TextMesh label = marker.GetComponent<TextMesh>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 48;
        label.characterSize = effectiveSize / Mathf.Abs(marker.localScale.x);
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = color;
        marker.GetComponent<Renderer>().sharedMaterial = FontMaterial(label.font);
    }

    private static Material FontMaterial(Font font)
    {
        const string path=Folder+"/HoseDepthText.mat";
        Material material=AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader=Shader.Find("GUI/Depth Text Shader");
        if(shader==null) throw new InvalidOperationException("The official SDK depth text shader is missing.");
        if(material==null)
        {
            material=new Material(shader) {name="HoseDepthText"};
            AssetDatabase.CreateAsset(material,path);
        }
        font.RequestCharactersInTexture(new string(Enumerable.Range(32,95).Select(i=>(char)i).ToArray()),48);
        material.mainTexture=font.material.mainTexture;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void Sign(Transform parent, string name, string value, Vector3 at, float size, Color color)
    {
        PortBuildCommon.Text(parent, name, value, at, size);
        FormatText(parent.Find(name), size, color);
    }

    private static void Backing(Transform parent, string name, Vector3 at, Vector3 size)
    {
        GameObject board = PortBuildCommon.Cube(parent, name, at + Vector3.forward*.065f,
            size, MaterialFor("Ink", vertexColor:false));
        Object.DestroyImmediate(board.GetComponent<Collider>());
    }

    private static void Guide(Transform parent, string name, string value, Vector3 at, Vector3 size,float fontSize=.028f)
    {
        Backing(parent,name+"Backing",at,size);
        Sign(parent,name,value,at,fontSize,Colors["White"]);
    }

    private static void StyleResultPanel(Transform content)
    {
        Transform panel = RequiredChild(content,"HandPanel");
        panel.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor("Jade",vertexColor:false);
        Transform label = RequiredChild(content,"HandPanelLabel");
        FormatText(label,.0105f,Colors["Ink"]);
    }

    private static Transform RequiredChild(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        return child != null ? child : throw new InvalidOperationException($"Missing {parent.name}/{name}.");
    }

    private static GameObject LoadModel(string name) =>
        AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}.fbx")
        ?? throw new InvalidOperationException($"Regenerate the Hose Cleaner model {name}.fbx.");

    private static Transform Place(GameObject prefab, Transform parent, string name, Vector3 position)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        instance.name = name;
        instance.transform.localPosition = position;
        return instance.transform;
    }

    private static void Style(Transform root)
    {
        foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
        {
            string paletteName = renderer.name[(renderer.name.IndexOf('_') + 1)..];
            renderer.sharedMaterial = MaterialFor(paletteName);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic);
        }
    }

    private static Material MaterialFor(string name, bool vertexColor = true)
    {
        // Retain the SDK shader and _BaseColor property used by GameObject:setColor.
        string path = $"{Folder}/Wash{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("GorillaTag/UberShader")) { name = "Wash" + name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", Colors[name]);
        material.SetFloat("_UseVertexColor", vertexColor ? 1 : 0);
        if (vertexColor) material.EnableKeyword("_USE_VERTEX_COLOR");
        else material.DisableKeyword("_USE_VERTEX_COLOR");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Mesh SaveFaceMesh(Transform plate, Vector3 targetScale)
    {
        Transform face = RequiredChild(plate, "WashPlate_Face");
        Vector3 inverseScale = new(1 / targetScale.x, 1 / targetScale.y, 1 / targetScale.z);
        var mesh = new Mesh { name = "WashPlateFace" };
        mesh.CombineMeshes(new[] { new CombineInstance
        {
            mesh = face.GetComponent<MeshFilter>().sharedMesh,
            transform = Matrix4x4.Scale(inverseScale) * plate.worldToLocalMatrix * face.localToWorldMatrix,
        } });
        string path = $"{Folder}/WashPlateFace.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(mesh);
        return existing;
    }
}

internal sealed class HoseCleanerModelImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(HoseCleanerWashBay.Folder+"/",StringComparison.Ordinal) ||
            !assetPath.EndsWith(".fbx",StringComparison.Ordinal)) return;
        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importAnimation = false;
    }
}
