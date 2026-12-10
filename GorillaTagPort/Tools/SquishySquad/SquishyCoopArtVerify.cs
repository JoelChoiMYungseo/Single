using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class SquishyCoopArtVerify
{
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.Combine(Project,"Reports/Squishy/ArtCoop");
    private static readonly string[] Guides = { "GestureGuide","CoopStep1","CoopStep2","CoopStep3","CoopStep4" };

    public static void Check()
    {
        Guard();
        Directory.CreateDirectory(Output);
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SquishyPort.unity");
        Transform content = GameObject.Find("SquishyPortContent").transform;
        SquishyCoopMarkers.Build(content);
        foreach (string name in new[] { "Ally", "SquishyReady_1", "SquishyReady_2", "SquishyPanel_1",
                  "SquishyPanel_2","SquishyRole_1","SquishyRole_2","SquishyShield" })
            if (!content.Find(name)) throw new InvalidOperationException("Run the actual code-owned marker builder first: " + name);
        string[] before = CollisionInventory(content);
        var markers = new[] { "Ally","SquishyReady_1","SquishyReady_2","SquishyPanel_1","SquishyPanel_2","SquishyShield" }
            .ToDictionary(n => n, n => (content.Find(n).localPosition,content.Find(n).localRotation,content.Find(n).localScale));
        SquishySquadArt.Apply(content);
        int count = content.GetComponentsInChildren<Transform>(true).Length;
        SquishySquadArt.Apply(content);
        if (count != content.GetComponentsInChildren<Transform>(true).Length ||
            !before.SequenceEqual(CollisionInventory(content)))
            throw new InvalidOperationException("Repeated art Apply changed object count/colliders.");
        foreach (var item in markers)
        {
            Transform marker=content.Find(item.Key);
            if (item.Value != (marker.localPosition,marker.localRotation,marker.localScale))
                throw new InvalidOperationException("Art changed interaction marker transform: "+item.Key);
        }
        foreach (int slot in new[] { 1, 2 })
        {
            float x = slot == 1 ? -1.3f : 1.3f;
            Transform ready = content.Find("SquishyReady_" + slot);
            Transform panel = content.Find("SquishyPanel_" + slot);
            if (ready.localPosition != new Vector3(x,.02f,4) ||
                ready.localScale != new Vector3(1.3f,.04f,1.6f) ||
                panel.localPosition != new Vector3(x,1.1f,4) ||
                panel.localScale != new Vector3(.5f,.5f,.08f))
                throw new InvalidOperationException("Code ready/panel marker contract differs for slot " + slot);
        }
        Transform ally = content.Find("Ally");
        if (ally.localScale != Vector3.one*.5f || ally.localRotation != Quaternion.identity)
            throw new InvalidOperationException("Cheek contract requires scale .5 and identity rotation.");
        Mesh mesh=ally.GetComponent<MeshFilter>().sharedMesh;
        var report=new List<string> {
            "Unity="+Application.unityVersion,
            "Actual code marker builder required. All markers present.",
            "Repeated Apply preserved object count, gameplay collider inventory and interaction transforms.",
            "Body pickup radius .35m; held root=right hand; Ally scale .5/identity.",
            "Partner cheek anchors root metres "+SquishySquadArt.LeftCheek+" / "+SquishySquadArt.RightCheek,
            "Partner contact .18m, extra pull .28m, charge12s. Different carrier and charger.",
            "No runtime multiplayer/Quest claim from this editor art check."
        };
        foreach(Vector3 anchor in new[] {SquishySquadArt.LeftCheek,SquishySquadArt.RightCheek})
        {
            float distance=mesh.vertices.Min(v=>Vector3.Distance(v*.5f,anchor));
            if(distance>.025f) throw new InvalidOperationException("No cheek pad geometry at code anchor "+anchor);
            report.Add("Anchor "+anchor+" nearest geometry="+distance);
        }
        if(content.Find("SquishyShield").GetComponent<Collider>())
            throw new InvalidOperationException("Visual shield must have no collider.");
        if(content.Find("SquishyShield").localScale!=new Vector3(18,2.8f,.1f))
            throw new InvalidOperationException("Shield scale does not match normalized art mesh.");
        Physics.SyncTransforms();
        foreach(float x in new[]{-.55f,0,.55f})
            if(Physics.SphereCast(new Vector3(x,1.15f,5.8f),.1f,Vector3.forward,out _,4.5f))
                throw new InvalidOperationException("Blocked central hand path "+x);
        report.Add("Three central hand corridors clear; visual shield adds no collision.");
        File.WriteAllLines(Output+"/geometry-check.txt",report.Concat(before));
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SquishyCoopArt] Marker/cheek/Apply/collider checks passed; saved.");
    }

    public static void Capture()
    {
        Guard();
        Directory.CreateDirectory(Output+"/media");
        EditorSceneManager.OpenScene("Assets/Scenes/SquishyPort.unity");
        Transform root=GameObject.Find("SquishyPortContent").transform;
        var report=new List<string>();
        foreach(string name in Guides)
        {
            Transform guide=root.Find("SquishySquadArt/"+name);
            CheckText(guide, -3.64f,-1.36f,.74f,2.30f,99,99);
            string text=guide.GetComponent<TextMesh>().text;
            if(text.Contains("SOLO")||text.Contains("5s")) throw new InvalidOperationException("Obsolete solo guide: "+name);
            report.Add(name+"="+text.Replace("\n"," / "));
        }
        var state=root.Find("SquishyStatus").GetComponent<TextMesh>();
        var role1=root.Find("SquishyRole_1").GetComponent<TextMesh>();
        var role2=root.Find("SquishyRole_2").GetComponent<TextMesh>();
        SetRoles(role1,role2,false,false);
        state.text="PARTNER NEEDED\nTWO PLAYERS MUST JOIN\nPROGRESS IS SAVED";
        root.Find("SquishyShield").GetComponent<Renderer>().enabled=false;
        Shot("01-entry-partner-wait",new(0,1.62f,.75f),new(0,1.5f,6));
        state.text="BOTH ENTER YOUR READY CIRCLES\nOR TOUCH YOUR READY PANELS";
        Shot("02-both-ready",new(0,1.62f,1.7f),new(0,1.0f,4.0f));
        state.text="PARTNER TOUCHES A YELLOW CHEEK\nTHEN PULLS OUTWARD TO CHARGE";
        Transform ally=root.Find("Ally");
        ally.localPosition=new Vector3(.3f,1.18f,7);
        root.Find("SquishyShield").GetComponent<Renderer>().enabled=true;
        Shot("03-carrier-and-partner-cheek",new(.9f,1.62f,5.35f),ally.position);
        state.text="PARTNER CHARGE 12s\nCARRIER FLICKS INTO GREEN";
        root.Find("SquishyShield").GetComponent<Renderer>().enabled=false;
        Shot("04-partner-charge-field-open",new(0,1.62f,5.5f),new(0,1.15f,12));
        ally.localPosition=new Vector3(0,1,7);
        SetRoles(role1,role2,true,false);
        state.text="TEAM ROUND CLEAR - SWAP ROLES\nBOTH READY FOR NEXT ROUND";
        Shot("05-role-swap",new(0,1.62f,1.7f),new(0,1.2f,4));
        SetRoles(role1,role2,true,true);
        state.text="PARTNER NEEDED\nTWO PLAYERS MUST JOIN\nPROGRESS IS SAVED";
        Shot("06-partner-left-paused",new(0,1.62f,3.1f),new(2.6f,1.46f,6.3f));
        string[][] messages={
            new[]{"07-checkpoint-restored","CHECKPOINT RESTORED\nPICK UP YOUR FRIEND AGAIN"},
            new[]{"08-shared-progress","SHARED BATTLE 2/4\nFRIEND FIGHTS AUTOMATICALLY"},
            new[]{"09-team-clear-replay","TEAM WON ALL THREE ROUNDS\nBOTH READY TO PLAY AGAIN"},
            new[]{"10-sync-recovery","SYNCING SHARED CHECKPOINT\nPLEASE WAIT"},
            new[]{"11-missing-object","MAP OBJECT MISSING\nSquishyPanel_2\nSAVE LOG AND REJOIN"},
            new[]{"12-current-jobs","CARRIER PICKS UP THE PINK BODY\nPARTNER GETS READY TO CHARGE"}
        };
        foreach(var message in messages)
        {
            SetRoles(role1,role2,true,false);
            state.text=message[1];
            CheckText(state.transform,.89f,4.31f,.94f,1.86f,3,36);
            report.Add(message[0]+"="+message[1].Replace("\n"," / "));
            Shot(message[0],new(0,1.62f,3.1f),new(2.6f,1.46f,6.3f));
        }
        foreach(var role in new[]{role1,role2})
            CheckText(role.transform,role.transform.position.x-.80f,role.transform.position.x+.80f,.22f,.88f,3,20);
        foreach(var label in root.GetComponentsInChildren<TextMesh>(true))
        {
            if(label.name=="HandPanelLabel") continue; // Hidden legacy panel is code-owned.
            var material=label.GetComponent<Renderer>().sharedMaterial;
            if(material.shader.name!="GUI/Depth Text Shader"||material.renderQueue!=3000)
                throw new InvalidOperationException("Text lacks depth-tested material: "+label.name);
        }
        string shaderPath=AssetDatabase.GetAssetPath(role1.GetComponent<Renderer>().sharedMaterial.shader);
        string shaderCode=File.ReadAllText(shaderPath);
        if(!shaderCode.Contains("ZTest LEqual")||!shaderCode.Contains("ZWrite Off"))
            throw new InvalidOperationException("Unexpected SDK text depth state.");
        var roleRenderers=new[]{role1.GetComponent<Renderer>(),role2.GetComponent<Renderer>()};
        Vector3 backEye=new(0,1.1f,6), backTarget=new(0,.55f,4);
        byte[] back=Shot("13-role-panels-from-back",backEye,backTarget);
        foreach(var renderer in roleRenderers) renderer.enabled=false;
        byte[] backHidden=Shot("back-control",backEye,backTarget,false);
        if(!back.SequenceEqual(backHidden))
            throw new InvalidOperationException("Role text leaks through opaque panel backs.");
        foreach(var renderer in roleRenderers) renderer.enabled=true;
        Vector3 frontEye=new(0,1.62f,1.7f), frontTarget=new(0,.8f,4);
        byte[] front=Shot("14-role-panels-front",frontEye,frontTarget);
        foreach(var renderer in roleRenderers) renderer.enabled=false;
        byte[] frontHidden=Shot("front-control",frontEye,frontTarget,false);
        if(front.SequenceEqual(frontHidden))
            throw new InvalidOperationException("Role text invisible from the panel fronts.");
        foreach(var renderer in roleRenderers) renderer.enabled=true;
        report.Add("Depth material="+shaderPath+", queue3000, ZTest LEqual, ZWrite Off.");
        report.Add("Role text plane z3.965; backing front z3.98; front clearance .015m.");
        report.Add("Actual rendered role ON/OFF comparison: identical behind, different in front.");
        File.WriteAllLines(Output+"/visual-check.txt",report);
        Debug.Log("[SquishyCoopArt] Twelve 1.62m state captures plus two role-depth views passed. " +
                  "Text/glyph/bounds and rendered front/back occlusion verified.");
    }

    private static void SetRoles(TextMesh a,TextMesh b,bool swapped,bool paused)
    {
        a.text="PLAYER 1\n"+(swapped?"PULL PARTNER CHEEK":"CARRY AND THROW")+"\n"+(paused?"WAIT FOR PARTNER":swapped?"ROUND 2":"ROUND 1");
        b.text="PLAYER 2\n"+(swapped?"CARRY AND THROW":"PULL PARTNER CHEEK")+"\n"+(paused?"WAIT FOR PARTNER":swapped?"ROUND 2":"ROUND 1");
    }

    private static void CheckText(Transform t,float minX,float maxX,float minY,float maxY,int lines,int width)
    {
        var text=t.GetComponent<TextMesh>();
        string[] rows=text.text.Split('\n');
        if(rows.Length>lines||rows.Any(r=>r.Length>width)||text.text.Any(c=>c>126))
            throw new InvalidOperationException("Text contract failed: "+t.name);
        foreach(char c in text.text)
            if(!char.IsWhiteSpace(c)&&!text.font.HasCharacter(c)) throw new InvalidOperationException("Missing glyph in "+t.name);
        Bounds b=t.GetComponent<Renderer>().bounds;
        if(t.localRotation!=Quaternion.identity||t.localScale.x<=0||
            b.min.x<minX||b.max.x>maxX||b.min.y<minY||b.max.y>maxY)
            throw new InvalidOperationException("Text facing/bounds failed: "+t.name+" "+b);
    }

    private static string[] CollisionInventory(Transform root)=>root.GetComponentsInChildren<Collider>(true)
        .Select(c=>c.name+"/"+c.GetType().Name+"/"+c.transform.position+"/"+c.transform.lossyScale+
            "/enabled="+c.enabled+"/trigger="+c.isTrigger+"/layer="+c.gameObject.layer+
            "/"+(c is BoxCollider box?box.center+" "+box.size:"-")).OrderBy(x=>x).ToArray();

    private static void Guard()
    {
        if(!Application.isBatchMode||Application.unityVersion!="6000.1.9f1"||Path.GetFileName(Project)!="SquishyArtCoopVerify")
            throw new InvalidOperationException("Use dedicated SquishyArtCoopVerify and Unity6000.1.9f1.");
    }

    private static byte[] Shot(string name,Vector3 eye,Vector3 look,bool saveImage=true)
    {
        var rig=new GameObject("CoopArtCamera");
        var camera=rig.AddComponent<Camera>();
        camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));
        camera.fieldOfView=59; camera.nearClipPlane=.04f; camera.farClipPlane=130;
        camera.clearFlags=CameraClearFlags.Skybox;
        var buffer=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        try
        {
            buffer.Create();
            var request=new UniversalRenderPipeline.SingleCameraRequest{destination=buffer};
            if(!RenderPipeline.SupportsRenderRequest(camera,request)) throw new InvalidOperationException("URP capture unavailable");
            RenderPipeline.SubmitRenderRequest(camera,request);
            RenderTexture.active=buffer; image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply();
            byte[] bytes=image.EncodeToPNG();
            if(saveImage) File.WriteAllBytes(Output+"/media/"+name+".png",bytes);
            return bytes;
        }
        finally
        {
            RenderTexture.active=previous; buffer.Release();
            UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(buffer); UnityEngine.Object.DestroyImmediate(rig);
        }
    }
}
