using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Independent two-player Magnetic Run presentation for code-owned MC_ markers.</summary>
public static class MagneticCoopArt
{
    public const string Folder = "Assets/Port/MagneticRun/DuoArt";
    public const string RootName = "MC_Art";

    public static void Apply(Transform content)
    {
        string signature=ColliderSignature(content);
        var markers = content.GetComponentsInChildren<Transform>(true).Where(item =>
            Indexed(item.name,"MC_Bridge_") || Indexed(item.name,"MC_Near_") ||
            Indexed(item.name,"MC_Far_") || Indexed(item.name,"MC_Retry_")).ToArray();
        var bridges = markers.Where(item => Indexed(item.name,"MC_Bridge_")).ToArray();
        if (bridges.Length!=3)
            throw new InvalidOperationException("Build the three Magnetic cooperative sections before applying art.");
        var palette = Materials();
        var previous = content.Find(RootName);
        if (previous)
            UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var root = new GameObject(RootName).transform;
        root.SetParent(content,false);
        Model(root,"DuoLobbyFrame","MC_EntryFrameArt",palette);
        Model(root,"DuoLobbyFrame","MC_ExitFrameArt",palette).localPosition=new Vector3(0,0,68);
        foreach(var bridge in bridges)
        {
            SkinBridge(bridge,palette);
            var frame=Model(root,"DuoBayFrame",bridge.name+"_Frame",palette);
            float sectionBase=content.InverseTransformPoint(bridge.position).z-8;
            frame.localPosition=new Vector3(0,0,sectionBase);
            string index=bridge.name.Substring("MC_Bridge_".Length);
            AddText(root,"MC_FarStatus_"+index,content.Find("MC_Status_"+index).GetComponent<TextMesh>().text,
                new Vector3(-1.8f,2.8f,sectionBase+14),.030f,Color.white);
            root.Find("MC_FarStatus_"+index).localRotation=Quaternion.Euler(0,180,0);
        }
        foreach(var marker in markers)
        {
            if (Indexed(marker.name,"MC_Near_"))
                Station(marker,palette,"Teal","HOLD TEAL");
            else if (Indexed(marker.name,"MC_Far_"))
                Station(marker,palette,"Yellow","HOLD YELLOW");
            else if (Indexed(marker.name,"MC_Retry_"))
                Station(marker,palette,"Orange","RETRY CHECKPOINT");
        }
        foreach(var marker in content.GetComponentsInChildren<Transform>(true).Where(item=>
            Indexed(item.name,"MC_Ready_") || Indexed(item.name,"MC_Replay_")).ToArray())
            Footprint(root,marker,palette);
        foreach(var label in content.GetComponentsInChildren<TextMesh>())
        {
            bool common=label.name=="MC_Status";
            bool role=Indexed(label.name,"MC_Role_");
            bool ready=Indexed(label.name,"MC_ReadyLabel_") || Indexed(label.name,"MC_ReplayLabel_");
            bool status=Indexed(label.name,"MC_Status_") || Indexed(label.name,"MC_FarStatus_");
            if (Indexed(label.name,"MC_RetryLabel_"))
                label.GetComponent<MeshRenderer>().enabled=false;
            if (!common && !role && !ready && !status)
                continue;
            if (Indexed(label.name,"MC_ReplayLabel_"))
                label.text="STEP OUT, THEN BOTH RE-ENTER\nTHE GREEN REPLAY CIRCLES";
            Style(label,common ? .024f : role ? .022f : ready ? .025f : .030f);
            var board=Model(root,"DuoStatusBoard",label.name+"_Backdrop",palette);
            board.position=label.transform.position+label.transform.forward*.11f;
            board.rotation=label.transform.rotation;
            board.localScale=new Vector3(common ? .78f : role ? .48f : ready ? .42f : 1,
                ready ? .64f : role ? .9f : 1,1);
        }
        if (signature!=ColliderSignature(content))
            throw new InvalidOperationException("Magnetic cooperative art changed gameplay collider geometry.");
        Debug.Log("[MagneticCoopArt] Applied independent two-player visuals. Collider and marker signatures preserved.");
    }

    private static bool Indexed(string name,string prefix)=>
        name.StartsWith(prefix,StringComparison.Ordinal) && int.TryParse(name.Substring(prefix.Length),out _);

    private static void Footprint(Transform parent,Transform marker,Dictionary<string,Material> palette)
    {
        if (marker.TryGetComponent<MeshRenderer>(out var original))
            original.enabled=false;
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Models/DuoFloorRing.fbx");
        var filter=source.GetComponentInChildren<MeshFilter>();
        var ring=new GameObject(marker.name+"_FootRing",typeof(MeshFilter),typeof(MeshRenderer));
        ring.transform.SetParent(parent,false);
        ring.transform.position=new Vector3(marker.position.x,parent.position.y+.06f,marker.position.z);
        ring.transform.rotation=Quaternion.Euler(90,0,0)*filter.transform.rotation;
        ring.transform.localScale=new Vector3(2.8f,2.8f,.35f);
        ring.GetComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
        ring.GetComponent<MeshRenderer>().sharedMaterial=palette[marker.name.StartsWith("MC_Replay",StringComparison.Ordinal)
            ? "Green" : marker.name.EndsWith("_1",StringComparison.Ordinal) ? "Teal" : "Yellow"];
    }

    private static void Station(Transform marker,Dictionary<string,Material> palette,string role,string hint)
    {
        string visualName=marker.name+"_Art";
        var previous=marker.Find(visualName);
        if (previous)
            UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var visual=Model(marker,"DuoHandStation",visualName,palette);
        if (marker.TryGetComponent<MeshRenderer>(out var renderer))
            renderer.enabled=false;
        foreach(var child in marker.GetComponentsInChildren<MeshRenderer>())
            if (child.transform!=marker && !child.transform.IsChildOf(visual))
                child.enabled=false;
        AddText(visual,marker.name+"_Hint",hint,new Vector3(0,.69f,.13f),.031f,palette[role].GetColor("_BaseColor"));
        AddText(visual,marker.name+"_HintBack",hint,new Vector3(0,.69f,.29f),.031f,palette[role].GetColor("_BaseColor"));
        visual.Find(marker.name+"_HintBack").localRotation=Quaternion.Euler(0,180,0);
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Models/DuoStateHalo.fbx");
        var mesh=source.GetComponentInChildren<MeshFilter>();
        foreach(var state in new[] {"Idle","Held","Latched","Paused"})
        {
            var halo=new GameObject(marker.name+"_"+state,typeof(MeshFilter),typeof(MeshRenderer));
            halo.transform.SetParent(visual,false);
            halo.transform.localPosition=new Vector3(0,0,-.065f);
            halo.transform.localRotation=mesh.transform.localRotation;
            halo.transform.localScale=mesh.transform.localScale;
            halo.GetComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
            var stateRenderer=halo.GetComponent<MeshRenderer>();
            stateRenderer.sharedMaterial=palette[state=="Held" ? role : state=="Latched" ? "Green" : state=="Paused" ? "Orange" : "Cream"];
            stateRenderer.enabled=state=="Idle";
            stateRenderer.shadowCastingMode=ShadowCastingMode.Off;
        }
    }

    private static string ColliderSignature(Transform content)=>string.Join("\n",
        content.GetComponentsInChildren<BoxCollider>(true).OrderBy(box=>box.name).Select(box=>
            $"{box.name}|{box.transform.localPosition:F4}|{box.transform.localRotation:F4}|{box.transform.localScale:F4}|{box.center:F4}|{box.size:F4}|{box.isTrigger}|{box.enabled}"));

    private static void SkinBridge(Transform marker,Dictionary<string,Material> palette)
    {
        var collider=marker.GetComponent<BoxCollider>();
        if (!collider)
            throw new InvalidOperationException("Missing cooperative bridge collision box "+marker.name);
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Models/DuoBridgeDeck.fbx");
        var combine=new List<CombineInstance>();
        var materials=new List<Material>();
        Vector3 scale=new(collider.size.x/2.6f,collider.size.y/.30f,collider.size.z/6);
        Vector3 offset=collider.center+new Vector3(0,collider.size.y/2,0);
        foreach(var filter in source.GetComponentsInChildren<MeshFilter>())
        {
            combine.Add(new CombineInstance {
                mesh=filter.sharedMesh,
                transform=Matrix4x4.TRS(offset,Quaternion.identity,scale)*
                    source.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix
            });
            materials.Add(palette[Swatch(filter.name)]);
        }
        var mesh=new Mesh {name=marker.name+"_DuoMesh"};
        mesh.CombineMeshes(combine.ToArray(),false,true);
        Directory.CreateDirectory(Folder+"/Meshes");
        string path=Folder+"/Meshes/"+mesh.name+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing)
        {
            EditorUtility.CopySerialized(mesh,existing);
            UnityEngine.Object.DestroyImmediate(mesh);
        }
        else
        {
            AssetDatabase.CreateAsset(mesh,path);
            existing=mesh;
        }
        var filterComponent=marker.GetComponent<MeshFilter>() ?? marker.gameObject.AddComponent<MeshFilter>();
        var renderer=marker.GetComponent<MeshRenderer>() ?? marker.gameObject.AddComponent<MeshRenderer>();
        filterComponent.sharedMesh=existing;
        renderer.sharedMaterials=materials.ToArray();
        renderer.shadowCastingMode=ShadowCastingMode.Off;
    }

    private static Transform Model(Transform parent,string filename,string name,Dictionary<string,Material> palette)
    {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Models/"+filename+".fbx");
        if (!asset)
            throw new InvalidOperationException("Generate Magnetic duo model "+filename);
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
        instance.name=name;
        foreach(var renderer in instance.GetComponentsInChildren<MeshRenderer>())
        {
            renderer.sharedMaterial=palette[Swatch(renderer.name)];
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }
        return instance.transform;
    }

    private static string Swatch(string name)=>name.Substring(name.LastIndexOf("__",StringComparison.Ordinal)+2);

    private static void AddText(Transform parent,string name,string text,Vector3 position,float scale,Color color)
    {
        var label=new GameObject(name,typeof(TextMesh));
        label.transform.SetParent(parent,false);
        label.transform.localPosition=position;
        label.transform.localScale=Vector3.one*scale;
        var mesh=label.GetComponent<TextMesh>();
        mesh.text=text;
        Style(mesh,scale);
        mesh.color=color;
    }

    private static void Style(TextMesh text,float worldSize)
    {
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize=48;
        text.characterSize=worldSize/text.transform.lossyScale.x;
        text.anchor=TextAnchor.MiddleCenter;
        text.alignment=TextAlignment.Center;
        text.lineSpacing=1.12f;
        text.GetComponent<MeshRenderer>().sharedMaterial=TextMaterial(text.font);
    }

    private static Material TextMaterial(Font font)
    {
        string path=Folder+"/Materials/DuoDepthText.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            var shader=Shader.Find("GUI/Depth Text Shader");
            if (!shader)
                throw new InvalidOperationException("The official SDK depth text shader is required.");
            material=new Material(shader) {name="MagneticCoopDepthText"};
            AssetDatabase.CreateAsset(material,path);
        }
        string ascii=new string(Enumerable.Range(32,95).Select(value=>(char)value).ToArray());
        font.RequestCharactersInTexture(ascii,48,FontStyle.Normal);
        material.mainTexture=font.material.mainTexture;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Dictionary<string,Material> Materials()
    {
        Directory.CreateDirectory(Folder+"/Materials");
        var palette=JsonUtility.FromJson<Palette>(File.ReadAllText(Folder+"/Palette.json"));
        var result=new Dictionary<string,Material>();
        foreach(var item in palette.entries)
        {
            string path=Folder+"/Materials/"+item.name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material=new Material(Shader.Find("GorillaTag/UberShader"));
                AssetDatabase.CreateAsset(material,path);
            }
            ColorUtility.TryParseHtmlString(item.hex,out var color);
            material.SetColor("_BaseColor",color);
            material.EnableKeyword("_USE_VERTEX_COLOR");
            material.SetFloat("_UseVertexColor",1);
            EditorUtility.SetDirty(material);
            result.Add(item.name,material);
        }
        return result;
    }

    [Serializable] private sealed class Palette {public SwatchEntry[] entries;}
    [Serializable] private sealed class SwatchEntry {public string name;public string hex;}
}

internal sealed class MagneticDuoModelImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(MagneticCoopArt.Folder+"/Models/",StringComparison.Ordinal))
            return;
        var importer=(ModelImporter)assetImporter;
        importer.materialImportMode=ModelImporterMaterialImportMode.None;
        importer.importCameras=false;
        importer.importLights=false;
        importer.importAnimation=false;
        importer.addCollider=false;
        importer.isReadable=true;
    }
}
