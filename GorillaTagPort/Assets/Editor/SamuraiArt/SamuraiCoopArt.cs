using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Two-player Samurai cooperative visual guidance. Gameplay markers and transforms remain code-owned.</summary>
public static class SamuraiCoopArt
{
    public const string RootName = "SamuraiCoopArt";
    public const string AssetPath = "Assets/Port/SamuraiArt";
    public const int StatusLines = 3;
    public const int StatusColumns = 36;

    public static void Apply(Transform arena)
    {
        if (arena == null || arena.name != "SamuraiPortContent")
            throw new ArgumentException("Use SamuraiPortContent.", nameof(arena));
        EnsureFolder();
        var old = arena.Find(RootName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var priorHelp = arena.Find("SamuraiHelp");
        if (priorHelp != null) Object.DestroyImmediate(priorHelp.gameObject);

        var root = new GameObject(RootName).transform;
        root.SetParent(arena, false);
        var wood = Material("SignWood", new Color(.18f,.105f,.08f));
        var gold = Material("SignGold", new Color(.78f,.47f,.20f));
        var green = Material("EntryJade", new Color(.10f,.72f,.34f));
        var cyan = Material("ReachBlue", new Color(.18f,.65f,.93f));
        var amber = Material("PowerGold", new Color(.96f,.54f,.12f));
        var textMaterial = TextMaterial();

        for (int i = 1; i <= 5; i++)
        {
            var status = arena.Find("DojoBoard_" + i + "/SamuraiStatus_" + i);
            if (status == null) throw new InvalidOperationException("Missing SamuraiStatus_" + i);
            StyleText(status.GetComponent<TextMesh>(), textMaterial, .55f);
            var backing = status.parent.Find("BoardBacking");
            if (backing == null) throw new InvalidOperationException("Missing status backing " + i);
            backing.localScale = new Vector3(6.25f,1.48f,.12f);
            backing.GetComponent<MeshRenderer>().sharedMaterial = wood;
        }

        Board(root, "SamuraiSwordGuide", new Vector3(-4.10f,1.67f,1.45f), -68,
            new Vector2(3.35f,1.23f),
            "TWO PLAYERS - ONE TEAM\nGOLD SHIELD THEN CYAN CORE\nSWAP ROLES BETWEEN WAVES", wood, gold, textMaterial, .043f);
        Board(root, "SamuraiCoopGuide", new Vector3(7.05f,1.90f,7.17f), 180,
            new Vector2(5.8f,1.50f),
            "GOLD: BREAK THE SHIELD\nCYAN: CUT THE EXPOSED CORE\nSWAP ROLES AFTER EACH WAVE", wood, gold, textMaterial, .057f);

        var help = MakeText(arena, "SamuraiHelp",
            "WAITING FOR YOUR PARTNER\nTWO PLAYERS NEED TO BE READY\nSHARED CHECKPOINT AND RETRY",
            new Vector3(-7.05f,1.90f,7.30f), Quaternion.Euler(0,180,0), .062f, textMaterial);
        StyleText(help, textMaterial, .55f);
        Backing(root, "SamuraiHelpBacking", new Vector3(-7.05f,1.90f,7.20f),
            Quaternion.Euler(0,180,0), new Vector2(6.25f,1.48f), wood, gold);

        var oldArrows=arena.Find("SamuraiEntryArrows");
        if(oldArrows!=null) oldArrows.GetComponent<MeshRenderer>().enabled=false;
        for(int slot=1;slot<=2;slot++)
        {
            float x=slot==1?-1.7f:1.7f;
            var color=slot==1?amber:cyan;
            Ellipse(root,"ReadyCircle_"+slot,new Vector3(x,.029f,4),color);
            MakeText(root,"SamuraiCoopReadyLabel_"+slot,"PLAYER "+slot+"\nREADY",
                new Vector3(x,.051f,3.82f),Quaternion.Euler(90,0,0),.031f,textMaterial);
        }
        // Runtime controls these single-renderer, zero-centred, active state objects.
        for(int i=1;i<=3;i++)
        {
            StateVisual(arena,"SamuraiCoopShield_"+i,"CoopShield");
            StateVisual(arena,"SamuraiCoopCore_"+i,"CoopCore");
        }
        // Permanent backings sit behind the code-owned moving labels at z7.52.
        Box(root, "PowerLabelBacking", new Vector3(-3.7f,1.4f,7.43f), new Vector3(3.06f,.63f,.08f), wood);
        Box(root, "ReachLabelBacking", new Vector3(3.7f,1.4f,7.43f), new Vector3(3.06f,.63f,.08f), wood);
        Box(root, "PowerLabelAccent", new Vector3(-3.7f,1.10f,7.49f), new Vector3(3.06f,.045f,.02f), amber);
        Box(root, "ReachLabelAccent", new Vector3(3.7f,1.10f,7.49f), new Vector3(3.06f,.045f,.02f), cyan);
        foreach (string key in new[] { "Power", "Reach" })
        {
            var label = arena.Find("Samurai" + key + "Label");
            if (label == null) throw new InvalidOperationException("Missing upgrade label " + key);
            StyleText(label.GetComponent<TextMesh>(), textMaterial, .72f);
        }
        AssetDatabase.SaveAssets();
    }

    private static void Ellipse(Transform parent,string name,Vector3 position,Material material)
    {
        const int count=48;
        var vertices=new Vector3[count*2];
        var triangles=new int[count*6];
        for(int i=0;i<count;i++)
        {
            float angle=2*Mathf.PI*i/count;
            vertices[i*2]=new Vector3(Mathf.Cos(angle)*1.24f,0,Mathf.Sin(angle)*1.49f);
            vertices[i*2+1]=new Vector3(Mathf.Cos(angle)*1.15f,0,Mathf.Sin(angle)*1.40f);
            int next=(i+1)%count;
            int t=i*6;
            triangles[t]=i*2; triangles[t+1]=next*2+1; triangles[t+2]=next*2;
            triangles[t+3]=i*2; triangles[t+4]=i*2+1; triangles[t+5]=next*2+1;
        }
        string path=AssetPath+"/ReadyRing.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh==null)
        {
            mesh=new Mesh {name="SamuraiReadyRing"};
            AssetDatabase.CreateAsset(mesh,path);
        }
        mesh.Clear();
        mesh.vertices=vertices;
        mesh.triangles=triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=position;
        obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        obj.GetComponent<MeshRenderer>().sharedMaterial=material;
    }
    private static void StateVisual(Transform parent,string name,string model)
    {
        var marker=parent.Find(name);
        if(marker==null)
        {
            marker=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)).transform;
            marker.SetParent(parent,false);
            marker.localPosition=new Vector3(0,-30,0);
        }
        var filter=marker.GetComponent<MeshFilter>();
        var renderer=marker.GetComponent<MeshRenderer>();
        if(filter==null || renderer==null)
            throw new InvalidOperationException("State marker needs MeshFilter/Renderer: "+name);
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(AssetPath+"/"+model+".fbx");
        if(source==null) throw new InvalidOperationException("Run Tools/SamuraiArt/build_coop_markers.py first.");
        var imported=source.GetComponentInChildren<MeshFilter>().sharedMesh;
        filter.sharedMesh=imported;
        renderer.sharedMaterial=Material(model,new Color(1,1,1));
        renderer.sharedMaterial.SetFloat("_UseVertexColor",1);
        renderer.sharedMaterial.EnableKeyword("_USE_VERTEX_COLOR");
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.enabled=false;
        marker.gameObject.SetActive(true);
    }
    private static void Board(Transform parent, string name, Vector3 position, float yaw, Vector2 size,
        string text, Material wood, Material trim, Material textMaterial, float scale)
    {
        var rotation = Quaternion.Euler(0,yaw,0);
        Backing(parent,name + "Backing",position,rotation,size,wood,trim);
        MakeText(parent,name,text,position + rotation * new Vector3(0,0,-.076f),
            rotation,scale,textMaterial);
    }

    private static void Backing(Transform parent, string name, Vector3 position, Quaternion rotation,
        Vector2 size, Material wood, Material trim)
    {
        var mount = new GameObject(name).transform;
        mount.SetParent(parent,false);
        mount.SetLocalPositionAndRotation(position,rotation);
        Box(mount,"Wood",Vector3.zero,new Vector3(size.x,size.y,.12f),wood);
        for (int side=-1; side<=1; side+=2)
            Box(mount,"Border",new Vector3(0,side*(size.y*.5f-.045f),-.065f),
                new Vector3(size.x,.055f,.025f),trim);
    }

    private static TextMesh MakeText(Transform parent, string name, string text, Vector3 position,
        Quaternion rotation, float scale, Material material)
    {
        var obj = new GameObject(name,typeof(TextMesh));
        obj.transform.SetParent(parent,false);
        obj.transform.SetLocalPositionAndRotation(position,rotation);
        obj.transform.localScale=Vector3.one*scale;
        var mesh=obj.GetComponent<TextMesh>();
        mesh.text=text;
        mesh.fontSize=48;
        StyleText(mesh,material,1);
        return mesh;
    }

    private static void StyleText(TextMesh text, Material material, float characterSize)
    {
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize=48;
        text.characterSize=characterSize;
        text.anchor=TextAnchor.MiddleCenter;
        text.alignment=TextAlignment.Center;
        text.color=new Color(1,.94f,.80f);
        text.richText=false;
        text.GetComponent<MeshRenderer>().sharedMaterial=material;
    }

    private static void Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name=name;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=position;
        obj.transform.localScale=scale;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        var renderer=obj.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(AssetPath)) AssetDatabase.CreateFolder("Assets/Port","SamuraiArt");
    }

    private static Material Material(string name, Color color)
    {
        string path=AssetPath+"/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null)
        {
            var shader=Shader.Find("GorillaTag/UberShader");
            if(shader==null) throw new InvalidOperationException("Missing SDK UberShader.");
            material=new Material(shader){name="Samurai"+name};
            AssetDatabase.CreateAsset(material,path);
        }
        material.SetColor("_BaseColor",color);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material TextMaterial()
    {
        string path=AssetPath+"/GuidanceText.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if(material==null)
        {
            var shader=Shader.Find("GUI/Depth Text Shader");
            if(shader==null) throw new InvalidOperationException("Missing SDK depth text shader.");
            material=new Material(shader){name="SamuraiGuidanceText"};
            AssetDatabase.CreateAsset(material,path);
        }
        string characters="";
        for(int code=32;code<=126;code++) characters+=(char)code;
        font.RequestCharactersInTexture(characters,48,FontStyle.Normal);
        material.mainTexture=font.material.mainTexture;
        EditorUtility.SetDirty(material);
        return material;
    }
}
