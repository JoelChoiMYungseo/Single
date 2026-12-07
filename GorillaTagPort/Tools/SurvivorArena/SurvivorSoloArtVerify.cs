using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class SurvivorSoloArtVerify
{
    const string ScenePath="Assets/Scenes/SurvivorPort.unity";
    static string Output => Path.Combine(Environment.CurrentDirectory,"ArtOutput");
    static Transform Content => GameObject.Find("MapRoot/SurvivorPortContent").transform;

    public static void Run()
    {
        if (Application.unityVersion!="6000.1.9f1") throw new Exception("Wrong editor version");
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var content=Content;
        var panel=content.Find("HandPanel");
        var label=content.Find("HandPanelLabel");
        panel.localPosition=new Vector3(0,1.4f,4);
        label.localPosition=new Vector3(0,1.4f,4.09f);
        var center=panel.localPosition;
        var scale=panel.localScale;
        string collision=CollisionSignature();
        SurvivorSoloArt.Apply(content);
        SurvivorSoloArt.Apply(content);
        if (CollisionSignature()!=collision || panel.localPosition!=center || panel.localScale!=scale)
            throw new Exception("Apply changed interaction or collision transforms.");
        foreach(var t in content.GetComponentsInChildren<Transform>(true))
            if(t.localScale.x<=0 || t.localScale.y<=0 || t.localScale.z<=0)
                throw new Exception("Nonpositive scale: "+t.name);
        foreach(var text in content.GetComponentsInChildren<TextMesh>(true)
            .Where(t=>t.name.StartsWith("SurvivorSolo") || t.name=="SurvivorStatus" || t.name=="HandPanelLabel"))
        {
            if(text.text.Any(c=>c>127)) throw new Exception("Non-ASCII "+text.name);
            if(text.font.name!="LegacyRuntime") Debug.Log("[SurvivorArt] Font "+text.font.name);
            Debug.Log($"[SurvivorArt] {text.name} position={text.transform.localPosition}, scale={text.transform.localScale}, bounds={text.GetComponent<Renderer>().bounds}");
        }
        Directory.CreateDirectory(Output);
        Capture("01-entry",new Vector3(0,1.62f,.75f),new Vector3(0,1.45f,5.8f));
        Capture("02-green-entry",new Vector3(0,1.62f,1.25f),new Vector3(0,.05f,5.5f));
        var hud=content.Find("SurvivorStatus").GetComponent<TextMesh>();
        hud.text="LEVEL 3  |  HP 3  |  8/8\nABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789\nABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        panel.gameObject.SetActive(true);
        label.gameObject.SetActive(true);
        Capture("03-return-hud",new Vector3(0,1.62f,7.4f),new Vector3(0,2.0f,2));
        Capture("04-result-panel",new Vector3(0,1.62f,5.2f),new Vector3(0,1.4f,4));
        label.GetComponent<TextMesh>().text="SWIPE TO\nREPLAY";
        hud.text="ALL 3 LEVELS CLEAR\nRETURN TO GREEN ENTRY\nSWIPE PANEL TO REPLAY";
        Capture("05-replay",new Vector3(1,1.62f,6),new Vector3(0,1.9f,2.3f));
        Physics.SyncTransforms();
        foreach(float x in new[]{-2f,0f,2f})
            if(Physics.SphereCast(new Vector3(x,.8f,1),.19f,Vector3.forward,out var hit,6))
                throw new Exception("Hand route blocked "+hit.collider.name);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SurvivorArt] PASS ASCII, positive scale, idempotence, marker preservation and collision signature. Screenshots in "+Output);
    }

    static string CollisionSignature() => string.Join("|",Content.GetComponentsInChildren<Collider>(true)
        .OrderBy(c=>c.name).Select(c=>$"{c.name}:{c.transform.position}:{c.transform.lossyScale}:{c.GetType().Name}"));

    static void Capture(string name,Vector3 position,Vector3 target)
    {
        var obj=new GameObject("QA Camera",typeof(Camera));
        var camera=obj.GetComponent<Camera>();
        obj.transform.position=position;
        obj.transform.LookAt(target);
        camera.fieldOfView=61;
        camera.nearClipPlane=.05f;
        var rt=new RenderTexture(1600,900,24){antiAliasing=4};
        var texture=new Texture2D(1600,900,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        camera.targetTexture=rt;
        camera.Render();
        RenderTexture.active=rt;
        texture.ReadPixels(new Rect(0,0,1600,900),0,0);
        File.WriteAllBytes(Path.Combine(Output,name+".png"),texture.EncodeToPNG());
        RenderTexture.active=previous;
        Object.DestroyImmediate(obj);
        Object.DestroyImmediate(texture);
        Object.DestroyImmediate(rt);
    }
}

