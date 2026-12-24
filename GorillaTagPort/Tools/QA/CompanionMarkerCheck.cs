using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CompanionMarkerCheck
{
    public static void Run()
    {
        if (Application.unityVersion!="6000.1.9f1") throw new InvalidOperationException("Pinned editor required.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var content=new GameObject("CompanionFixture").transform;
        CompanionMarkers.Build(content);
        CompanionMarkers.Build(content);
        if(content.childCount!=1 || content.GetComponentsInChildren<Collider>(true).Length!=0)
            throw new InvalidOperationException("Companion duplicate root or unwanted collider.");
        var root=content.Find("PracticeCompanion");
        string[] names={"CompanionBody","CompanionLeftHand","CompanionRightHand","CompanionStatus"};
        foreach(string name in names)
        {
            var go=root.Find(name);
            if(!go || go.GetComponent<Renderer>()==null || go.GetComponent<Renderer>().enabled)
                throw new InvalidOperationException("Missing/visible initial marker: "+name);
            if(go.localScale.x<=0||go.localScale.y<=0||go.localScale.z<=0)
                throw new InvalidOperationException("Invalid scale: "+name);
        }
        var label=root.Find("CompanionStatus").GetComponent<TextMesh>();
        if(!label.font || label.GetComponent<Renderer>().sharedMaterial.shader.name!="GUI/Depth Text Shader")
            throw new InvalidOperationException("Missing depth font.");
        label.text=new string('W',36)+"\n"+new string('W',36)+"\n"+new string('W',36);
        foreach(char c in label.text.Where(c=>!char.IsWhiteSpace(c)))
            if(!label.font.HasCharacter(c)) throw new InvalidOperationException("Missing glyph.");
        var worst=label.GetComponent<Renderer>().bounds.size;
        if(worst.x>3.2f || worst.y>1.5f) throw new InvalidOperationException("Bot label exceeds readable footprint: "+worst);
        label.text="SOLO + BOT\nPARTNER\nHOLDING SAFETY PAD";
        root.Find("CompanionBody").position=new Vector3(0,1.2f,0);
        root.Find("CompanionLeftHand").position=new Vector3(-.35f,1.2f,-.25f);
        root.Find("CompanionRightHand").position=new Vector3(.35f,1.2f,-.25f);
        root.Find("CompanionStatus").position=new Vector3(0,2.2f,0);
        foreach(var renderer in root.GetComponentsInChildren<Renderer>()) renderer.enabled=true;
        var camera=new GameObject("CompanionReviewCamera",typeof(Camera)).GetComponent<Camera>();
        camera.transform.position=new Vector3(0,1.67f,-4);
        camera.transform.LookAt(new Vector3(0,1.55f,0));
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.045f,.065f);
        camera.nearClipPlane=.05f;
        var light=new GameObject("ReviewLight",typeof(Light)).GetComponent<Light>();
        light.type=LightType.Directional;light.intensity=1.2f;light.transform.rotation=Quaternion.Euler(35,-25,0);
        string output=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Reports/Companion");
        Directory.CreateDirectory(output);
        var target=new RenderTexture(960,720,24);camera.targetTexture=target;camera.Render();
        var old=RenderTexture.active;RenderTexture.active=target;
        var pixels=new Texture2D(960,720,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,960,720),0,0);pixels.Apply();
        File.WriteAllBytes(Path.Combine(output,"companion.png"),pixels.EncodeToPNG());
        RenderTexture.active=old;camera.targetTexture=null;
        UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(pixels);
        Debug.Log("[COMPANION QA] PASS repeated root, 0 colliders, 4 hidden renderers, positive scales, depth font, 36x3 glyph bounds "+worst);
    }
}
