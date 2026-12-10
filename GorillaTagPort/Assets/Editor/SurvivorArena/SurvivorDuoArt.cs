using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Map-owned art for the two-player defender/striker Survivor game.</summary>
public static class SurvivorDuoArt
{
    public const string Version = "2.0.0-coop-qa";
    public const string Folder = "Assets/Port/SurvivorArena/DuoArt/";

    public static void Apply(Transform content)
    {
        SurvivorArenaArt.Apply(content);
        var previous = content.Find("SurvivorDuoGuides");
        if (previous != null) Object.DestroyImmediate(previous.gameObject);
        var art = new GameObject("SurvivorDuoGuides").transform;
        art.SetParent(content,false);
        Material paper = Material("Board",new Color(.065f,.105f,.09f));
        Material timber = Material("Frame",new Color(.48f,.31f,.18f));
        Material guard = Material("Guard",new Color(.20f,.87f,.58f));
        Material striker = Material("Strike",new Color(1f,.65f,.22f));

        Board(art,"DuoDefenderTutorial",new Vector3(-3.45f,1.65f,5.8f),24,
            "GUARD: STAND IN GREEN CIRCLE\nRAISE BOTH HANDS, KEEP THEM APART\nPARTNER STRIKES THE GOLD ENEMY",
            new Vector2(3.9f,1.23f),.030f,paper,guard);
        Board(art,"DuoStrikerTutorial",new Vector3(3.45f,1.65f,5.8f),-24,
            "STRIKER: WAIT FOR GOLD ENEMY\nMOVE CLOSE, SWING YOUR RIGHT HAND\nROLES SWAP AFTER EACH WAVE",
            new Vector2(3.9f,1.23f),.030f,paper,striker);
        Board(art,"DuoRescueTutorial",new Vector3(-7,1.65f,10),-90,
            "RESCUE: GO TO THE GREEN CROSS\nWITHIN 2M, HOLD HANDS TOGETHER\nHOLD FOR 1.5 SECONDS TO REVIVE",
            new Vector2(3.9f,1.23f),.030f,paper,guard);
        Board(art,"DuoWaveTutorial",new Vector3(7,1.65f,10),90,
            "PARTNER LEFT OR TRACKING LOST?\nWAIT, THEN BOTH RETURN TO ENTRY\nRESUME FROM THIS WAVE CHECKPOINT",
            new Vector2(3.9f,1.23f),.030f,paper,striker);

        var entry = content.Find("EntryInstruction").GetComponent<TextMesh>();
        entry.text="TWO PLAYERS REQUIRED\nBOTH STAND IN GREEN ENTRY FOR 1S";
        entry.transform.localPosition=new Vector3(0,2.65f,5.2f);
        Format(entry,.034f,0);
        Backing(entry.transform,"DuoEntryBacking",new Vector2(4f,.90f),paper,timber);

        // This is a single local HUD. Luau supplies the local role and shared state.
        var status=content.Find("SurvivorStatus").GetComponent<TextMesh>();
        status.transform.localPosition=new Vector3(0,2.55f,1.1f);
        Format(status,.030f,180);
        status.text="WAITING FOR PARTNER\nTWO PLAYERS REQUIRED\nPRACTICE UNTIL PARTNER ARRIVES";
        Backing(status.transform,"DuoStatusBacking",new Vector2(5.6f,1.25f),paper,timber);
        GuardCircle(art,guard);
        foreach(float x in new[]{-2.95f,2.95f})
            Cube(art,"EntrySide",new Vector3(x,.026f,4),new Vector3(.08f,.014f,3.92f),guard);
        foreach(float z in new[]{2.04f,5.96f})
            Cube(art,"EntryEnd",new Vector3(0,.026f,z),new Vector3(5.9f,.014f,.08f),guard);
        var panelLabel=content.Find("HandPanelLabel").GetComponent<TextMesh>();
        Format(panelLabel,.0185f,180);
        panelLabel.text="BOTH SWIPE\nNEXT WAVE";
        content.Find("HandPanel").GetComponent<MeshRenderer>().sharedMaterial=striker;
        CreateRescueMarker(content,"SurvivorRescue_1",guard);
        CreateRescueMarker(content,"SurvivorRescue_2",guard);
        AssetDatabase.SaveAssets();
    }

    private static void GuardCircle(Transform parent,Material material)
    {
        const int count=64;
        var vertices=new Vector3[count*4];
        var triangles=new int[count*6];
        for(int i=0;i<count;i++)
        {
            float a=i*Mathf.PI*2/count,b=(i+1)*Mathf.PI*2/count;
            vertices[i*4]=new Vector3(Mathf.Cos(a)*1.70f,.026f,Mathf.Sin(a)*1.70f);
            vertices[i*4+1]=new Vector3(Mathf.Cos(a)*1.8f,.026f,Mathf.Sin(a)*1.8f);
            vertices[i*4+2]=new Vector3(Mathf.Cos(b)*1.8f,.026f,Mathf.Sin(b)*1.8f);
            vertices[i*4+3]=new Vector3(Mathf.Cos(b)*1.70f,.026f,Mathf.Sin(b)*1.70f);
            int offset=i*4,index=i*6;
            triangles[index]=offset; triangles[index+1]=offset+2; triangles[index+2]=offset+1;
            triangles[index+3]=offset; triangles[index+4]=offset+3; triangles[index+5]=offset+2;
        }
        var mesh=new Mesh{name="SurvivorDuoGuardRing",vertices=vertices,triangles=triangles};
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var ring=new GameObject("GuardRadius1_8",typeof(MeshFilter),typeof(MeshRenderer));
        ring.transform.SetParent(parent,false);
        ring.transform.localPosition=new Vector3(-3,0,10);
        ring.GetComponent<MeshFilter>().sharedMesh=SaveMesh(mesh,"GuardRing");
        ring.GetComponent<MeshRenderer>().sharedMaterial=material;
        Board(parent,"DuoGuardLocation",new Vector3(-3,1.65f,13.3f),0,
            "GUARD CIRCLE\nHANDS UP AND APART\nEXPOSE NEARBY ENEMIES",
            new Vector2(3.2f,1.12f),.028f,Material("Board",new Color(.065f,.105f,.09f)),material);
    }

    private static void CreateRescueMarker(Transform content,string name,Material material)
    {
        var existing=content.Find(name);
        var marker=existing!=null ? existing.gameObject : new GameObject(name);
        if(existing==null)
        {
            marker.transform.SetParent(content,false);
            marker.transform.localPosition=new Vector3(0,-20,0);
        }
        var parts=new GameObject("TemporaryCross");
        Cube(parts.transform,"CrossHorizontal",Vector3.zero,new Vector3(.6f,.16f,.14f),material);
        Cube(parts.transform,"CrossVertical",Vector3.zero,new Vector3(.16f,.6f,.14f),material);
        for(int i=0;i<32;i++)
        {
            float angle=i*Mathf.PI*2/32;
            var segment=GameObject.CreatePrimitive(PrimitiveType.Cube);
            segment.name="RescueRing";
            segment.transform.SetParent(parts.transform,false);
            segment.transform.localPosition=new Vector3(Mathf.Cos(angle)*.44f,Mathf.Sin(angle)*.44f,0);
            segment.transform.localScale=new Vector3(.09f,.035f,.10f);
            segment.transform.localRotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg+90);
            Object.DestroyImmediate(segment.GetComponent<Collider>());
        }
        var filters=parts.GetComponentsInChildren<MeshFilter>();
        // Perpendicular faces keep the rescue cue readable from either player's approach.
        var combine=new CombineInstance[filters.Length*2];
        for(int i=0;i<filters.Length;i++)
        {
            combine[i]=new CombineInstance{mesh=filters[i].sharedMesh,transform=filters[i].transform.localToWorldMatrix};
            combine[i+filters.Length]=new CombineInstance{mesh=filters[i].sharedMesh,
                transform=Matrix4x4.Rotate(Quaternion.Euler(0,90,0))*filters[i].transform.localToWorldMatrix};
        }
        var mesh=new Mesh{name="SurvivorDuoRescueCross"};
        mesh.CombineMeshes(combine);
        var filter=marker.GetComponent<MeshFilter>();
        if(filter==null) filter=marker.AddComponent<MeshFilter>();
        var renderer=marker.GetComponent<MeshRenderer>();
        if(renderer==null) renderer=marker.AddComponent<MeshRenderer>();
        filter.sharedMesh=SaveMesh(mesh,"RescueCross");
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        Object.DestroyImmediate(parts);
    }

    private static Mesh SaveMesh(Mesh mesh,string name)
    {
        string path=Folder+name+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,existing);
        Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    private static void Format(TextMesh label,float scale,float yaw)
    {
        label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.font.RequestCharactersInTexture("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 -:/.?+|",48);
        const string fontPath=Folder+"DepthFont.mat";
        var fontMaterial=AssetDatabase.LoadAssetAtPath<Material>(fontPath);
        if(fontMaterial==null)
        {
            fontMaterial=new Material(Shader.Find("GUI/Depth Text Shader")){name="SurvivorDuoDepthFont"};
            AssetDatabase.CreateAsset(fontMaterial,fontPath);
        }
        fontMaterial.mainTexture=label.font.material.mainTexture;
        label.GetComponent<MeshRenderer>().sharedMaterial=fontMaterial;
        EditorUtility.SetDirty(fontMaterial);
        label.fontSize=48;
        label.characterSize=1;
        label.anchor=TextAnchor.MiddleCenter;
        label.alignment=TextAlignment.Center;
        label.lineSpacing=1;
        label.color=new Color(.92f,.97f,.85f);
        label.transform.localScale=Vector3.one*scale;
        label.transform.localRotation=Quaternion.Euler(0,yaw,0);
    }

    private static void Board(Transform parent,string name,Vector3 position,float yaw,
        string text,Vector2 size,float scale,Material paper,Material edge)
    {
        var obj=new GameObject(name,typeof(TextMesh));
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=position;
        var label=obj.GetComponent<TextMesh>();
        Format(label,scale,yaw);
        label.text=text;
        Backing(obj.transform,"Backing",size,paper,edge);
    }

    private static void Backing(Transform label,string name,Vector2 size,Material paper,Material edge)
    {
        var previous=label.Find(name);
        if(previous!=null) Object.DestroyImmediate(previous.gameObject);
        var root=new GameObject(name).transform;
        root.SetParent(label,false);
        root.localScale=Vector3.one/label.localScale.x;
        Cube(root,"Panel",new Vector3(0,0,.07f),new Vector3(size.x,size.y,.10f),paper);
        Cube(root,"TopRail",new Vector3(0,size.y/2+.025f,.07f),new Vector3(size.x+.08f,.05f,.12f),edge);
        Cube(root,"BottomRail",new Vector3(0,-size.y/2-.025f,.07f),new Vector3(size.x+.08f,.05f,.12f),edge);
    }

    internal static void Cube(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name=name;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=position;
        obj.transform.localScale=scale;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        var renderer=obj.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
    }

    private static Material Material(string name,Color color)
    {
        if(!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
            AssetDatabase.CreateFolder("Assets/Port/SurvivorArena","DuoArt");
        string path=Folder+name+".mat";
        var result=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(result==null)
        {
            result=new Material(Shader.Find("GorillaTag/UberShader")){name="SurvivorDuo"+name};
            AssetDatabase.CreateAsset(result,path);
        }
        result.SetColor("_BaseColor",color);
        EditorUtility.SetDirty(result);
        return result;
    }
}

