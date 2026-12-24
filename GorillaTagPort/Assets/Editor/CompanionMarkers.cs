using System;
using UnityEditor;
using UnityEngine;

/// <summary>Idempotent, collision-free practice buddy markers. No SDK Player rig.</summary>
public static class CompanionMarkers
{
    public static void Build(Transform content)
    {
        if (!content) throw new ArgumentNullException(nameof(content));
        var previous = content.Find("PracticeCompanion");
        if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var root = new GameObject("PracticeCompanion").transform;
        root.SetParent(content, false);
        var material = PortBuildCommon.Material("PracticeCompanionCyan", new Color(.1f,.85f,.95f));
        Marker(root,"CompanionBody",PrimitiveType.Capsule,new Vector3(.42f,.35f,.42f),material);
        Marker(root,"CompanionLeftHand",PrimitiveType.Sphere,Vector3.one*.17f,material);
        Marker(root,"CompanionRightHand",PrimitiveType.Sphere,Vector3.one*.17f,material);
        PortBuildCommon.Text(root,"CompanionStatus","SOLO + BOT\nPARTNER\nWAIT FOR PLAYER",new Vector3(0,2.1f,0),.035f);
        var text=root.Find("CompanionStatus").GetComponent<TextMesh>();
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.characterSize=.42f;
        text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
        var shader=Shader.Find("GUI/Depth Text Shader");
        if (!shader) throw new InvalidOperationException("Required depth text shader unavailable.");
        var fontMaterial=new Material(shader) {name="PracticeCompanionDepthFont"};
        if (text.font.material) fontMaterial.mainTexture=text.font.material.mainTexture;
        const string path="Assets/Port/Materials/PracticeCompanionDepthFont.mat";
        var saved=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!saved) {AssetDatabase.CreateAsset(fontMaterial,path);saved=fontMaterial;}
        else {saved.shader=shader;saved.mainTexture=fontMaterial.mainTexture;UnityEngine.Object.DestroyImmediate(fontMaterial);}
        text.GetComponent<Renderer>().sharedMaterial=saved;
        foreach(var renderer in root.GetComponentsInChildren<Renderer>()) renderer.enabled=false;
    }
    private static void Marker(Transform parent,string name,PrimitiveType shape,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(shape);go.name=name;go.transform.SetParent(parent,false);
        go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
    }
}
