using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MagneticSoloArtReview
{
    private static readonly string Output=Path.Combine(Application.dataPath,"../Exports/MagneticSoloArt");
    public static void Run()
    {
        if (Application.unityVersion!="6000.1.9f1" ||
            !Application.dataPath.Replace(Path.DirectorySeparatorChar,'/').EndsWith("/.codex/MagneticArtVerify/Assets",StringComparison.Ordinal))
            throw new InvalidOperationException("Use .codex/MagneticArtVerify with Unity 6000.1.9f1.");
        Directory.CreateDirectory(Output);
        ShaderUtil.allowAsyncCompilation=false;
        EditorSceneManager.OpenScene("Assets/Scenes/MagneticPort.unity");
        var content=GameObject.Find("MagneticPortContent").transform;
        Physics.SyncTransforms();
        string before=CollisionSignature(content);
        var markerNames=new[] {"MetalGate_0","MetalGate_1","MetalGate_2","GravityZone_0","GravityZone_1",
            "GravityZone_2","PortOrigin","HandPanel","HandPanelLabel"};
        string markers=MarkerSignature(content,markerNames);
        MagneticSoloArt.Apply(content);
        MagneticSoloArt.Apply(content);
        Physics.SyncTransforms();
        Require(before==CollisionSignature(content),"Collision geometry changed.");
        Require(markers==MarkerSignature(content,markerNames),"Interaction marker transforms changed.");
        Require(content.GetComponentsInChildren<Transform>(true).Count(t=>t.name==MagneticSoloArt.RootName)==1,
            "Repeated Apply created duplicate solo roots.");
        Require(content.Find(MagneticSoloArt.RootName).GetComponentsInChildren<Collider>().Length==0,
            "Solo guidance introduced a collider.");
        foreach(var transform in content.Find(MagneticSoloArt.RootName).GetComponentsInChildren<Transform>())
            Require(transform.localScale.x>0 && transform.localScale.y>0 && transform.localScale.z>0,"Non-positive art scale.");

        var hud=content.Find("MagneticStatus").GetComponent<TextMesh>();
        hud.text="MAGNETIC SOLO | LEVEL 1 OF 3\nAIM EITHER HAND AT METAL\nPULL BACK / PUSH FORWARD";
        Frame("01-entry",new Vector3(0,1.47f,1.25f),new Vector3(0,1.8f,8),64);
        Frame("02-start-and-howto",new Vector3(0,1.47f,2.3f),new Vector3(0,1.9f,6.2f),72);
        Frame("03-metal-one",new Vector3(.1f,1.47f,11.2f),new Vector3(-1.2f,1.8f,18),60);
        Frame("04-metal-two",new Vector3(0,1.47f,25),new Vector3(1.2f,1.8f,31),60);
        Frame("05-metal-three",new Vector3(0,1.47f,38),new Vector3(-1.2f,1.8f,44),60);
        Frame("06-green-exit",new Vector3(0,1.47f,51.1f),new Vector3(0,1.75f,55.8f),60);
        hud.text="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789\nABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789\nABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        Frame("07-hud-max-width",new Vector3(0,1.47f,4.8f),new Vector3(0,2.71f,8.22f),72);
        var bounds=hud.GetComponent<MeshRenderer>().bounds;
        Debug.Log($"[MagneticSoloArt] HUD36x3 bounds {bounds.size}, at {hud.transform.position}, scale {hud.transform.localScale}, charSize {hud.characterSize}");
        Require(bounds.size.x<=5.20f && bounds.size.y<=1.05f,"HUD exceeds safe panel content bounds.");

        foreach(var label in content.GetComponentsInChildren<TextMesh>())
        {
            if (!label.name.StartsWith("MagneticSolo",StringComparison.Ordinal) && label!=hud)
                continue;
            Require(label.font,"Missing explicit font on "+label.name);
            Require(Vector3.Dot(label.transform.forward,Vector3.forward)>.99f,"Unexpected front direction "+label.name);
            Require(label.text.All(character=>character=='\n' || character is >= ' ' and <= '~'),"Non-ASCII text "+label.name);
            label.font.RequestCharactersInTexture(label.text,label.fontSize,FontStyle.Normal);
            foreach(char character in label.text.Where(character=>character!='\n' && character!=' '))
                Require(label.font.HasCharacter(character),"Unsupported font glyph on "+label.name);
            Debug.Log($"[MagneticSoloArt] Label {label.name}, bounds={label.GetComponent<MeshRenderer>().bounds.size}, scale={label.transform.localScale}");
        }
        hud.text="METAL GOAL NOT MET\nUSE 1 DIFFERENT METAL PLATE\nTHEN ENTER THE GREEN EXIT";
        Frame("08-exit-blocked-hud",new Vector3(0,1.47f,4.8f),new Vector3(0,2.71f,8.22f),72);
        hud.text="LEVEL CLEAR\nSWEEP THE GREEN PANEL\nNEXT LEVEL / RESTART";
        Frame("09-clear-instruction",new Vector3(0,1.47f,4.8f),new Vector3(0,2.71f,8.22f),72);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("[MagneticSoloArt] PASS repeated Apply, collider/marker parity, ASCII/font/front/positive scale and 9 eye-level captures.");
    }

    private static string CollisionSignature(Transform parent)=>string.Join("\n",
        parent.GetComponentsInChildren<Collider>().OrderBy(c=>c.name)
            .Select(c=>$"{c.name}|{c.isTrigger}|{c.bounds.center:F4}|{c.bounds.size:F4}"));

    private static string MarkerSignature(Transform parent,string[] names)=>string.Join("\n",
        names.Select(name=>parent.Find(name)).Select(t=>$"{t.name}|{t.localPosition:F4}|{t.localRotation:F4}|{t.localScale:F4}"));

    private static void Frame(string name,Vector3 eye,Vector3 target,float fov)
    {
        var camera=new GameObject("Solo eye-level capture").AddComponent<Camera>();
        var buffer=RenderTexture.GetTemporary(1440,810,24);
        var png=new Texture2D(1440,810,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        try
        {
            camera.transform.position=eye;
            camera.transform.LookAt(target);
            camera.fieldOfView=fov;
            camera.nearClipPlane=.05f;
            camera.farClipPlane=90;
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

    private static void Require(bool value,string issue)
    {
        if(!value)
            throw new InvalidOperationException(issue);
    }
}
