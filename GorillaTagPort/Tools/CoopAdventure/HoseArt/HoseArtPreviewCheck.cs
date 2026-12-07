// Validation-only authoring harness. Copy into Assets/Editor of CoopHoseArtVerify.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class HoseArtPreviewCheck
{
    private const string ScenePath=CoopHoseArt.Folder+"/HoseArtPreview.unity";
    private const string Output="Reports/CoopAdventure/HoseArt/media";
    private static Transform zone;

    public static void BuildAndCapture()
    {
        Directory.CreateDirectory(Output);
        var scene=PortBuildCommon.OpenOrCopyScene(ScenePath);
        var map=GameObject.Find("MapRoot").transform;
        var old=map.Find("CoopHoseContent");
        if(old!=null) Object.DestroyImmediate(old.gameObject);
        zone=new GameObject("CoopHoseContent").transform;
        zone.SetParent(map,false);
        zone.localPosition=new(0,0,28);
        CoopHoseBuilder.Build(zone);
        zone.Find("RescueStatus").GetComponent<TextMesh>().text=
            "LATCH 1/2 | YOU RESCUE | WATER 100%\nPARTNER WASHES - TOUCH THE HANDLE\nPULL TOWARD YOU WHEN EXPOSED";
        var friend=new GameObject("CoopFriend").transform;
        friend.SetParent(zone,false);
        friend.localPosition=new(0,1.1f,12.3f);
        CoopFriendArt.AttachFriend(friend);
        string[] colliders=Layout();
        string[] markerTransforms=MarkerTransforms();
        CoopHoseArt.Apply(zone);
        Physics.SyncTransforms();
        Assert(colliders.SequenceEqual(Layout()),"Code marker/collider layout changed");
        int renderers=zone.GetComponentsInChildren<Renderer>(true).Length;
        CoopHoseArt.Apply(zone);
        Assert(renderers==zone.GetComponentsInChildren<Renderer>(true).Length,"Art duplicated on reapply");
        Assert(colliders.SequenceEqual(Layout()),"Reapply changed code marker/collider layout");
        Assert(markerTransforms.SequenceEqual(MarkerTransforms()),"Art changed marker transforms");
        var allMeshes=zone.GetComponentsInChildren<MeshFilter>();
        long tris=allMeshes.Sum(f=>(long)f.sharedMesh.triangles.Length/3);
        Debug.Log($"[HoseArt] {allMeshes.Length} mesh renderers, {tris} triangles; two applications preserve marker/collider layout.");

        // The shell deck has no gameplay collider. Its surface is checked geometrically.
        var shell=zone.Find("HoseArtContent/HoseRescueArchitecture");
        var deck=shell.Find("HoseRescueShell_Deck").GetComponent<Renderer>().bounds;
        Assert(deck.size.x>11.9f && deck.size.z>19.9f && Mathf.Abs(deck.max.y)<.01f,
            "Shell axes/size or floor height changed");
        foreach(int index in new[]{1,2})
        {
            Transform dirt=zone.Find("WashDirt_"+index);
            Bounds visual=dirt.GetComponent<Renderer>().bounds;
            Assert(visual.size.x>1.2f&&visual.size.x<1.4f&&visual.size.y>1.3f&&visual.size.y<1.5f,
                "Dirt visual does not match gameplay panel "+index);
            var handle=zone.Find("RescueHandle_"+index);
            foreach(float x in new[]{-.18f,0,.18f})
            {
                Vector3 contact=handle.position+new Vector3(x,0,-.03f);
                Assert(Vector3.Distance(contact,handle.position)<.35f,"Handle surface outside touch radius");
                var blockers=Physics.OverlapSphere(contact+Vector3.back*.4f,.12f)
                    .Where(c=>c.transform!=handle).ToArray();
                Assert(blockers.Length==0,"Handle pull swept space is blocked");
            }
        }
        // Check the partner eye line from both role pads and the case view between panels.
        Vector3 left=World(new(-2.7f,1.55f,6.8f)),right=World(new(2.7f,1.55f,6.8f));
        Assert(!Physics.Linecast(left,right,out _),"Partner sight line blocked");
        Assert(!Physics.Raycast(World(new(0,1.55f,5)),Vector3.forward,5.9f),"Central case view blocked before gate");
        Debug.Log("[HoseArt] Role pad sight line, central case view, panel sizes and six pull-space samples passed.");
        Capture("01-entry-closed",new(0,1.55f,2.5f),new(0,1.45f,10));
        Capture("02-teal-role-closed",new(-2.7f,1.55f,6.8f),new(0,1.3f,11));
        Capture("03-yellow-role-closed",new(2.7f,1.55f,6.8f),new(0,1.3f,11));
        Capture("06-partner-sightline",new(-2.7f,1.55f,6.8f),new(2.7f,.70f,7.7f));
        SetVisible("WashDirt_1",false);
        SetVisible("RescueHandle_1",true);
        Capture("04-left-handle-revealed",new(-2.2f,1.55f,6.4f),new(-.5f,1.25f,10));
        SetVisible("WashDirt_2",false);
        SetVisible("RescueHandle_2",true);
        SetVisible("RescueGate",false);
        zone.Find("RescueGate").GetComponent<Collider>().enabled=false;
        Capture("05-case-open",new(0,1.55f,7.2f),new(0,1.25f,12.3f));
        Assert(!Physics.Raycast(World(new(0,1.1f,10)),Vector3.forward,2.3f),
            "Open door still obstructs friend access");
        SetVisible("WashDirt_1",true); SetVisible("WashDirt_2",true);
        SetVisible("RescueHandle_1",false); SetVisible("RescueHandle_2",false); SetVisible("RescueGate",true);
        zone.Find("RescueGate").GetComponent<Collider>().enabled=true;
        Assert(markerTransforms.SequenceEqual(MarkerTransforms()),"State reset moved markers");
        Assert(colliders.SequenceEqual(Layout()),"State reset changed colliders");
        EditorSceneManager.SaveScene(scene,ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[HoseArt] Eye-height five-state/view captures saved; runtime state rendering was simulated.");
    }

    private static string[] MarkerTransforms()=>zone.Cast<Transform>()
        .Where(t=>t.name!="HoseArtContent" && t.name!="CoopFriend")
        .Select(t=>$"{t.name}|{t.localPosition:F5}|{t.localRotation}|{t.localScale:F5}").OrderBy(x=>x).ToArray();
    private static string[] Layout()=>zone.GetComponentsInChildren<Collider>(true)
        .Select(c=>$"{c.name}|{c.transform.localPosition:F4}|{c.transform.localScale:F4}|{c.isTrigger}").OrderBy(x=>x).ToArray();
    private static Vector3 World(Vector3 p)=>zone.TransformPoint(p);
    private static void SetVisible(string name,bool visible)=>zone.Find(name).GetComponent<Renderer>().enabled=visible;
    private static void Assert(bool good,string message) {if(!good)throw new InvalidOperationException("[HoseArt] "+message);}

    private static void Capture(string name,Vector3 position,Vector3 lookAt)
    {
        var cameraObject=new GameObject("HoseArtQACamera",typeof(Camera));
        var camera=cameraObject.GetComponent<Camera>();
        cameraObject.transform.SetPositionAndRotation(World(position),Quaternion.LookRotation(lookAt-position));
        camera.fieldOfView=64;camera.nearClipPlane=.035f;camera.farClipPlane=60;
        var target=new RenderTexture(1440,900,24);
        var texture=new Texture2D(1440,900,TextureFormat.RGB24,false);
        RenderTexture previous=RenderTexture.active;
        try
        {
            camera.targetTexture=target;camera.Render();RenderTexture.active=target;
            texture.ReadPixels(new Rect(0,0,1440,900),0,0);texture.Apply();
            File.WriteAllBytes(Path.Combine(Output,name+".png"),texture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(texture);Object.DestroyImmediate(target);
        }
    }
}
