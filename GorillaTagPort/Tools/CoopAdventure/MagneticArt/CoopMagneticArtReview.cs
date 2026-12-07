using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CoopMagneticArtReview
{
    private static readonly string Output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Exports/CoopMagneticArt"));
    private static Transform bridgeZone;
    private static Transform exitZone;

    public static void Build()
    {
        if (Application.unityVersion != "6000.1.9f1" || !Application.dataPath.Replace('\','/').EndsWith("/CoopMagneticArtVerify/Assets"))
            throw new InvalidOperationException("Use the dedicated CoopMagneticArtVerify project and Unity 6000.1.9f1.");
        ShaderUtil.allowAsyncCompilation = false;
        Directory.CreateDirectory(Output);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        RenderSettings.ambientLight = Color.white;
        var entry = new GameObject("CoopEntranceContent").transform;
        CoopMagneticArt.ApplyEntrance(entry);
        bridgeZone = new GameObject("CoopMagneticContent").transform;
        bridgeZone.position = new Vector3(0,0,8);
        exitZone = new GameObject("CoopExitContent").transform;
        exitZone.position = new Vector3(0,0,70);
        CoopMagneticBuilder.Build(bridgeZone);
        CoopMagneticExitBuilder.Build(exitZone);
        string before = Signature();
        CoopMagneticArt.Apply(bridgeZone);
        CoopMagneticArt.ApplyExit(exitZone);
        CoopMagneticArt.Apply(bridgeZone);
        CoopMagneticArt.ApplyExit(exitZone);
        Require(before == Signature(),"Art changed marker/collider transforms or sizes.");
        Require(bridgeZone.GetComponentsInChildren<Transform>(true).Count(x => x.name=="CoopMagneticEnvironmentArt")==1,"Duplicate environment art.");
        Require(!GameObject.Find("CoopMagneticNearControl_Held").GetComponent<MeshRenderer>().enabled,"Held visual should begin hidden.");
        CheckBridge("CoopMagneticBridge",13,19);
        CheckBridge("CoopFinalBridge",74,76);
        Require(PhysicsRayToControl("CoopMagneticNearControl"),"Near contact surface not aligned.");
        Require(PhysicsRayToControl("CoopMagneticFarControl"),"Far contact surface not aligned.");

        SetState("CoopMagneticNearControl","Idle");
        SetState("CoopMagneticFarControl","Idle");
        GameObject.Find("CoopMagneticBridge").GetComponent<MeshRenderer>().enabled = false;
        Frame("01-entrance",new Vector3(0,1.47f,1.3f),new Vector3(0,1.8f,9),64);
        Frame("02-waiting",new Vector3(-1.3f,1.47f,9.3f),new Vector3(.7f,1.05f,21),68);
        GameObject.Find("CoopMagneticBridge").GetComponent<MeshRenderer>().enabled = true;
        SetState("CoopMagneticNearControl","Held");
        Frame("03-near-holds",new Vector3(-2.8f,1.47f,8.9f),new Vector3(.7f,1.05f,21),72);
        Frame("04-partner-crossing",new Vector3(0,1.47f,16),new Vector3(2.4f,1.2f,24),66);
        SetState("CoopMagneticNearControl","Latched");
        SetState("CoopMagneticFarControl","Held");
        Frame("05-far-holds",new Vector3(2.9f,1.47f,25.2f),new Vector3(-1.3f,1.08f,12),72);
        SetState("CoopMagneticFarControl","Latched");
        Frame("06-complete",new Vector3(.6f,1.47f,10.2f),new Vector3(0,.8f,24),66);
        GameObject.Find("CoopFinalBridge").GetComponent<MeshRenderer>().enabled=true;
        SetState("CoopFinalNearControl","Held");
        Frame("07-final-passage",new Vector3(-2.6f,1.47f,71),new Vector3(1.1f,1.0f,78),68);
        EditorSceneManager.SaveScene(scene,CoopMagneticArt.Folder + "/Preview.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("[CoopMagneticArt] PASS marker/collider parity, repeat apply, two deck extents, contact rays and 7 eye-level captures.");
    }

    private static void Markers(Transform parent, string prefix, float bridgeCenterZ, float length, float farZ)
    {
        Block(parent,prefix+"Bridge",new Vector3(0,-.15f,bridgeCenterZ),new Vector3(2.6f,.3f,length));
        Block(parent,prefix+"NearControl",new Vector3(-3,1.2f,2),new Vector3(.9f,.7f,.16f));
        Block(parent,prefix+"FarControl",new Vector3(3,1.2f,farZ),new Vector3(.9f,.7f,.16f));
        Block(parent,prefix+"Retry",new Vector3(-4.5f,1.2f,1),new Vector3(.9f,.7f,.16f));
        var status = new GameObject(prefix+"Status").transform;
        status.SetParent(parent,false);
        status.localPosition = new Vector3(0,2.5f,2);
    }

    private static void Block(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition = center;
        obj.GetComponent<BoxCollider>().size = size;
        // Colliders use metre dimensions while all marker transforms remain unit scale.
        obj.GetComponent<MeshRenderer>().enabled = false;
    }

    private static string Signature() => string.Join("\n",new[] {bridgeZone,exitZone}
        .SelectMany(root=>root.GetComponentsInChildren<BoxCollider>())
        .OrderBy(c=>c.name).Select(c=>$"{c.name}|{c.transform.position:F4}|{c.transform.localScale:F4}|{c.center:F4}|{c.size:F4}"));

    private static void CheckBridge(string name, float near, float far)
    {
        var bridge = GameObject.Find(name);
        var bounds = bridge.GetComponent<MeshRenderer>().bounds;
        Debug.Log($"[CoopMagneticArt] {name} render bounds {bounds}");
        Require(Mathf.Abs(bounds.max.y-.036f)<.04f && Mathf.Abs(bounds.min.z-near)<.01f && Mathf.Abs(bounds.max.z-far)<.01f,
            "Deck art does not match the intended top or span.");
        Require(Mathf.Abs(bridge.GetComponent<BoxCollider>().bounds.max.y)<.001f,"Code deck collider top changed.");
    }

    private static bool PhysicsRayToControl(string name)
    {
        Physics.SyncTransforms();
        var marker=GameObject.Find(name).transform;
        return Physics.Raycast(marker.position+Vector3.back,.8f*Vector3.forward,out var hit,2,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide) && hit.collider.name==name;
    }

    private static void SetState(string prefix, string selected)
    {
        foreach(var state in new[] {"Idle","Held","Latched","Paused"})
            GameObject.Find(prefix+"_"+state).GetComponent<MeshRenderer>().enabled=state==selected;
    }

    private static void Frame(string name,Vector3 eye,Vector3 target,float fov)
    {
        var camera=new GameObject("Capture camera").AddComponent<Camera>();
        var buffer=RenderTexture.GetTemporary(1440,810,24);
        var image=new Texture2D(1440,810,TextureFormat.RGB24,false);
        var old=RenderTexture.active;
        try
        {
            camera.transform.position=eye;
            camera.transform.LookAt(target);
            camera.fieldOfView=fov;
            camera.nearClipPlane=.04f;
            camera.farClipPlane=100;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.055f,.12f,.13f);
            camera.targetTexture=buffer;
            camera.Render();
            camera.Render();
            RenderTexture.active=buffer;
            image.ReadPixels(new Rect(0,0,1440,810),0,0);
            File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=old;
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            UnityEngine.Object.DestroyImmediate(image);
            RenderTexture.ReleaseTemporary(buffer);
        }
    }

    private static void Require(bool value,string issue)
    {
        if(!value)
            throw new InvalidOperationException(issue);
    }
}
