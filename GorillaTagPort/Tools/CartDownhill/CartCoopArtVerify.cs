using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

/// <summary>Art-only contact fixture from the agreed CartCoop contract.</summary>
public static class CartCoopArtVerify
{
    private static string Output=>Path.Combine(Path.GetDirectoryName(Application.dataPath),"ArtMedia");
    public static void Preview()
    {
        Directory.CreateDirectory(Output);
        CartPortBuilder.Build();
        var content=GameObject.Find("CartPortContent").transform;
        foreach(var child in content.Cast<Transform>().ToArray())
            if(child.name.StartsWith("CartStart_") || child.name.StartsWith("CartReady") ||
               child.name.StartsWith("CartSlot_") || child.name.StartsWith("HoverboardDispenser_"))
                Object.DestroyImmediate(child.gameObject);
        Label(content,"CartCoopStatus",new Vector3(0,2.45f,4.7f),"WAITING FOR PARTNER\nTWO PLAYERS NEEDED\nFOLLOW GREEN ARROWS TO JOIN");
        for(int slot=1;slot<=2;slot++)
        {
            Label(content,"CartCoopRole_"+slot,new Vector3(slot==1?-1.1f:5.2f,10.2f,9.8f),
                slot==1?"YOU: CARGO RUNNER\nPARTNER: OPEN THE ROUTE\nBOTH SWIPE READY":"YOU: ROUTE OPENER\nPARTNER: CARRY THE CARGO\nBOTH SWIPE READY");
            Panel(content,"CartCoopReady_"+slot,new Vector3(slot==1?0:5.2f,9.3f,8.0f),new Vector3(.7f,.5f,.12f));
            Panel(content,"CartCoopReplay_"+slot,new Vector3(slot==1?-1:1,1.3f,69.5f),new Vector3(.7f,.5f,.12f));
        }
        for(int stage=1;stage<=3;stage++)
        {
            float z=20+(stage-1)*20;
            float y=5-(z-35)*.13165f;
            Panel(content,"CartCoopSwitch_"+stage,new Vector3(5.2f,y+.2f,z-3),new Vector3(.7f,.5f,.12f));
            Panel(content,"CartCoopBarrier_"+stage,new Vector3(0,y,z),new Vector3(6,2.5f,.2f));
        }
        Panel(content,"CartCoopCargo",new Vector3(0,9.0f,5.3f),new Vector3(.55f,.55f,.55f));
        VerifyAndCapture(content,"fixture");
    }

    public static void Integration()
    {
        CartCoopRelease.BuildScene();
        VerifyOpenScene();
    }

    public static void VerifyOpenScene()
    {
        var content=GameObject.Find("CartPortContent").transform;
        VerifyAndCapture(content,"integration");
    }

    private static void VerifyAndCapture(Transform content,string prefix)
    {
        string[] baseline=Contacts(content);
        CartCoopArt.Apply(content);
        Require(Contacts(content).SequenceEqual(baseline),"Art moved a contact transform/collider.");
        CartCoopArt.Apply(content);
        Require(Contacts(content).SequenceEqual(baseline),"Reapply moved gameplay.");
        Require(content.Cast<Transform>().Count(t=>t.name=="CartCoopGuidance")==1,"Duplicate art root.");
        Require(content.Find("CartCoopGuidance").GetComponentsInChildren<Collider>().Length==0,"New visual collider.");
        foreach(var t in content.GetComponentsInChildren<Transform>())
            Require(t.localScale.x>0&&t.localScale.y>0&&t.localScale.z>0,"Nonpositive scale "+t.name);
        foreach(string name in new[]{"CartCoopStatus","CartCoopRole_1","CartCoopRole_2"})
        {
            var label=content.Find(name).GetComponent<TextMesh>();
            string saved=label.text;
            string line=new string('W',36);
            label.text=line+"\n"+line+"\n"+line;
            Vector3 bounds=label.GetComponent<Renderer>().localBounds.size*label.transform.localScale.x;
            float maxWidth=name=="CartCoopStatus"?4.22f:2.97f;
            Require(bounds.x<=maxWidth+.02f&&bounds.y<=.80f&&bounds.y>.03f,"Invalid text fit "+name+" "+bounds);
            Require(label.font.name=="LegacyRuntime","Non-builtin font "+name);
            Debug.Log("[CartCoopArt] "+name+" max36x3="+bounds+" position="+label.transform.localPosition);
            label.text=saved;
        }
        // Match the runtime role-board placement without claiming to run multiplayer here.
        content.Find("CartCoopRole_1").localPosition=new Vector3(0,10.61785f,9.5f);
        content.Find("CartCoopRole_2").localPosition=new Vector3(5.2f,9.367175f,19f);
        var camera=new GameObject("Cart coop art review camera").AddComponent<Camera>();
        camera.fieldOfView=67;camera.nearClipPlane=.06f;camera.farClipPlane=400;
        Frame(camera,prefix+"-01-entry",new Vector3(0,1.65f,.85f),new Vector3(0,1.7f,4.7f));
        Frame(camera,prefix+"-02-start-runner",new Vector3(0,9.87f,6),new Vector3(.8f,10,10));
        Frame(camera,prefix+"-03-route-opener",new Vector3(5.2f,8.65f,15.5f),new Vector3(5.7f,8.4f,18));
        Frame(camera,prefix+"-04-locked-route",new Vector3(-1.4f,8.8f,14),new Vector3(.5f,7.2f,22));
        content.Find("CartCoopRole_2").localPosition=new Vector3(0,8.248f,27.5f);
        content.Find("CartCoopRole_2").GetComponent<TextMesh>().text="PLAYER 2 - STAGE 2\nDRIVER: KEEP CARGO ON TRACK\nPARTNER OPENS THE NEXT GATE";
        content.Find("CartCoopRole_1").localPosition=new Vector3(5.2f,6.734f,39f);
        content.Find("CartCoopRole_1").GetComponent<TextMesh>().text="PLAYER 1 - STAGE 2\nOPENER: SWIPE FRONT SWITCH\nPARTNER CARRIES THE CARGO";
        Frame(camera,prefix+"-05-role-swap",new Vector3(0,7.53f,24),new Vector3(0,7.40f,27));
        Frame(camera,prefix+"-07-role-swap-opener",new Vector3(5.2f,6.0f,35.5f),new Vector3(5.6f,5.8f,38));
        var status=content.Find("CartCoopStatus").GetComponent<TextMesh>();
        status.text="PARTNER LEFT - CARGO PAUSED\nWAIT FOR A PARTNER\nRESUME AT SHARED CHECKPOINT";
        Frame(camera,prefix+"-06-partner-missing",new Vector3(0,1.65f,1.25f),new Vector3(0,1.7f,4.7f));
        foreach(var label in content.GetComponentsInChildren<TextMesh>())
        {
            if(!label.GetComponent<Renderer>().enabled)continue;
            if(label.name.StartsWith("CartCoop") || label.transform.IsChildOf(content.Find("CartCoopGuidance")))
            {
                var material=label.GetComponent<Renderer>().sharedMaterial;
                Require(material.shader.name=="CartCoop/DepthText","Wrong text depth shader "+label.name);
                Require(material.GetInt("_ZTest")==4 && material.GetInt("_ZWrite")==0,"Depth settings "+label.name);
                Require(material!=label.font.material,"Shared font material mutation "+label.name);
            }
            Require(label.text.All(c=>c=='\n'||c>=' '&&c<='~'),"Non-ASCII "+label.name);
        }
        if(prefix=="integration")
        {
            var replay=content.Find("CartCoopReplay_1");
            Frame(camera,prefix+"-08-shared-replay",new Vector3(-1.6f,1.65f,68.5f),replay.position);
        }
        Object.DestroyImmediate(camera.gameObject);
        Debug.Log("[CartCoopArt] PASS "+prefix+" contact preservation, idempotency, positive scales, 3x36 font fit. Runtime code/Quest are separate checks.");
    }

    private static string[] Contacts(Transform content)
    {
        var result=new List<string>();
        foreach(var col in content.GetComponentsInChildren<Collider>())
            result.Add(col.name+" "+col.transform.localPosition.ToString("F5")+" "+col.transform.localRotation+" "+col.transform.localScale.ToString("F5")+" trigger="+col.isTrigger);
        foreach(var t in content.Cast<Transform>())
            if(t.name.StartsWith("CartCoopReady_")||t.name.StartsWith("CartCoopSwitch_")||
               t.name.StartsWith("CartCoopBarrier_")||t.name.StartsWith("CartCoopReplay_")||
               t.name=="CartCoopCargo"||t.name=="PortOrigin")
                result.Add(t.name+" "+t.localPosition.ToString("F5")+" "+t.localRotation+" "+t.localScale.ToString("F5"));
        return result.OrderBy(x=>x).ToArray();
    }
    private static void Label(Transform content,string name,Vector3 position,string value)=>
        PortBuildCommon.Text(content,name,value,position,.04f);
    private static void Panel(Transform content,string name,Vector3 position,Vector3 size)
    {
        var obj=PortBuildCommon.Cube(content,name,position,size,content.Find("DownhillTrack").GetComponent<Renderer>().sharedMaterial);
        obj.GetComponent<BoxCollider>().isTrigger=!name.Contains("Barrier");
    }
    private static void Frame(Camera camera,string file,Vector3 eye,Vector3 target)
    {
        camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
        var render=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32){antiAliasing=4};
        var image=new Texture2D(1440,900,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        camera.targetTexture=render;camera.Render();RenderTexture.active=render;
        image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();
        File.WriteAllBytes(Path.Combine(Output,file+".png"),image.EncodeToPNG());
        RenderTexture.active=previous;camera.targetTexture=null;
        Object.DestroyImmediate(image);Object.DestroyImmediate(render);
    }
    private static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}



