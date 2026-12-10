using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class SurvivorDuoArtVerify
{
    static string Output=>Path.Combine(Environment.CurrentDirectory,"DuoArtOutput");
    static Transform Content=>GameObject.Find("MapRoot/SurvivorPortContent").transform;

    public static void Run()
    {
        if(Application.unityVersion!="6000.1.9f1") throw new Exception("Wrong Unity");
        SurvivorDuoRelease.PrepareScene();
        var content=Content;
        var panel=content.Find("HandPanel");
        var label=content.Find("HandPanelLabel");
        panel.localPosition=new Vector3(0,1.4f,4);
        label.localPosition=new Vector3(0,1.4f,4.09f);
        var position=panel.localPosition;
        var scale=panel.localScale;
        string collisions=CollisionSignature();
        SurvivorDuoArt.Apply(content);
        SurvivorDuoArt.Apply(content);
        panel.GetComponent<Renderer>().enabled=false;
        label.GetComponent<Renderer>().enabled=false;
        if(CollisionSignature()!=collisions || panel.localPosition!=position || panel.localScale!=scale)
            throw new Exception("Collider or panel marker contract changed.");
        if(content.Find("SurvivorDuoGuides").GetComponentsInChildren<Collider>().Length>0)
            throw new Exception("Guide art adds colliders.");
        var guardRing=content.Find("SurvivorDuoGuides/GuardRadius1_8");
        var ringBounds=guardRing.GetComponent<MeshFilter>().sharedMesh.bounds;
        if(guardRing.localPosition!=new Vector3(-3,0,10) ||
            Mathf.Abs(ringBounds.size.x-3.6f)>.001f || Mathf.Abs(ringBounds.size.z-3.6f)>.001f)
            throw new Exception("Guard circle does not match the radius1.8 contract.");
        foreach(string name in new[]{"SurvivorRescue_1","SurvivorRescue_2"})
        {
            var marker=content.Find(name);
            if(marker==null || marker.GetComponentsInChildren<Renderer>(true).Length!=1 ||
                marker.GetComponentsInChildren<Collider>(true).Length!=0 ||
                marker.localPosition.y>=0 || marker.GetComponent<MeshFilter>().sharedMesh==null)
                throw new Exception("Invalid hidden single-renderer rescue marker "+name);
        }
        foreach(var transform in content.GetComponentsInChildren<Transform>(true))
            if(transform.localScale.x<=0 || transform.localScale.y<=0 || transform.localScale.z<=0)
                throw new Exception("Nonpositive scale "+transform.name);
        var labels=content.GetComponentsInChildren<TextMesh>(true)
            .Where(t=>t.name.StartsWith("Duo")||t.name=="SurvivorStatus"||t.name=="HandPanelLabel"||t.name=="EntryInstruction").ToArray();
        foreach(var text in labels)
        {
            if(text.text.Any(c=>c>127)) throw new Exception("Unsupported character "+text.name);
            if(text.text.Split('\n').Any(line=>line.Length>36)) throw new Exception("Overlong tutorial "+text.name);
            text.font.RequestCharactersInTexture(text.text,text.fontSize);
            var material=text.GetComponent<Renderer>().sharedMaterial;
            if(material.shader.name!="GUI/Depth Text Shader")
                throw new Exception("Wrong depth font shader "+text.name);
        }
        var depth=AssetDatabase.LoadAssetAtPath<Material>(SurvivorDuoArt.Folder+"DepthFont.mat");
        string shaderPath=AssetDatabase.GetAssetPath(depth.shader);
        Debug.Log("[SurvivorDuoArt] FontMaterial="+AssetDatabase.GetAssetPath(depth)+
            " materialGuid="+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(depth))+
            " shaderName="+depth.shader.name+" shaderPath="+shaderPath+
            " shaderGuid="+AssetDatabase.AssetPathToGUID(shaderPath));
        Directory.CreateDirectory(Output);
        Capture("01-two-player-entry",new Vector3(0,1.62f,.75f),new Vector3(0,1.65f,5.8f));
        Capture("02-defender-circle",new Vector3(-3,1.62f,7),new Vector3(-3,.25f,11));
        var status=content.Find("SurvivorStatus").GetComponent<TextMesh>();
        status.text="GUARD  |  WAVE 1  |  HP 3\nRAISE BOTH HANDS IN GREEN CIRCLE\nPARTNER: STRIKE THE GOLD ENEMY";
        panel.gameObject.SetActive(false);
        label.gameObject.SetActive(false);
        Capture("03-guard-status",new Vector3(0,1.62f,7.2f),new Vector3(0,2.25f,1.75f));
        status.text="STRIKER  |  WAVE 2  |  HP 3\nSWING RIGHT HAND AT GOLD ENEMY\nPARTNER: HOLD THE GUARD CIRCLE";
        Capture("04-striker-status",new Vector3(0,1.62f,7.2f),new Vector3(0,2.25f,1.75f));
        status.text="WAITING FOR PARTNER\nTWO PLAYERS REQUIRED\nPRACTICE UNTIL PARTNER ARRIVES";
        Capture("05-partner-wait",new Vector3(0,1.62f,6.5f),new Vector3(0,2.25f,1.75f));
        status.text=new string('W',36)+"\n"+new string('W',36)+"\n"+new string('W',36);
        Capture("06-max-hud",new Vector3(0,1.62f,7.2f),new Vector3(0,2.25f,1.75f));
        var bounds=status.GetComponent<Renderer>().bounds;
        if(bounds.size.x>5.3f||bounds.size.y>1.10f) throw new Exception("HUD exceeds background "+bounds);
        panel.gameObject.SetActive(true);
        label.gameObject.SetActive(true);
        panel.GetComponent<Renderer>().enabled=true;
        label.GetComponent<Renderer>().enabled=true;
        Capture("07-result-panel",new Vector3(0,1.62f,5.2f),new Vector3(0,1.4f,4));
        var panelBounds=label.GetComponent<Renderer>().bounds;
        if(panelBounds.size.x>.64f||panelBounds.size.y>.45f) throw new Exception("Panel text exceeds plate "+panelBounds);
        var rescue=content.Find("SurvivorRescue_1");
        rescue.localPosition=new Vector3(-2,1.6f,11);
        status.text="PARTNER DOWN\nWITHIN 2M, HOLD HANDS TOGETHER\nHOLD FOR 1.5 SECONDS";
        Capture("08-rescue",new Vector3(0,1.62f,8),new Vector3(-3,1.5f,11));
        Capture("09-rescue-side",new Vector3(.1f,1.62f,11),new Vector3(-2,1.6f,11));
        foreach(var text in labels)
            Debug.Log($"[SurvivorDuoArt] {text.name} position={text.transform.localPosition} yaw={text.transform.localEulerAngles.y} scale={text.transform.localScale} bounds={text.GetComponent<Renderer>().bounds}");
        // Visual state staging is deliberately left unsaved.
        Debug.Log("[SurvivorDuoArt] PASS idempotence, collision/marker preservation, radius1.8, two hidden single-renderer rescue markers, ASCII<=36, positive scales and HUD/panel width. Capture states are staged editor views.");
    }
    static string CollisionSignature()=>string.Join("|",Content.GetComponentsInChildren<Collider>(true).OrderBy(c=>c.name)
        .Select(c=>$"{c.name}:{c.transform.position}:{c.transform.lossyScale}:{c.GetType().Name}"));
    static void Capture(string name,Vector3 position,Vector3 target)
    {
        var obj=new GameObject("QA Camera",typeof(Camera));
        var camera=obj.GetComponent<Camera>();
        obj.transform.position=position;obj.transform.LookAt(target);
        camera.fieldOfView=61;camera.nearClipPlane=.05f;
        var rt=new RenderTexture(1600,900,24){antiAliasing=4};
        var texture=new Texture2D(1600,900,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
        texture.ReadPixels(new Rect(0,0,1600,900),0,0);
        File.WriteAllBytes(Path.Combine(Output,name+".png"),texture.EncodeToPNG());
        RenderTexture.active=previous;
        Object.DestroyImmediate(obj);Object.DestroyImmediate(texture);Object.DestroyImmediate(rt);
    }
}

