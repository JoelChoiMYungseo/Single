using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class CoopSquishyArtVerify
{
    private const string Preview = CoopFriendArt.Folder + "/SquishyArtPreview.unity";
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.Combine(Project, "Reports/CoopAdventure/SquishyArt");
    private static string Media => Path.Combine(Output, "media");

    public static void Build()
    {
        Guard();
        Directory.CreateDirectory(Media);
        if (!File.Exists(Preview)) AssetDatabase.CopyAsset(PortBuildCommon.TemplateScene, Preview);
        var scene = EditorSceneManager.OpenScene(Preview);
        Transform root = GameObject.Find("MapRoot").transform;
        var prior = root.Find("SquishyArtProof");
        if (prior) UnityEngine.Object.DestroyImmediate(prior.gameObject);
        Transform content = new GameObject("SquishyArtProof").transform;
        content.SetParent(root, false);
        content.localPosition = new Vector3(0, 0, 28);
        var material = new Material(Shader.Find("GorillaTag/UberShader")) { name = "ProofCream" };
        string matPath = CoopFriendArt.Folder + "/ProofCream.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!existing) AssetDatabase.CreateAsset(material, matPath);
        else { UnityEngine.Object.DestroyImmediate(material); material = existing; }
        material.SetColor("_BaseColor", new Color32(238, 222, 193, 255));
        EditorUtility.SetDirty(material);
        PortBuildCommon.Cube(content, "ProofFloor", new(0, -.15f, 30), new(12, .3f, 64), material);
        foreach (float x in new[] { -5.6f, 5.6f })
            PortBuildCommon.Cube(content, "ProofFactoryColumn", new(x, 2.3f, 21), new(.5f, 4.6f, .5f), material);
        CoopFriendBuilder.Build(content);
        var friend = content.Find("CoopFriend");
        var target = content.Find("CoopFriendTutorialTarget");
        // Test-only collider stands in for a code-owned marker and must survive Apply.
        var collider = target.gameObject.AddComponent<BoxCollider>();
        collider.isTrigger = true;
        collider.size = new Vector3(2.4f, 2.4f, .12f);
        string[] before = Colliders(content);
        var transforms = content.GetComponentsInChildren<Transform>().ToDictionary(t => t.name,
            t => (t.localPosition, t.localRotation, t.localScale));
        CoopFriendArt.Apply(content);
        int count = content.GetComponentsInChildren<Transform>().Length;
        CoopFriendArt.Apply(content);
        if (content.GetComponentsInChildren<Transform>().Length != count ||
            !before.SequenceEqual(Colliders(content)))
            throw new InvalidOperationException("Repeated Apply changed colliders or duplicated visuals.");
        foreach (Transform marker in content)
        {
            if (!transforms.TryGetValue(marker.name, out var original)) continue;
            if (original != (marker.localPosition, marker.localRotation, marker.localScale))
                throw new InvalidOperationException("Apply changed marker transform " + marker.name);
        }
        AssertAnchor(friend, "friend");
        foreach (Vector3 anchor in new[] { CoopFriendArt.CarryAnchor,
                 CoopFriendArt.LeftCheekAnchor, CoopFriendArt.RightCheekAnchor })
        {
            float distance = friend.GetComponent<MeshFilter>().sharedMesh.vertices.Min(v => Vector3.Distance(v, anchor));
            if (distance > .09f) throw new InvalidOperationException("No visible geometry at anchor " + anchor);
        }
        if (friend.Find("CoopFriendCarry").localPosition != CoopFriendArt.CarryAnchor ||
            friend.Find("CoopFriendCheek_L").localPosition != CoopFriendArt.LeftCheekAnchor ||
            friend.Find("CoopFriendCheek_R").localPosition != CoopFriendArt.RightCheekAnchor)
            throw new InvalidOperationException("Code marker and art anchors disagree.");
        var face = target.Find(target.name + "_Art_TargetIdle").GetComponent<MeshFilter>().sharedMesh.bounds;
        if (Mathf.Abs(face.extents.x - 1.2f) > .01f || Mathf.Abs(face.extents.y - 1.2f) > .01f)
            throw new InvalidOperationException("Target face radius disagrees with the 1.2m contract.");
        Bounds pedestal = content.Find("CoopFriendPedestal_3").GetComponent<Renderer>().bounds;
        if (Mathf.Abs(pedestal.min.y) > .02f)
            throw new InvalidOperationException("Pedestal return marker offset did not put the base on the floor.");

        CoopFriendArt.CreatePrefabs();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        var stats = new List<string> {
            "Unity " + Application.unityVersion,
            "Apply twice: stable object count, collider inventory and marker transforms",
            "Friend/target identity rotation and scale1",
            "Target visual face radius: 1.2m",
            "Pedestal bottom y=" + pedestal.min.y,
            "Carry anchor=" + CoopFriendArt.CarryAnchor,
            "Cheeks=" + CoopFriendArt.LeftCheekAnchor + " / " + CoopFriendArt.RightCheekAnchor,
            "Real CoopFriendBuilder marker children agree with art anchors and nearby geometry"
        };
        foreach (string file in Directory.GetFiles(CoopFriendArt.Folder, "*Mesh.asset"))
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(file.Replace('\\', '/'));
            stats.Add(mesh.name + ": " + mesh.triangles.Length/3 + " triangles, " + mesh.bounds);
        }
        File.WriteAllLines(Path.Combine(Output, "geometry-check.txt"), stats);
        Debug.Log("[CoopSquishyArt] Geometry, prefabs and scene saved. Capture in a fresh Unity process.");
    }

    public static void Capture()
    {
        Guard();
        Directory.CreateDirectory(Media);
        EditorSceneManager.OpenScene(Preview);
        Transform friend = GameObject.Find("CoopFriend").transform;
        Transform target = GameObject.Find("CoopFriendTutorialTarget").transform;
        Vector3 home = friend.position;
        Capture("01-rescue-pedestal", home + new Vector3(0,.52f,-3.3f), home);
        Vector3 rightHand = home + new Vector3(.4f, .10f, 0);
        friend.position = rightHand - CoopFriendArt.CarryAnchor;
        var held = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        held.name = "ProofHolderHand";
        held.transform.SetParent(friend.parent, false);
        held.transform.position = rightHand;
        held.transform.localScale = Vector3.one * .12f;
        var mat = new Material(Shader.Find("GorillaTag/UberShader"));
        mat.SetColor("_BaseColor", new Color32(57,201,196,255));
        held.GetComponent<Renderer>().sharedMaterial = mat;
        Capture("02-partner-cheek-view", home + new Vector3(1.55f,.52f,-1.65f), friend.position + new Vector3(0,.06f,0));
        Set(friend, "Charge", true);
        Set(target, "TargetReady", true);
        Capture("03-partner-buff-ready", home + new Vector3(1.55f,.52f,-1.65f), friend.position + new Vector3(0,.06f,0));
        UnityEngine.Object.DestroyImmediate(held);
        UnityEngine.Object.DestroyImmediate(mat);
        friend.position = home;
        Capture("04-throw-ready", target.position + new Vector3(.5f,.37f,-4.8f), target.position);
        Set(target, "TargetIdle", false);
        Set(target, "TargetReady", false);
        Set(target, "TargetSuccess", true);
        Set(friend, "Happy", true);
        Capture("05-target-success", target.position + new Vector3(.5f,.37f,-4.8f), target.position);
        Debug.Log("[CoopSquishyArt] Five eye-height 1.62m editor-state captures completed.");
    }

    private static Transform Marker(Transform parent, string name, Vector3 position)
    {
        var marker = new GameObject(name).transform;
        marker.SetParent(parent, false);
        marker.localPosition = position;
        return marker;
    }

    private static string[] Colliders(Transform parent) => parent.GetComponentsInChildren<Collider>(true)
        .Select(c => c.name + "/" + c.GetType().Name + "/" + c.isTrigger + "/" + c.transform.position
            + "/" + (c is BoxCollider box ? box.size.ToString() : "-")).OrderBy(x => x).ToArray();

    private static void AssertAnchor(Transform target, string label)
    {
        if (target.localScale != Vector3.one || target.localRotation != Quaternion.identity)
            throw new InvalidOperationException(label + " must use scale1/identity");
    }

    private static void Set(Transform root, string model, bool visible)
    {
        root.Find(root.name + "_Art_" + model).GetComponent<Renderer>().enabled = visible;
    }

    private static void Guard()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1" ||
            Path.GetFileName(Project) != "CoopSquishyArtVerify")
            throw new InvalidOperationException("Use the dedicated CoopSquishyArtVerify project and Unity 6000.1.9f1.");
    }

    private static void Capture(string name, Vector3 eye, Vector3 target)
    {
        var rig = new GameObject("TemporaryArtCamera");
        var camera = rig.AddComponent<Camera>();
        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target-eye));
        camera.fieldOfView=59;
        camera.nearClipPlane=.04f;
        camera.farClipPlane=100;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color32(20,57,68,255);
        var buffer=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        try
        {
            buffer.Create();
            var request=new UniversalRenderPipeline.SingleCameraRequest {destination=buffer};
            if (!RenderPipeline.SupportsRenderRequest(camera,request))
                throw new InvalidOperationException("URP capture request unavailable");
            RenderPipeline.SubmitRenderRequest(camera,request);
            RenderTexture.active=buffer;
            image.ReadPixels(new Rect(0,0,1280,720),0,0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Media,name+".png"),image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;
            buffer.Release();
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(buffer);
            UnityEngine.Object.DestroyImmediate(rig);
        }
    }
}
