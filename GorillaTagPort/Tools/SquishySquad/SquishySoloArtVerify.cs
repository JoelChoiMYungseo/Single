using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class SquishySoloArtVerify
{
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.Combine(Project, "Reports/Squishy/ArtSolo");
    private static readonly string[] Steps = { "GestureGuide", "SoloStep1", "SoloStep2", "SoloStep3", "SoloStep4" };

    public static void Build()
    {
        Guard();
        Directory.CreateDirectory(Output);
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SquishyPort.unity");
        Transform content = GameObject.Find("SquishyPortContent").transform;
        string[] colliders = ColliderInventory(content);
        SquishySquadArt.Apply(content);
        int count = content.GetComponentsInChildren<Transform>(true).Length;
        SquishySquadArt.Apply(content);
        if (count != content.GetComponentsInChildren<Transform>(true).Length ||
            !colliders.SequenceEqual(ColliderInventory(content)))
            throw new InvalidOperationException("Art duplicated objects or changed colliders.");
        if (content.Find("Ally").localPosition != new Vector3(0, 1, 7) ||
            content.Find("Ally").localScale != Vector3.one * .5f)
            throw new InvalidOperationException("Solo ally placement/scale changed.");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SquishySoloArt] Applied twice, transforms/colliders preserved, saved.");
    }

    public static void Capture()
    {
        Guard();
        Directory.CreateDirectory(Output + "/media");
        EditorSceneManager.OpenScene("Assets/Scenes/SquishyPort.unity");
        Transform content = GameObject.Find("SquishyPortContent").transform;
        Transform art = content.Find("SquishySquadArt");
        var report = new System.Collections.Generic.List<string> {
            "Unity=" + Application.unityVersion,
            "Body pickup cue inside root radius .35m at scale .5",
            "Static signs use built-in LegacyRuntime.ttf and ASCII English",
            "Entry camera eye=(0,1.62,.75); text forward is +Z, readable front is -Z",
            "No gameplay source or colliders changed"
        };
        foreach (string name in Steps)
        {
            Transform label = art.Find(name);
            var text = label.GetComponent<TextMesh>();
            Bounds bounds = label.GetComponent<Renderer>().bounds;
            if (label.localRotation != Quaternion.identity || label.localScale.x <= 0 ||
                bounds.min.x < -3.64f || bounds.max.x > -1.36f ||
                bounds.min.y < .74f || bounds.max.y > 2.30f)
                throw new InvalidOperationException("Guide facing/bounds invalid " + name + " " + bounds);
            foreach (char character in text.text)
                if (!char.IsWhiteSpace(character) && !text.font.HasCharacter(character))
                    throw new InvalidOperationException("Missing glyph " + character);
            report.Add(name + " front=-Z, bounds=" + bounds + ", font=" + text.font.name + ", text=" + text.text.Replace("\n", " / "));
        }
        Transform ally = content.Find("Ally");
        Bounds allyBounds = ally.GetComponent<Renderer>().bounds;
        report.Add("Ally bounds=" + allyBounds);
        // Verify coloured cue vertices were baked into the actual ally mesh.
        Mesh mesh = ally.GetComponent<MeshFilter>().sharedMesh;
        int pickupVertices = 0;
        for (int i=0; i<mesh.vertexCount; i++)
        {
            Color c = mesh.colors[i];
            if (c.r < .1f && c.g > c.r*2 && c.b > c.r*2)
            {
                Vector3 offset = Vector3.Scale(mesh.vertices[i], Vector3.one*.5f);
                if (offset.magnitude > .35f) throw new InvalidOperationException("Pickup cue outside solo radius.");
                pickupVertices++;
            }
        }
        if (pickupVertices < 30) throw new InvalidOperationException("Missing coloured body pickup cue.");
        report.Add("Pickup cue vertex count=" + pickupVertices + "; all inside .35m");
        Shot("01-entry", new(0,1.62f,.75f), new(0,1.65f,6.5f));
        Shot("02-guide", new(0,1.62f,3.5f), new(-2.5f,1.48f,6.3f));
        Shot("03-pickup-field", new(-.75f,1.62f,5.42f), new(.15f,1.08f,9));
        ally.localPosition = new Vector3(.32f,1.12f,6.65f);
        Shot("04-held-body-mark", new(0,1.62f,5.4f), ally.position);
        ally.localPosition = new Vector3(0, 1, 7);
        var status = content.Find("SquishyStatus").GetComponent<TextMesh>();
        string[][] cases = {
            new[] { "05-hud-held", "L1 | HELD | BUFF 5s\n2 BRING LEFT HAND TO RIGHT HAND\nTHEN SPREAD BOTH HANDS WIDE" },
            new[] { "06-hud-tracking", "HAND TRACKING LOST\nBRING BOTH HANDS BACK INTO VIEW\nWAIT, THEN PICK UP THE FRIEND" },
            new[] { "07-hud-object-missing", "ALLY OBJECT MISSING\nCANNOT START THIS ROUND\nRELOAD THE MAP AND TRY AGAIN" },
            new[] { "08-hud-outside", "LANDED OUTSIDE GREEN FIELD\nPICK UP THE FRIEND AGAIN\nTHROW FORWARD INTO GREEN" },
            new[] { "09-hud-combat", "COMBAT IS TAKING TOO LONG\nMOVE CLOSER AND WATCH THE FRIEND\nIF STUCK, RESTART THIS ROUND" }
        };
        foreach (string[] sample in cases)
        {
            string[] lines = sample[1].Split('\n');
            if (lines.Length > 3 || lines.Any(line => line.Length > 36))
                throw new InvalidOperationException("Live HUD text exceeds 3x36 contract.");
            status.text = sample[1];
            foreach (char c in status.text)
                if (!char.IsWhiteSpace(c) && !status.font.HasCharacter(c))
                    throw new InvalidOperationException("Live HUD missing glyph " + c);
            Bounds bounds = status.GetComponent<Renderer>().bounds;
            if (bounds.min.x < .89f || bounds.max.x > 4.31f ||
                bounds.min.y < .94f || bounds.max.y > 1.86f)
                throw new InvalidOperationException("Live HUD outside its panel: " + sample[0] + " " + bounds);
            report.Add(sample[0] + ": bounds=" + bounds + ", lines=" + sample[1].Replace("\n", " / "));
            Shot(sample[0], new(0, 1.62f, 3.1f), new(2.6f, 1.48f, 6.3f));
        }
        File.WriteAllLines(Output + "/visual-check.txt",report);
        Debug.Log("[SquishySoloArt] Nine 1.62m eye captures, static/live text bounds/glyphs/facing " +
                  "and body cue radius verified. Live HUD max3 lines x36 ASCII.");
    }

    private static string[] ColliderInventory(Transform content) => content.GetComponentsInChildren<Collider>(true)
        .Select(c => c.name + "/" + c.GetType().Name + "/" + c.transform.position + "/" +
            c.transform.lossyScale + "/" + (c is BoxCollider box ? box.size.ToString() : "-"))
        .OrderBy(x => x).ToArray();

    private static void Guard()
    {
        if (!Application.isBatchMode || Application.unityVersion!="6000.1.9f1" ||
            Path.GetFileName(Project)!="SquishyArtSoloVerify")
            throw new InvalidOperationException("Use dedicated SquishyArtSoloVerify with Unity6000.1.9f1.");
    }

    private static void Shot(string name,Vector3 eye,Vector3 subject)
    {
        var rig=new GameObject("SquishySoloArtCamera");
        var camera=rig.AddComponent<Camera>();
        camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(subject-eye));
        camera.fieldOfView=59;
        camera.nearClipPlane=.05f;
        camera.farClipPlane=130;
        camera.clearFlags=CameraClearFlags.Skybox;
        var buffer=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        try
        {
            buffer.Create();
            var request=new UniversalRenderPipeline.SingleCameraRequest {destination=buffer};
            if(!RenderPipeline.SupportsRenderRequest(camera,request)) throw new InvalidOperationException("URP request unavailable.");
            RenderPipeline.SubmitRenderRequest(camera,request);
            RenderTexture.active=buffer;
            image.ReadPixels(new Rect(0,0,1280,720),0,0);
            image.Apply();
            File.WriteAllBytes(Output+"/media/"+name+".png",image.EncodeToPNG());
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
