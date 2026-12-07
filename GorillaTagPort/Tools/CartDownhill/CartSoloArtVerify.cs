using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CartSoloArtVerify
{
    private static string Output => Path.Combine(Path.GetDirectoryName(Application.dataPath), "ArtMedia");

    public static void Run()
    {
        Directory.CreateDirectory(Output);
        CartPortBuilder.Build();
        var content = GameObject.Find("CartPortContent").transform;
        foreach (var child in content.Cast<Transform>().ToArray())
            if (child.name.StartsWith("CartStart_") || child.name.StartsWith("CartReady") ||
                child.name.StartsWith("CartSlot_") || child.name.StartsWith("HoverboardDispenser_"))
                Object.DestroyImmediate(child.gameObject);
        content.Find("HoverboardDispenser").localPosition = new Vector3(1.6f,8.7f,6);
        var panel = PortBuildCommon.Cube(content, "CartStartPanel", new Vector3(0,9,7.5f),
            new Vector3(.7f,.5f,.12f), content.Find("HandPanel").GetComponent<Renderer>().sharedMaterial);
        panel.GetComponent<BoxCollider>().isTrigger = true;
        PortBuildCommon.Text(content,"CartStartLabel","SWIPE TO\nSTART",new Vector3(0,9,7.429f));
        PortBuildCommon.Text(content,"CartTopStatus","",new Vector3(0,10,10));
        PortBuildCommon.Text(content,"CartFinishStatus","",new Vector3(0,2,70));
        var baseline = Interactions(content);
        CartSoloArt.Apply(content);
        Require(Interactions(content).SequenceEqual(baseline), "Art changed interaction transforms/colliders.");
        CartSoloArt.Apply(content);
        Require(Interactions(content).SequenceEqual(baseline), "Reapply changed gameplay.");
        Require(content.Cast<Transform>().Count(t=>t.name=="CartSoloGuidance")==1,"Duplicate art roots.");
        Require(content.Find("CartSoloGuidance").GetComponentsInChildren<Collider>().Length==0,"Visual collider.");
        foreach (var t in content.GetComponentsInChildren<Transform>())
            Require(t.localScale.x>0 && t.localScale.y>0 && t.localScale.z>0,"Nonpositive scale "+t.name);
        foreach (var name in new[]{"CartStatus","CartTopStatus","CartFinishStatus"})
        {
            var label = content.Find(name).GetComponent<TextMesh>();
            string current = label.text;
            label.text = new string('W',36)+"\n"+new string('W',36)+"\n"+new string('W',36);
            var renderer = label.GetComponent<Renderer>();
            var size = renderer.localBounds.size * label.transform.localScale.x;
            float width = name=="CartStatus" ? 4.18f : 3.18f;
            Require(size.x <= width+.02f && size.y<=.66f && size.y>.05f,"Text overflow "+name+" "+size);
            Require(label.font.name=="LegacyRuntime","Wrong font "+name);
            Debug.Log($"[CartSoloArt] {name} sample={size} scale={label.transform.localScale} position={label.transform.localPosition}");
            label.text=current;
        }
        foreach (var text in content.Find("CartSoloGuidance").GetComponentsInChildren<TextMesh>())
        {
            Require(text.text.All(c=>c=='\n' || c>=' '&&c<='~'),"Non-ASCII "+text.name);
            Require(text.font.HasCharacter('S') && text.font.HasCharacter('0'),"Glyph missing "+text.name);
            Debug.Log($"[CartSoloArt] {text.name} bounds={text.GetComponent<Renderer>().localBounds.size * text.transform.localScale.x}");
        }
        Physics.SyncTransforms();
        Require(!Physics.CheckSphere(new Vector3(0,8.8f,6),.35f,~0,QueryTriggerInteraction.Ignore),"Spawn collision.");
        var camera = new GameObject("Cart Art Verify Camera").AddComponent<Camera>();
        camera.fieldOfView=67;
        camera.nearClipPlane=.06f;
        camera.farClipPlane=400;
        Frame(camera,"01-entry",new Vector3(0,1.65f,.85f),new Vector3(0,1.5f,4.5f));
        Frame(camera,"02-ready",new Vector3(0,9.87f,6),new Vector3(.2f,9.53f,8.3f));
        Frame(camera,"03-top-status",new Vector3(0,9.87f,6),new Vector3(-4.4f,10.15f,8.9f));
        Frame(camera,"04-pickup",new Vector3(.45f,9.87f,5.2f),new Vector3(1.6f,9.2f,6.4f));
        Frame(camera,"05-finish",new Vector3(0,1.65f,66),new Vector3(-1,1.9f,70));
        var handPanel=content.Find("HandPanel");
        var handLabel=content.Find("HandPanelLabel").GetComponent<TextMesh>();
        handPanel.localPosition = new Vector3(0,1.4f,67.8f);
        handLabel.transform.localPosition = new Vector3(0,1.4f,67.71f);
        handLabel.text="SWIPE FOR\nNEXT LEVEL";
        Frame(camera,"06-next",new Vector3(0,1.65f,67),new Vector3(0,1.40f,67.8f));
        handLabel.text="SWIPE TO\nREPLAY";
        Frame(camera,"07-replay",new Vector3(0,1.65f,67),new Vector3(0,1.40f,67.8f));
        var entryStatus=content.Find("CartStatus").GetComponent<TextMesh>();
        entryStatus.text="TIME EXPIRED\nFOLLOW GREEN ARROWS TO RETRY\nSAME LEVEL - BOARD THEN START";
        Frame(camera,"08-retry",new Vector3(0,1.65f,1.25f),new Vector3(0,1.5f,4.5f));
        Object.DestroyImmediate(camera.gameObject);
        Debug.Log("[CartSoloArt] PASS. Apply idempotent, interaction snapshot preserved, positive scales, built-in ASCII, 3x36 W fit, spawn clearance.");
    }

    private static string[] Interactions(Transform content)
    {
        var values = new List<string>();
        foreach (var c in content.GetComponentsInChildren<Collider>())
            values.Add(c.name+" "+c.transform.localPosition.ToString("F5")+" "+c.transform.localRotation+" "+c.transform.localScale.ToString("F5")+" "+c.isTrigger);
        foreach (string name in new[]{"HoverboardDispenser","PortOrigin","CartStartPanel","HandPanel","EntryArrows"})
        {
            var t=content.Find(name);
            values.Add(name+" "+t.localPosition.ToString("F5")+" "+t.localRotation+" "+t.localScale.ToString("F5"));
        }
        return values.OrderBy(x=>x).ToArray();
    }

    private static void Frame(Camera camera,string name,Vector3 eye,Vector3 target)
    {
        camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
        var render=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32){antiAliasing=4};
        var image=new Texture2D(1440,900,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        camera.targetTexture=render;
        camera.Render();
        RenderTexture.active=render;
        image.ReadPixels(new Rect(0,0,1440,900),0,0);
        image.Apply();
        File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        RenderTexture.active=previous;
        camera.targetTexture=null;
        Object.DestroyImmediate(image);
        Object.DestroyImmediate(render);
    }

    private static void Require(bool value,string message)
    {
        if(!value)throw new InvalidOperationException(message);
    }
}
