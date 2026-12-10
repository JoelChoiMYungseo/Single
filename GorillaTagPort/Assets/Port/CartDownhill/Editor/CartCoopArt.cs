using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Cart 2.0.0-coop-qa presentation. The cooperative builder owns every contact transform.</summary>
public static class CartCoopArt
{
    public const string Version = "2.0.0-coop-qa";
    private const string Folder = "Assets/Port/CartDownhill";
    private const string VisualRoot = "CartCoopGuidance";
    private static readonly Color Dark = new Color32(26, 35, 48, 255);
    private static readonly Color Cream = new Color32(255, 237, 205, 255);
    private static readonly Color Gold = new Color32(255, 187, 76, 255);
    private static readonly Color Cyan = new Color32(94, 232, 240, 255);
    private static readonly Color Green = new Color32(100, 239, 151, 255);

    public static void Apply(Transform content)
    {
        var old = content.Find(VisualRoot);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject(VisualRoot).transform;
        root.SetParent(content, false);
        var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        string ascii="";
        for(int c=32;c<=126;c++)ascii+=(char)c;
        font.RequestCharactersInTexture(ascii,64,FontStyle.Normal);
        var face = Material("CoopFaceColors", Color.white, true);
        var dark = Material("CoopSignDark", Dark);
        var gold = Material("CoopRunnerGold", Gold);
        var cyan = Material("CoopOpenerCyan", Cyan);

        foreach (var name in new[] { "CartStatus", "CartTopTutorial", "EntryInstruction", "HandPanel",
                     "HandPanelLabel", "CartSoloGuidance" })
        {
            var legacy = content.Find(name);
            if (legacy != null)
                foreach (var renderer in legacy.GetComponentsInChildren<Renderer>())
                    renderer.enabled = false;
        }
        // Cover only the fixed solo/race fascia on the reused Blender workshop.
        Sign(root, "CoopWorkshopFascia", "CARGO DRIVER + ROUTE OPENER",
            new Vector3(0,11.86f,10.49f), Quaternion.identity, 6.78f,.47f,dark,gold);
        Sign(root, "CoopEntryAction", "FOLLOW GREEN ARROWS TO JOIN",
            new Vector3(0,1.66f,3.96f), Quaternion.identity, 3.88f,.34f,dark,cyan);
        Sign(root, "CoopRetryGuide", "DRIVER: CARGO / PARTNER: OPEN\nSWAP AT EACH CHECKPOINT\nFALL OR TIMEOUT: SHARED RESET",
            new Vector3(0,.90f,4.43f), Quaternion.identity,3.9f,.68f,dark,cyan);

        var status=Require(content,"CartCoopStatus").GetComponent<TextMesh>();
        status.transform.localPosition=new Vector3(0,2.45f,4.70f);
        status.transform.localRotation=Quaternion.identity;
        ConfigureStatus(status,4.5f,1.0f,dark,gold);
        for (int slot=1;slot<=2;slot++)
        {
            ConfigureStatus(Require(content,"CartCoopRole_"+slot).GetComponent<TextMesh>(),3.25f,1.0f,dark,gold);
            DecoratePanel(Require(content,"CartCoopReady_"+slot), "CoopReadyPanel", Gold, face);
            DecoratePanel(Require(content,"CartCoopReplay_"+slot), "CoopReplayPanel", Green, face);
        }
        for (int stage=1;stage<=3;stage++)
        {
            var panel=Require(content,"CartCoopSwitch_"+stage);
            DecoratePanel(panel,"CoopRouteSwitch",Cyan,face);
            var barrier=Require(content,"CartCoopBarrier_"+stage);
            barrier.GetComponent<MeshFilter>().sharedMesh=FramedMesh("CoopBarrier",Gold,true);
            barrier.GetComponent<MeshRenderer>().sharedMaterial=face;
            float z=20+(stage-1)*20;
            float y=BodyHeight(z);
            Sign(root,"RouteStation"+stage,"ROUTE OPENER\nSWIPE THE FRONT SWITCH\nPARTNER: CARRY CARGO THROUGH",
                new Vector3(5.2f,y+1.55f,z+1), Quaternion.identity,
                2.2f,.68f,dark,cyan);
            Sign(root,"RunnerStation"+stage,"CARGO DRIVER\nWAIT FOR YOUR PARTNER TO OPEN\nTHEN PASS GATE 0"+stage,
                new Vector3(-4.15f,y+.85f,z-5),Quaternion.Euler(0,-35,0),
                2.7f,.91f,dark,gold);
            // Paint follows the code-owned walkway and never adds a collision surface.
            for (int step=0;step<4;step++)
            {
                float at=z-8.5f+step*1.05f;
                Visual(root,"RouteStripe"+stage+"_"+step,
                    new Vector3(5.2f,TrackHeight(at)+.025f,at),new Vector3(.7f,.025f,.11f),cyan,
                    Quaternion.Euler(7.5f,0,0));
            }
        }
        var cargo=Require(content,"CartCoopCargo");
        cargo.GetComponent<MeshFilter>().sharedMesh=CargoMesh();
        cargo.GetComponent<MeshRenderer>().sharedMaterial=face;
        foreach (var text in content.GetComponentsInChildren<TextMesh>())
        {
            if (text.name.StartsWith("CartCoop") && !text.name.EndsWith("Status") &&
                !text.name.StartsWith("CartCoopRole"))
                Fit(text,.57f,.34f,"SWIPE BOTH\nTO CONTINUE",text.text);
        }
    }

    private static Transform Require(Transform root,string name)
    {
        var found=root.Find(name);
        if (found==null) throw new InvalidOperationException("CartCoopArt requires code-owned "+name);
        return found;
    }

    private static void ConfigureStatus(TextMesh label,float width,float height,Material dark,Material trim)
    {
        string sample=new string('W',36);
        Fit(label,width-.28f,height-.22f,sample+"\n"+sample+"\n"+sample,label.text);
        var old=label.transform.Find("CartCoopArtBackdrop");
        if(old!=null) Object.DestroyImmediate(old.gameObject);
        var backdrop=new GameObject("CartCoopArtBackdrop").transform;
        backdrop.SetParent(label.transform,false);
        float scale=label.transform.localScale.x;
        backdrop.localScale=Vector3.one/scale;
        Visual(backdrop,"Panel",new Vector3(0,0,.075f),new Vector3(width,height,.08f),dark,Quaternion.identity);
        Visual(backdrop,"RoleTrim",new Vector3(0,height*.5f,.015f),new Vector3(width,.035f,.025f),trim,Quaternion.identity);
    }

    private static void DecoratePanel(Transform panel,string meshName,Color accent,Material face)
    {
        panel.GetComponent<MeshFilter>().sharedMesh=FramedMesh(meshName,accent,false);
        panel.GetComponent<MeshRenderer>().sharedMaterial=face;
    }

    private static Mesh FramedMesh(string name,Color accent,bool barrier)
    {
        var boxes=new List<BoxPart> { new BoxPart(Vector3.zero,Vector3.one,Dark) };
        for(int side=-1;side<=1;side+=2)
        {
            boxes.Add(new BoxPart(new Vector3(side*.45f,0,-.53f),new Vector3(.085f,.98f,.13f),accent));
            boxes.Add(new BoxPart(new Vector3(0,side*.45f,-.53f),new Vector3(.98f,.085f,.13f),accent));
        }
        if(barrier)
        {
            for(int i=-2;i<=2;i++)
                boxes.Add(new BoxPart(new Vector3(i*.18f,0,-.54f),new Vector3(.055f,.78f,.12f),accent));
        }
        return SaveMesh(name,boxes);
    }

    private static Mesh CargoMesh()
    {
        var boxes=new List<BoxPart> {
            new BoxPart(Vector3.zero,new Vector3(.96f,.78f,.96f),new Color32(147,93,62,255)),
            new BoxPart(new Vector3(0,.405f,0),new Vector3(1,.07f,1),Gold),
            new BoxPart(new Vector3(0,-.405f,0),new Vector3(1,.07f,1),Dark)
        };
        for(int side=-1;side<=1;side+=2)
        {
            boxes.Add(new BoxPart(new Vector3(side*.48f,0,0),new Vector3(.055f,.82f,.98f),Dark));
            boxes.Add(new BoxPart(new Vector3(side*.20f,0,-.49f),new Vector3(.11f,.80f,.035f),side==1?Cyan:Gold));
            boxes.Add(new BoxPart(new Vector3(side*.20f,0,.49f),new Vector3(.11f,.80f,.035f),side==1?Cyan:Gold));
        }
        return SaveMesh("CoopSharedCargo",boxes);
    }

    private readonly struct BoxPart
    {
        internal readonly Vector3 Center,Size;
        internal readonly Color Color;
        internal BoxPart(Vector3 center,Vector3 size,Color color){Center=center;Size=size;Color=color;}
    }

    private static Mesh SaveMesh(string name,List<BoxPart> boxes)
    {
        var primitive=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var cube=primitive.GetComponent<MeshFilter>().sharedMesh;
        var vertices=new List<Vector3>();
        var colors=new List<Color>();
        var triangles=new List<int>();
        foreach(var box in boxes)
        {
            int offset=vertices.Count;
            foreach(var vertex in cube.vertices)
            {
                vertices.Add(Vector3.Scale(vertex,box.Size)+box.Center);
                colors.Add(box.Color);
            }
            foreach(int index in cube.triangles) triangles.Add(offset+index);
        }
        Object.DestroyImmediate(primitive);
        var mesh=new Mesh{name=name};
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        const string folder=Folder+"/CoopMeshes";
        if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder(Folder,"CoopMeshes");
        string path=folder+"/"+name+".asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,saved);
        Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(saved);
        return saved;
    }

    private static void Sign(Transform root,string name,string value,Vector3 position,Quaternion rotation,
        float width,float height,Material dark,Material trim)
    {
        Visual(root,name,position,new Vector3(width,height,.07f),dark,rotation);
        Visual(root,name+"Trim",position+rotation*new Vector3(0,height*.5f,-.025f),
            new Vector3(width,.028f,.025f),trim,rotation);
        var text=new GameObject(name+"Text",typeof(TextMesh)).GetComponent<TextMesh>();
        text.transform.SetParent(root,false);
        text.transform.localPosition=position+rotation*new Vector3(0,0,-.047f);
        text.transform.localRotation=rotation;
        Fit(text,width-.20f,height-.13f,value,value);
    }

    private static void Fit(TextMesh text,float width,float height,string sizing,string actual)
    {
        var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if(font==null)throw new InvalidOperationException("Missing built-in LegacyRuntime font.");
        text.font=font;
        text.fontSize=64;
        text.characterSize=1;
        text.anchor=TextAnchor.MiddleCenter;
        text.alignment=TextAlignment.Center;
        text.lineSpacing=1.05f;
        text.color=Cream;
        Vector3 parentScale=text.transform.parent.lossyScale;
        text.transform.localScale=new Vector3(.04f/parentScale.x,.04f/parentScale.y,.04f/parentScale.z);
        var renderer=text.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=DepthTextMaterial(font);
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        text.text=sizing;
        Vector3 size=Vector3.Scale(renderer.localBounds.size,text.transform.lossyScale);
        text.transform.localScale*=Mathf.Min(width/Mathf.Max(.001f,size.x),height/Mathf.Max(.001f,size.y));
        text.text=actual;
    }

    private static Material DepthTextMaterial(Font font)
    {
        const string path=Folder+"/Materials/CoopDepthText.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null)
        {
            var shader=Shader.Find("CartCoop/DepthText");
            if(shader==null)throw new InvalidOperationException("Missing CartCoop/DepthText shader.");
            material=new Material(shader){name="CoopDepthText"};
            AssetDatabase.CreateAsset(material,path);
        }
        material.SetTexture("_MainTex",font.material.mainTexture);
        material.SetColor("_Color",Color.white);
        material.SetInt("_ZTest",(int)CompareFunction.LessEqual);
        material.SetInt("_ZWrite",0);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject Visual(Transform root,string name,Vector3 position,Vector3 size,
        Material material,Quaternion rotation)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name=name;
        obj.transform.SetParent(root,false);
        obj.transform.localPosition=position;
        obj.transform.localScale=size;
        obj.transform.localRotation=rotation;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        var renderer=obj.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        return obj;
    }

    private static Material Material(string name,Color color,bool vertex=false)
    {
        string path=Folder+"/Materials/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null)
        {
            material=new Material(Shader.Find("GorillaTag/UberShader")){name=name};
            AssetDatabase.CreateAsset(material,path);
        }
        material.SetColor("_BaseColor",color);
        if(vertex){material.SetFloat("_UseVertexColor",1);material.EnableKeyword("_USE_VERTEX_COLOR");}
        EditorUtility.SetDirty(material);
        return material;
    }

    private static float BodyHeight(float z)=>5-(z-35)*.13165f;
    private static float TrackHeight(float z)=>4-(z-35)*Mathf.Tan(7.5f*Mathf.Deg2Rad)+.177f;
}





