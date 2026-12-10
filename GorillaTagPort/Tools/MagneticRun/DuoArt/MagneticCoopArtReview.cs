using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MagneticCoopArtReview
{
    private static readonly string Output=Path.GetFullPath(Path.Combine(Application.dataPath,"../Exports/MagneticCoopArt"));

    public static void Run()
    {
        if (Application.unityVersion!="6000.1.9f1" ||
            !Application.dataPath.Replace(Path.DirectorySeparatorChar,'/').EndsWith("/.codex/MagneticArtVerify/Assets",StringComparison.Ordinal))
            throw new InvalidOperationException("Use the dedicated Magnetic art project and pinned Unity version.");
        Directory.CreateDirectory(Output);
        ShaderUtil.allowAsyncCompilation=false;
        MagneticCoopBuilder.Build();
        var content=GameObject.Find("MagneticPortContent").transform;
        MagneticCoopArt.Apply(content);
        Require(content.GetComponentsInChildren<Transform>(true).Count(t=>t.name==MagneticCoopArt.RootName)==1,
            "Repeated application created duplicate art.");
        Physics.SyncTransforms();
        for(int index=1;index<=3;index++)
        {
            var bridge=GameObject.Find("MC_Bridge_"+index);
            var box=bridge.GetComponent<BoxCollider>();
            Require(!box.enabled,"Bridge must begin closed.");
            Require(Physics.Raycast(bridge.transform.position+Vector3.up*1.5f,Vector3.down,out var ground,4,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && ground.point.y<-.9f,
                "The closed bridge gap is covered by solid ground.");
            var art=bridge.GetComponent<MeshRenderer>().bounds;
            Require(Mathf.Abs(art.max.y-.014f)<.03f && Mathf.Abs(art.size.x-2.6f)<.02f && Mathf.Abs(art.size.z-6)<.02f,
                "Bridge art and code collider disagree.");
            Debug.Log($"[MagneticCoopArtReview] bridge{index} {art}, gap landing {ground.point.y:F3}");
            foreach(var side in new[] {"Near","Far"})
                foreach(var state in new[] {"Idle","Held","Latched","Paused"})
                    Require(GameObject.Find($"MC_{side}_{index}_{state}").GetComponent<MeshRenderer>(),
                        "Missing active state renderer.");
        }
        SetHud("WAITING FOR YOUR PARTNER\nCOOP REQUIRES TWO PLAYERS\nCHECKPOINT PROGRESS IS SAVED");
        Roles("HOLD TEAL / THEN CROSS","CROSS / THEN HOLD YELLOW");
        Frame("01-partner-wait",new Vector3(0,1.47f,1.3f),new Vector3(0,2.0f,6.5f),76);
        SetHud("MAGNETIC RUN | TWO-PLAYER COOP\nBOTH ENTER YOUR READY CIRCLES\nTEAL HOLDS, YELLOW CROSSES");
        Frame("02-both-ready-circles",new Vector3(0,1.47f,2.4f),new Vector3(0,1.65f,6.2f),82);
        SetHud("KEEP HOLDING THE TEAL PAD\nPARTNER CROSSES THE BRIDGE\nTOUCH THE FAR YELLOW PAD");
        State("MC_Near_1","Held");
        GameObject.Find("MC_Bridge_1").GetComponent<MeshRenderer>().enabled=true;
        Frame("03-near-holder",new Vector3(-3.3f,1.47f,8.6f),new Vector3(1.2f,1.3f,21),72);
        Frame("04-partner-crosses",new Vector3(0,1.47f,16),new Vector3(2.5f,1.45f,24),68);
        SetHud("SWAP ROLES | KEEP HOLDING YELLOW\nFIRST HOLDER CROSSES THE BRIDGE\nJOIN ON THE FAR GREEN PLATFORM");
        State("MC_Near_1","Latched");
        State("MC_Far_1","Held");
        Frame("05-far-holder-swap",new Vector3(3.4f,1.47f,25.4f),new Vector3(-.5f,2.1f,19),72);
        SetHud("CHECKPOINT RESTORED\nRETURN TO YOUR COLORED CONTROL\nTRY AGAIN TOGETHER");
        State("MC_Near_1","Paused");
        State("MC_Far_1","Paused");
        Frame("06-checkpoint-restored",new Vector3(0,1.47f,7.1f),new Vector3(0,2.8f,10),76);
        SetHud("TOGETHER! ALL BRIDGES CLEAR\nSTEP OUT, THEN BOTH RE-ENTER\nTHE GREEN REPLAY CIRCLES");
        Frame("07-joint-replay",new Vector3(0,1.47f,69),new Vector3(0,1.0f,73),74);
        string longest=new string('W',36);
        SetHud(longest+"\n"+longest+"\n"+longest);
        Frame("08-hud-36-wide",new Vector3(0,1.47f,2.4f),new Vector3(0,3,6.5f),74);
        foreach(var label in content.GetComponentsInChildren<TextMesh>())
        {
            if (!label.name.StartsWith("MC_",StringComparison.Ordinal) || !label.GetComponent<MeshRenderer>().enabled)
                continue;
            Require(label.font,"Missing explicit font "+label.name);
            Require(label.GetComponent<MeshRenderer>().sharedMaterial.shader.name=="GUI/Depth Text Shader",
                "Label uses an overlay shader "+label.name);
            Require(label.text.All(c=>c=='\n' || c is >= ' ' and <= '~'),"Non-ASCII label "+label.name);
            Require(label.transform.lossyScale.x>0 && label.transform.lossyScale.y>0 && label.transform.lossyScale.z>0,
                "Non-positive label scale.");
            Require(Mathf.Abs(Vector3.Dot(label.transform.forward,Vector3.forward))>.99f,"Unexpected label front direction.");
            var bounds=label.GetComponent<MeshRenderer>().bounds.size;
            float width=label.name=="MC_Status" ? 4.02f : label.name.StartsWith("MC_Role_",StringComparison.Ordinal) ? 2.45f :
                label.name.StartsWith("MC_Status_",StringComparison.Ordinal) || label.name.StartsWith("MC_FarStatus_",StringComparison.Ordinal) ? 5.05f :
                label.name.Contains("ReadyLabel") || label.name.Contains("ReplayLabel") ? 2.10f : 1.70f;
            Debug.Log($"[MagneticCoopArtReview] {label.name} size {bounds}, limit {width}");
            Require(bounds.x<=width && bounds.y<=1.07f,"Label clips its background "+label.name);
        }
        DepthCheck();
        SetHud("WAITING FOR YOUR PARTNER\nCOOP REQUIRES TWO PLAYERS\nCHECKPOINT PROGRESS IS SAVED");
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("[MagneticCoopArtReview] PASS actual code builder, repeat Apply, preserved collider signatures, 3 real floor gaps, 8 eye-level state captures, text bounds and depth occlusion.");
    }

    private static void DepthCheck()
    {
        Frame("09-depth-visible",new Vector3(0,3,3.5f),new Vector3(0,3,6.5f),60);
        int visible=WhitePixels("09-depth-visible");
        var block=GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            block.name="Temporary depth verification blocker";
            block.transform.position=new Vector3(0,3,6.2f);
            block.transform.localScale=new Vector3(5,2,.12f);
            block.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(MagneticCoopArt.Folder+"/Materials/Board.mat");
            Frame("10-depth-occluded",new Vector3(0,3,3.5f),new Vector3(0,3,6.5f),60);
            int hidden=WhitePixels("10-depth-occluded");
            Debug.Log($"[MagneticCoopArtReview] Text depth pixels visible={visible} occluded={hidden}");
            Require(visible>100 && hidden<visible*.02f,"Text remains visible through an opaque blocker.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(block);
        }
    }

    private static int WhitePixels(string name)
    {
        var image=new Texture2D(2,2);
        try
        {
            image.LoadImage(File.ReadAllBytes(Path.Combine(Output,name+".png")));
            var pixels=image.GetPixels32();
            int count=0;
            for(int y=305;y<505;y++)
                for(int x=520;x<920;x++)
                {
                    var pixel=pixels[y*image.width+x];
                    if(pixel.r>230 && pixel.g>230 && pixel.b>230)
                        count++;
                }
            return count;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(image);
        }
    }

    private static void SetHud(string text)
    {
        foreach(string name in new[] {"MC_Status","MC_Status_1","MC_Status_2","MC_Status_3","MC_FarStatus_1","MC_FarStatus_2","MC_FarStatus_3"})
            GameObject.Find(name).GetComponent<TextMesh>().text=text;
    }

    private static void Roles(string first,string second)
    {
        GameObject.Find("MC_Role_1").GetComponent<TextMesh>().text="PLAYER 1 | BRIDGE 1\n"+first+"\nWATCH YOUR PARTNER";
        GameObject.Find("MC_Role_2").GetComponent<TextMesh>().text="PLAYER 2 | BRIDGE 1\n"+second+"\nWATCH YOUR PARTNER";
    }

    private static void State(string marker,string selected)
    {
        foreach(string state in new[] {"Idle","Held","Latched","Paused"})
            GameObject.Find(marker+"_"+state).GetComponent<MeshRenderer>().enabled=state==selected;
    }

    private static void Frame(string name,Vector3 eye,Vector3 target,float fov)
    {
        var camera=new GameObject("Cooperative eye-level camera").AddComponent<Camera>();
        var buffer=RenderTexture.GetTemporary(1440,810,24);
        var png=new Texture2D(1440,810,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        try
        {
            camera.transform.position=eye;
            camera.transform.LookAt(target);
            camera.fieldOfView=fov;
            camera.nearClipPlane=.04f;
            camera.farClipPlane=100;
            camera.targetTexture=buffer;
            camera.Render();
            camera.Render();
            RenderTexture.active=buffer;
            png.ReadPixels(new Rect(0,0,1440,810),0,0);
            File.WriteAllBytes(Path.Combine(Output,name+".png"),png.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            UnityEngine.Object.DestroyImmediate(png);
            RenderTexture.ReleaseTemporary(buffer);
        }
    }

    private static void Require(bool condition,string issue)
    {
        if(!condition)
            throw new InvalidOperationException(issue);
    }
}
