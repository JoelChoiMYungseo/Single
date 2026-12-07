using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Visuals for the rescue module. Gameplay markers and colliders belong to CoopHoseBuilder.</summary>
public static class CoopHoseArt
{
    public const string Folder = "Assets/Port/CoopAdventure/Art/HoseArt";
    private const string ArtRoot = "HoseArtContent";
    private static readonly Dictionary<string, Color> Palette = new()
    {
        ["Frame"] = new(.19f,.33f,.36f), ["Wall"] = new(.16f,.49f,.50f),
        ["Panel"] = new(.24f,.59f,.60f), ["Deck"] = new(.31f,.45f,.47f),
        ["Grate"] = new(.39f,.56f,.57f), ["Shadow"] = new(.075f,.15f,.18f),
        ["Pipe"] = new(.20f,.70f,.72f), ["Amber"] = new(.99f,.65f,.23f),
        ["Lamp"] = new(1,.89f,.63f), ["Cream"] = new(.91f,.85f,.69f),
        ["Orange"] = new(1,.43f,.16f), ["Yellow"] = new(1,.80f,.22f),
        ["RoleTeal"] = new(.27f,.93f,.90f), ["Dirt"] = new(.40f,.24f,.11f),
        ["MudLight"] = new(.53f,.34f,.16f), ["Jade"] = new(.32f,.96f,.51f),
    };

    public static void Apply(Transform parent)
    {
        if (parent == null) throw new ArgumentNullException(nameof(parent));
        Transform[] markers = new[] { "WashDirt_1", "WashDirt_2", "RescueHandle_1",
            "RescueHandle_2", "RescueGate", "RescueStatus" }.Select(name => Require(parent,name)).ToArray();
        // Resolve every model before replacing existing art.
        foreach (string model in new[] { "HoseRescueShell", "RescueCase", "RescueDoor",
                     "WashLock", "DirtCover", "RevealHandle", "CleanerPad", "RescuerPad" })
            Model(model);
        Transform previous = parent.Find(ArtRoot);
        if (previous != null) Object.DestroyImmediate(previous.gameObject);
        Transform art = new GameObject(ArtRoot).transform;
        art.SetParent(parent,false);
        Place("HoseRescueShell",art,"HoseRescueArchitecture",Vector3.zero);
        Place("RescueCase",art,"FriendRescueCase",new(0,0,12.3f));
        Place("CleanerPad",art,"HoseRoleTealPad",new(-2.7f,0,6.8f));
        Place("RescuerPad",art,"HoseRoleYellowPad",new(2.7f,0,6.8f));

        for (int i=0; i<2; i++)
        {
            float x = i==0 ? -1.4f : 1.4f;
            Transform mount = Place("WashLock",art,"WashLockRim_"+(i+1),new(x,1.35f,9));
            mount.localScale = new(.72f,.77f,.72f);
            Skin(markers[i],"DirtCover",new(.72f,.77f,.28f));
            Skin(markers[i+2],"RevealHandle",Vector3.one);
            Sign(art,"LockRole_"+i, i==0 ? "A WASH   /   B PULL" : "B WASH   /   A PULL",
                new(x,2.19f,9.08f),.035f,Palette["Cream"]);
            // The arrow points toward the player (-Z), matching the validated pull.
            Sign(art,"PullGuide_"+i,"PULL BACK",new(x,.25f,8.30f),.035f,Palette["Yellow"]);
        }
        Skin(markers[4],"RescueDoor",new(1,1.23f,1));
        Transform status=markers[5];
        var label=status.GetComponent<TextMesh>();
        if (label!=null)
        {
            label.characterSize=.042f/Mathf.Abs(status.localScale.x);
            label.color=Palette["Cream"];
            label.alignment=TextAlignment.Center;
        }
        Board(art,"HoseRescueStatusBoard",new(0,2.7f,6.59f),new(6.5f,1.02f,.15f),"Shadow");
        Sign(art,"HoseRescueTitle","WASH TO RESCUE",new(0,3.47f,6.5f),.10f,Palette["Cream"]);
        Sign(art,"HoseCaseLabel","FRIEND INSIDE",new(0,2.81f,11.15f),.045f,Palette["Cream"]);
        Sign(art,"TealRoleLabel","WASH / PULL",new(-2.7f,.30f,6.0f),.055f,Palette["RoleTeal"]);
        Sign(art,"YellowRoleLabel","HELP YOUR FRIEND",new(2.7f,.30f,6.0f),.045f,Palette["Yellow"]);
        PrefabUtility.SaveAsPrefabAsset(art.gameObject,Folder+"/HoseRescueScenery.prefab");
        AssetDatabase.SaveAssets();
    }

    private static Transform Require(Transform parent,string name) =>
        parent.GetComponentsInChildren<Transform>(true).SingleOrDefault(t=>t.name==name)
        ?? throw new InvalidOperationException("CoopHoseBuilder must create "+name+" before applying art.");

    private static GameObject Model(string name) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+name+".fbx")
        ?? throw new InvalidOperationException("Regenerate the HoseArt Blender model "+name+".fbx");

    private static Material MaterialFor(string name)
    {
        string path=Folder+"/HoseRescue"+name+".mat";
        Material material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null)
        {
            Shader shader=Shader.Find("GorillaTag/UberShader");
            if(shader==null) throw new InvalidOperationException("SDK UberShader is required.");
            material=new Material(shader) {name="HoseRescue"+name};
            AssetDatabase.CreateAsset(material,path);
        }
        material.SetColor("_BaseColor",Palette[name]);
        material.SetFloat("_UseVertexColor",1);
        material.EnableKeyword("_USE_VERTEX_COLOR");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static string MaterialKey(string partName) => partName[(partName.IndexOf('_')+1)..];

    private static Transform Place(string model,Transform parent,string name,Vector3 position)
    {
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(Model(model),parent);
        PrefabUtility.UnpackPrefabInstance(obj,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        obj.name=name;
        obj.transform.localPosition=position;
        foreach(var renderer in obj.GetComponentsInChildren<MeshRenderer>())
        {
            renderer.sharedMaterial=MaterialFor(MaterialKey(renderer.name));
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,StaticEditorFlags.BatchingStatic);
        }
        return obj.transform;
    }

    private static void Skin(Transform marker,string modelName,Vector3 size)
    {
        var model=Model(modelName).transform;
        var filters=model.GetComponentsInChildren<MeshFilter>();
        Vector3 scale=marker.localScale;
        var inverse=Matrix4x4.Scale(new(size.x/scale.x,size.y/scale.y,size.z/scale.z));
        var parts=filters.Select(f=>new CombineInstance {
            mesh=f.sharedMesh,transform=inverse*model.worldToLocalMatrix*f.transform.localToWorldMatrix
        }).ToArray();
        var mesh=new Mesh { name=marker.name+"Art" };
        mesh.CombineMeshes(parts,false);
        string path=Folder+"/"+marker.name+"Mesh.asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved==null) { AssetDatabase.CreateAsset(mesh,path); saved=mesh; }
        else { EditorUtility.CopySerialized(mesh,saved); EditorUtility.SetDirty(saved); Object.DestroyImmediate(mesh); }
        var filter=marker.GetComponent<MeshFilter>() ?? marker.gameObject.AddComponent<MeshFilter>();
        var renderer=marker.GetComponent<MeshRenderer>() ?? marker.gameObject.AddComponent<MeshRenderer>();
        filter.sharedMesh=saved;
        renderer.sharedMaterials=filters.Select(f=>MaterialFor(MaterialKey(f.name))).ToArray();
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        // Code owns visibility, transform, collision, and interaction state.
    }

    private static void Sign(Transform parent,string name,string text,Vector3 at,float size,Color color)
    {
        PortBuildCommon.Text(parent,name,text,at,size);
        TextMesh label=parent.Find(name).GetComponent<TextMesh>();
        label.color=color;
        label.alignment=TextAlignment.Center;
    }

    private static void Board(Transform parent,string name,Vector3 at,Vector3 size,string palette)
    {
        var board=PortBuildCommon.Cube(parent,name,at,size,MaterialFor(palette));
        Object.DestroyImmediate(board.GetComponent<Collider>());
    }
}

internal sealed class CoopHoseArtImporter:AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if(!assetPath.StartsWith(CoopHoseArt.Folder+"/",StringComparison.Ordinal) ||
           !assetPath.EndsWith(".fbx",StringComparison.Ordinal)) return;
        var importer=(ModelImporter)assetImporter;
        importer.materialImportMode=ModelImporterMaterialImportMode.None;
        importer.importCameras=false;
        importer.importLights=false;
        importer.importAnimation=false;
    }
}
