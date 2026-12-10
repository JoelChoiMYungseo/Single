// Copy into Assets/Editor of the dedicated SamuraiArtVerify project.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class SamuraiGuidanceVerify
{
    [Serializable] private sealed class UiSamples { public string[] samples; }
    private static string Output => Environment.GetEnvironmentVariable("SAMURAI_ART_OUTPUT")
        ?? Path.Combine(Path.GetDirectoryName(Application.dataPath),"SamuraiArtEvidence");
    private static Transform Arena => GameObject.Find("SamuraiPortContent").transform;

    public static void Run()
    {
        Directory.CreateDirectory(Output);
        SamuraiCoopRelease.BuildMap();
        string before=ColliderSignature();
        string markers=MarkerSignature();
        SamuraiCoopArt.Apply(Arena);
        SamuraiCoopArt.Apply(Arena);
        Require(before==ColliderSignature(),"Gameplay collider signature changed.");
        Require(markers==MarkerSignature(),"Gameplay/status transforms changed.");
        Require(Arena.Cast<Transform>().Count(t=>t.name==SamuraiCoopArt.RootName)==1,"Duplicate guidance root.");
        Require(Arena.Cast<Transform>().Count(t=>t.name=="SamuraiHelp")==1,"Duplicate SamuraiHelp.");
        foreach(var node in Arena.GetComponentsInChildren<Transform>(true))
            Require(node.localScale.x>0 && node.localScale.y>0 && node.localScale.z>0,"Non-positive scale "+node.name);
        foreach(var text in Arena.GetComponentsInChildren<TextMesh>(true))
        {
            CheckText(text);
            Require(text.GetComponent<MeshRenderer>().sharedMaterial.shader.name=="GUI/Depth Text Shader","Text lacks depth background occlusion "+text.name);
        }

        var camera=new GameObject("SamuraiArtQA Camera").AddComponent<Camera>();
        camera.fieldOfView=66;
        camera.nearClipPlane=.05f;
        camera.farClipPlane=150;
        camera.transform.position=new Vector3(0,1.62f,1);
        var worst="BOTH PLAYERS RESTORE YOUR RIGHT HANDS\nWAIT FOR PARTNER TO BREAK THE SHIELD\nRETURN TO YOUR SHARED TEAM CHECKPOINT";
        for(int i=1;i<=5;i++)
        {
            var text=GameObject.Find("SamuraiStatus_"+i).GetComponent<TextMesh>();
            text.text=worst;
            Measure(text,6.05f,1.30f,camera);
        }
        var help=GameObject.Find("SamuraiHelp").GetComponent<TextMesh>();
        help.text=worst;
        Measure(help,6.05f,1.30f,camera);
        var samples=JsonUtility.FromJson<UiSamples>(
            File.ReadAllText(Path.Combine(Application.dataPath,"Port/SamuraiArt/CoopUiSamples.json")));
        foreach(var sample in samples.samples)
        {
            help.text=sample;
            CheckText(help);
            Measure(help,6.05f,1.30f,camera);
        }
        foreach(var name in new[]{"SamuraiSwordGuide","SamuraiCoopGuide"})
        {
            var text=GameObject.Find(name).GetComponent<TextMesh>();
            Measure(text,name=="SamuraiSwordGuide"?3.15f:5.60f,
                name=="SamuraiSwordGuide"?1.05f:1.30f,camera);
        }
        foreach(var key in new[]{"Shield","Core"})
        for(int i=1;i<=3;i++)
        {
            var marker=Arena.Find("SamuraiCoop"+key+"_"+i);
            Require(marker!=null && marker.gameObject.activeSelf,"Missing active cooperative marker");
            var mesh=marker.GetComponent<MeshFilter>().sharedMesh;
            Require(mesh.colors.Length==mesh.vertexCount,"Missing cooperative marker vertex colors");
            Require(mesh.bounds.center.magnitude<.01f,"Marker pivot is not centred");
            float radius=key=="Shield"?.68f:.29f;
            Require(Mathf.Abs(mesh.bounds.extents.y-radius)<.025f,"Marker scale incorrect");
        }
        SetStatus("SAMURAI BAMBOO - TWO PLAYERS\nWAITING FOR YOUR PARTNER\nBOTH PLAYERS NEED TO BE READY",true);
        help.text="YOU: OPEN THE SHIELD\nPARTNER: CUT THE EXPOSED CORE\nNEXT WAVE: SWAP ROLES";
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Render(camera,new Vector3(0,1.62f,.62f),new Vector3(0,1.95f,5.75f),"01-entry.png");
        Render(camera,new Vector3(-.25f,1.62f,1.9f),new Vector3(-4.10f,1.67f,1.45f),"02-right-hand-guide.png");
        Render(camera,new Vector3(-3.3f,1.62f,12f),new Vector3(-7.05f,1.9f,7.30f),"03-help.png");

        SetStatus("WAVE 1/3 | TEAM CUT 0/2\nYOUR HP 6/6 | TEAM XP 0\nYOUR ROLE: BREAK GOLD SHIELDS",false);
        for(int i=1;i<=3;i++)
        {
            var spirit=GameObject.Find("SamuraiSpirit_"+i).transform;
            spirit.position=new Vector3((i-2)*2.3f,0,21.5f);
            spirit.rotation=Quaternion.Euler(0,180,0);
            var shield=Arena.Find("SamuraiCoopShield_"+i);
            shield.position=spirit.position+Vector3.up*.9f;
            shield.GetComponent<MeshRenderer>().enabled=i!=2;
            var core=Arena.Find("SamuraiCoopCore_"+i);
            core.position=spirit.position+Vector3.up*1.15f;
            core.GetComponent<MeshRenderer>().enabled=i==2;
            spirit.GetComponent<MeshRenderer>().enabled=i!=2;
        }
        Render(camera,new Vector3(0,1.62f,15.5f),new Vector3(0,1.85f,26.8f),"04-wave.png");
        Render(camera,new Vector3(0,1.62f,19.6f),new Vector3(0,1.15f,21.5f),"09-exposed-core.png");
        for(int i=1;i<=3;i++)
        {
            GameObject.Find("SamuraiSpirit_"+i).transform.position=new Vector3(0,-30,0);
            Arena.Find("SamuraiCoopShield_"+i).GetComponent<MeshRenderer>().enabled=false;
            Arena.Find("SamuraiCoopCore_"+i).GetComponent<MeshRenderer>().enabled=false;
        }
        foreach(var key in new[]{"Power","Reach"})
        {
            float x=key=="Power"?-3.7f:3.7f;
            GameObject.Find("Samurai"+key+"Pad").transform.position=new Vector3(x,.035f,9);
            GameObject.Find("Samurai"+key+"Label").transform.position=new Vector3(x,1.4f,7.52f);
        }
        SetStatus("UPGRADE | 18s\nGOLD POWER / BLUE REACH\nNEXT WAVE: SWAP ROLES",false);
        help.text="ENTER GOLD FOR MORE POWER\nENTER BLUE FOR LONGER REACH\nEACH TEAMMATE CHOOSES ONCE";
        Render(camera,new Vector3(0,1.62f,13.7f),new Vector3(0,1.5f,7.6f),"05-role-swap.png");
        Render(camera,new Vector3(4,1.62f,12f),new Vector3(7.05f,1.9f,7.17f),"06-coop-guide.png");
        SetStatus("TEAM RETRY\nBOTH PLAYERS RETURN TO START\nRESTORE THE SHARED CHECKPOINT",true);
        Render(camera,new Vector3(0,1.62f,1.25f),new Vector3(0,2.0f,5.75f),"07-retry.png");
        SetStatus("MAP PAUSED - MISSING OBJECT\nSamuraiReachLabel\nRELOAD MAP IN CUSTOM MODE",true);
        Render(camera,new Vector3(0,1.62f,1.25f),new Vector3(0,2.0f,5.75f),"08-missing-object.png");

        SetStatus("PARTNER NEEDED\nCO-OP PROGRESS PAUSED",true);
        help.text="BOTH PLAYERS RESTORE RIGHT HANDS\nWAIT FOR YOUR PARTNER\nTHEN RESUME THIS CHECKPOINT";
        Render(camera,new Vector3(-3.3f,1.62f,12f),new Vector3(-7.05f,1.9f,7.30f),"10-partner-recovery.png");

        Physics.SyncTransforms();
        var hits=Physics.CapsuleCastAll(new Vector3(0,.5f,.62f),new Vector3(0,1.5f,.62f),.3f,
            Vector3.forward,10.3f,~0,QueryTriggerInteraction.Ignore);
        Require(!hits.Any(h=>h.collider.transform.IsChildOf(Arena)),"Entry-to-arena lane blocked.");
        var guide=Arena.Find(SamuraiCoopArt.RootName);
        Require(guide.GetComponentsInChildren<Collider>(true).Length==0,"Guidance has collision.");
        for(int slot=1;slot<=2;slot++)
        {
            float x=slot==1?-1.7f:1.7f;
            var ring=Arena.Find(SamuraiCoopArt.RootName+"/ReadyCircle_"+slot).GetComponent<Renderer>().bounds;
            Require((ring.center-new Vector3(x,.029f,4)).sqrMagnitude<.00001f,"Ready circle centre");
            Require(Mathf.Abs(ring.size.x-2.48f)<.01f && Mathf.Abs(ring.size.z-2.98f)<.01f,"Ready circle inside contract");
            Require(!Physics.CheckCapsule(new Vector3(x,.5f,4),new Vector3(x,1.5f,4),.3f,
                ~0,QueryTriggerInteraction.Ignore),"Ready body region blocked");
        }
        foreach(var point in new[]{new Vector3(-3.7f,1.2f,9),new Vector3(3.7f,1.2f,9)})
            Require(!Physics.CheckSphere(point,.4f,~0,QueryTriggerInteraction.Ignore),"Upgrade body centre obstructed.");
        File.WriteAllText(Path.Combine(Output,"verification.txt"),
            "Unity "+Application.unityVersion+"\n"+
            "PASS Apply twice, one root/help, gameplay colliders and marker transforms preserved.\n"+
            "PASS all text ASCII, built-in font, depth shader and positive scales.\n"+
            "PASS three-line cooperative guidance and all actual UI samples fit status/help backings.\n"+
            "PASS entry lane, both ready regions, state marker centre/size and upgrade body centres.\n"+
            "All captures use eye height 1.62m. States staged in Editor. Quest gameplay pending.\n");
        Debug.Log("[SamuraiGuidanceQA] PASS - source guidance and ten eye-height captures.");
        AssetDatabase.SaveAssets();
    }

    private static string ColliderSignature() => string.Join("|",Arena.GetComponentsInChildren<Collider>(true)
        .OrderBy(c=>c.name).Select(c=>c.name+":"+c.transform.localPosition+":"+c.transform.localRotation+
            ":"+c.transform.localScale+":"+EditorJsonUtility.ToJson(c)));

    private static string MarkerSignature() => string.Join("|",Arena.GetComponentsInChildren<Transform>(true)
        .Where(t=>t.name=="Blade" || t.name.StartsWith("Blade_") || t.name.StartsWith("SamuraiCoop") || t.name.StartsWith("SamuraiSpirit_") ||
            t.name.StartsWith("SamuraiStatus_") || t.name=="Entry" || t.name=="Courtyard" ||
            t.name.StartsWith("SamuraiPower") || t.name.StartsWith("SamuraiReach"))
        .OrderBy(t=>t.name).Select(t=>t.name+":"+t.localPosition+":"+t.localRotation+":"+t.localScale));

    private static void CheckText(TextMesh text)
    {
        string[] lines=text.text.Split('\n');
        Require(lines.Length<=3,"More than three text lines "+text.name);
        Require(lines.All(line=>line.Length<=36),"Text wider than contract "+text.name);
        Require(text.text.All(c=>c=='\n'|| c>=32 && c<=126),"Non-ASCII text "+text.name);
        Require(text.text.Where(c=>c!='\n').All(c=>text.font.HasCharacter(c)),"Missing built-in font glyph "+text.name);
    }

    private static void Measure(TextMesh text,float width,float height,Camera camera)
    {
        var temp=new RenderTexture(128,128,24);
        temp.Create();
        RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest {destination=temp});
        camera.targetTexture=null;
        Object.DestroyImmediate(temp);
        Vector3 dimensions=Vector3.Scale(text.GetComponent<Renderer>().localBounds.size,text.transform.lossyScale);
        Require(dimensions.x<=width && dimensions.y<=height,
            $"Clipped text {text.name}: {dimensions} within {width}x{height}");
        Debug.Log($"[SamuraiGuidanceQA] Text {text.name} world bounds {dimensions}");
    }

    private static void SetStatus(string message,bool entry)
    {
        for(int i=1;i<=5;i++)
            GameObject.Find("SamuraiStatus_"+i).GetComponent<TextMesh>().text=((i==1)==entry)?message:"";
    }

    private static void Require(bool condition,string message)
    {
        if(!condition) throw new InvalidOperationException(message);
    }

    private static void Render(Camera camera,Vector3 point,Vector3 target,string file)
    {
        camera.transform.SetPositionAndRotation(point,Quaternion.LookRotation(target-point));
        var texture=new RenderTexture(1600,1000,24){antiAliasing=4};
        texture.Create();
        RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest {destination=texture});
        RenderTexture.active=texture;
        var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,1600,1000),0,0); image.Apply();
        File.WriteAllBytes(Path.Combine(Output,file),image.EncodeToPNG());
        camera.targetTexture=null; RenderTexture.active=null;
        Object.DestroyImmediate(image); Object.DestroyImmediate(texture);
    }
}
