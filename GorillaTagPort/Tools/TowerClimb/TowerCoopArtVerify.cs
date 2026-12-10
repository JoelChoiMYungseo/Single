// Copy to Assets/Editor only in the dedicated TowerArtVerify project.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class TowerCoopArtVerify
{
    private static string Output => Path.Combine(Path.GetDirectoryName(Application.dataPath), "TowerCoopArtEvidence");
    private static readonly string[] Samples =
    {
        "TOWER COOP - TWO PLAYERS\nWALK TO THE GREEN START AREA\nWAIT FOR AN EMPTY PARTNER SLOT",
        "PARTNER NEEDED - CHECKPOINT SAVED\nWAIT AT THE GREEN START AREA\nTWO PLAYERS MUST WORK TOGETHER",
        "TOWER 1 / 3 - YOU HOLD\nHOLD THE BLUE SAFETY PANEL\nKEEP HOLDING UNTIL GOLD LOCK",
        "TOWER 1 / 3 - YOU CLIMB\nWAIT FOR PARTNER TO HOLD BLUE\nONLY LIT GREEN STEPS ARE SAFE",
        "TOWER 1 / 3 - YOU CLIMB\nCLIMB THE LIT GREEN STEPS\nTOUCH GOLD LOCK AT THE TOP",
        "TOWER 2 / 3 - YOU HOLD\nPATH LOCKED - BOTH CLIMB TO TOP\nMEET ON THE MINT SUMMIT",
        "TOGETHER! CHECKPOINT COMPLETE\nTOUCH YOUR A CONFIRM PANEL\nBOTH HOLD TO SWAP ROLES",
        "TOGETHER! THREE TOWERS CLEAR\nTOUCH YOUR B CONFIRM PANEL\nBOTH HOLD TO PLAY AGAIN",
        "HAND TRACKING LOST\nBRING A HAND BACK INTO VIEW\nPARTNER MAY NEED TO RETRY",
        "MAP OBJECT MISSING\nCoopStep_L3_28\nREJOIN MAP OR UPDATE FILE"
    };

    public static void ContractPreview()
    {
        Guard();
        TowerPortBuilder.Build();
        Transform content = GameObject.Find("TowerPortContent").transform;
        for (int stage = 1; stage <= 3; stage++)
        {
            float x = (stage - 1) * 12;
            float top = 13.5f + (stage - 1) * 2.6f;
            Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Port/TowerClimb/Green.mat");
            foreach (var item in new[] {
                ("HoldPanel_L", new Vector3(x-2.4f,1.25f,4.5f), "HOLD\nBLUE PANEL"),
                ("LockPanel_L", new Vector3(x,top+1.2f,6.8f), "LOCK\nPATH"),
                ("NextA_L", new Vector3(x-1,top+1.2f,6.8f), "A\nCONFIRM"),
                ("NextB_L", new Vector3(x+1,top+1.2f,6.8f), "B\nCONFIRM") })
            {
                GameObject panel = PortBuildCommon.Cube(content, item.Item1 + stage, item.Item2, new Vector3(.66f,.48f,.14f), material);
                Object.DestroyImmediate(panel.GetComponent<Collider>());
                PortBuildCommon.Text(content, item.Item1 + stage + "Label", item.Item3, item.Item2-Vector3.forward*.09f, .08f);
            }
            foreach (string prefix in new[] { "CoopStatus_L", "CoopSummitStatus_L" })
                PortBuildCommon.Text(content, prefix+stage, Samples[0], new Vector3(x,2.4f,4.1f));
            for (int i = 1; i <= 20+(stage-1)*4; i++)
            {
                string original = stage == 1 ? $"Step_{i:00}" : $"L{stage}_Step_{i-1}";
                GameObject step = Object.Instantiate(content.Find(original).gameObject, content);
                step.name = $"CoopStep_L{stage}_{i}";
            }
        }
        Check(content, "Contract preview fixture; presentation checks only");
    }

    public static void ReviewPreparedScene()
    {
        Guard();
        EditorSceneManager.OpenScene("Assets/Scenes/TowerCoopPort.unity");
        Check(GameObject.Find("TowerPortContent").transform, "Actual code-owner cooperative scene");
    }

    public static void BuildAndReview()
    {
        Guard();
        TowerCoopBuilder.Build();
        Check(GameObject.Find("TowerPortContent").transform, "Actual TowerCoopBuilder.Build scene; runtime texts sampled for presentation review");
    }

    private static void Guard()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1" ||
            new DirectoryInfo(Path.GetDirectoryName(Application.dataPath)).Name != "TowerArtVerify")
            throw new InvalidOperationException("Use TowerArtVerify and the pinned Unity 6000.1.9f1.");
    }

    private static string[] Signature(Transform content) => content.GetComponentsInChildren<Transform>(true)
        .Where(t => t.GetComponent<Collider>() != null || t.name == "PortOrigin" ||
                    t.name.StartsWith("HoldPanel_L") || t.name.StartsWith("LockPanel_L") ||
                    t.name.StartsWith("NextA_L") || t.name.StartsWith("NextB_L"))
        .Where(t => !t.name.EndsWith("Label"))
        .Select(t => $"{t.name}|{t.localPosition:F5}|{t.localRotation:F5}|{t.localScale:F5}|{ColliderState(t)}")
        .OrderBy(value => value, StringComparer.Ordinal).ToArray();

    private static string ColliderState(Transform target)
    {
        if (!target.TryGetComponent(out Collider collider)) return "marker";
        string box = collider is BoxCollider bounds ? $"|{bounds.center:F5}|{bounds.size:F5}" : "";
        return $"{collider.enabled}|{collider.isTrigger}|{target.gameObject.layer}{box}";
    }

    private static void Check(Transform content, string source)
    {
        Directory.CreateDirectory(Output);
        string[] before = Signature(content);
        TowerCoopArt.ApplyCoop(content);
        TowerCoopArt.ApplyCoop(content);
        Require(before.SequenceEqual(Signature(content)), "Cooperation art changed a collider or input marker transform.");
        Transform root = content.Find("TowerCoopArt");
        Require(root != null && root.GetComponentsInChildren<Collider>(true).Length == 0, "Decoration introduced collision.");
        Require(root.Find("Tower01") == null && root.Find("CoopTower01") != null, "Static legacy steps are still instantiated.");
        int checks = 0;
        foreach (TextMesh label in content.GetComponentsInChildren<TextMesh>().Where(t =>
                     t.name.StartsWith("CoopStatus_L") || t.name.StartsWith("CoopSummitStatus_L")))
        {
            Require(label.font != null && label.fontStyle == FontStyle.Normal, "Missing built-in normal font.");
            Require(label.transform.localScale.x > 0 && label.transform.localScale.y > 0 && label.transform.localScale.z > 0,
                "Reflected text scale.");
            Require(Quaternion.Angle(label.transform.localRotation, Quaternion.identity) < .01f, "Text faces away from its front.");
            string saved = label.text;
            foreach (string sample in Samples.Concat(new[] {string.Join("\n", Enumerable.Repeat(new string('W',36),3))}))
            {
                Require(sample.Split('\n').Length <= 3 && sample.Split('\n').All(line => line.Length <= 36) &&
                        sample.All(c => c=='\n' || c>=32 && c<=126), "State sample breaks the ASCII 3x36 contract.");
                label.text = sample;
                Vector3 size = label.GetComponent<MeshRenderer>().bounds.size;
                Require(size.x <= 2.81f && size.y <= .81f, $"Text overflows {label.name}: {size}.");
                checks++;
            }
            label.text = saved;
        }
        for (int stage=1; stage<=3; stage++)
        {
            int count=20+(stage-1)*4;
            for(int i=1;i<=count;i++)
            {
                Transform step=content.Find($"CoopStep_L{stage}_{i}");
                Require(step != null && step.GetComponentsInChildren<MeshRenderer>().Length==1, "A conditional step has untoggled child renderers.");
                Require(step.GetComponent<MeshFilter>().sharedMesh.bounds.size.x <= 1.001f &&
                        step.GetComponent<MeshFilter>().sharedMesh.bounds.size.y <= 1.001f, "Grip mesh is not normalized.");
            }
        }
        SetRoute(content, false);
        for (int stage=1;stage<=3;stage++)
            foreach(string prefix in new[]{"NextA_L","NextB_L"})
            {
                content.Find(prefix+stage).GetComponent<MeshRenderer>().enabled=false;
                content.Find(prefix+stage+"Label").GetComponent<MeshRenderer>().enabled=false;
            }
        SetStatus(content, Samples[3]);
        Capture(content,"00-entry-tutorial",new Vector3(0,1.6f,.8f),new Vector3(-.5f,1.9f,4.4f),78);
        Capture(content,"01-climber-wait-path-off",new Vector3(.2f,1.6f,3.2f),new Vector3(0,2.2f,6f),78);
        SetStatus(content,Samples[2]);
        Capture(content,"02-holder-blue-panel",new Vector3(-1.3f,1.6f,3.3f),new Vector3(-2.2f,1.6f,4.5f),76);
        SetRoute(content,true);
        SetStatus(content,Samples[4]);
        Capture(content,"03-climber-path-on",new Vector3(.2f,1.6f,3.2f),new Vector3(0,2.2f,6f),78);
        for(int stage=1;stage<=3;stage++)
        {
            SetStatus(content,stage==3?Samples[7]:Samples[6]);
            float x=(stage-1)*12,top=13.5f+(stage-1)*2.6f;
            foreach(string prefix in new[]{"NextA_L","NextB_L"})
            {
                content.Find(prefix+stage).GetComponent<MeshRenderer>().enabled=true;
                content.Find(prefix+stage+"Label").GetComponent<MeshRenderer>().enabled=true;
            }
            Capture(content,$"04-summit-confirm-L{stage}",new Vector3(x,top+1.6f,4.85f),new Vector3(x,top+1.6f,7.4f),72);
        }
        SetStatus(content,Samples[1]);
        Capture(content,"05-partner-wait-recovery",new Vector3(.5f,1.6f,2.5f),new Vector3(3.8f,1.7f,4.6f),70);
        string report=source+"\nUnity "+Application.unityVersion+$"\n{checks} ASCII sample width/height checks passed."+
            "\n72 conditional steps use exactly one normalized mesh renderer."+
            "\nIdempotent ApplyCoop; collider and interaction marker signatures preserved.\n";
        File.WriteAllText(Path.Combine(Output,"review.txt"),report);
        Debug.Log("[Tower Coop Art] "+report);
    }

    private static void SetStatus(Transform content,string text)
    {
        for(int stage=1;stage<=3;stage++)
            foreach(string prefix in new[]{"CoopStatus_L","CoopSummitStatus_L"})
                content.Find(prefix+stage).GetComponent<TextMesh>().text=text;
    }

    private static void SetRoute(Transform content,bool visible)
    {
        foreach(Transform child in content)
            if(child.name.StartsWith("CoopStep_L")) child.GetComponent<MeshRenderer>().enabled=visible;
    }

    private static void Capture(Transform content,string name,Vector3 eye,Vector3 look,float fov)
    {
        var obj=new GameObject("Tower coop review camera",typeof(Camera));
        Camera camera=obj.GetComponent<Camera>();
        var target=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var image=new Texture2D(1440,900,TextureFormat.RGB24,false);
        RenderTexture previous=RenderTexture.active;
        try
        {
            camera.enabled=false;
            camera.transform.position=content.TransformPoint(eye);
            camera.transform.LookAt(content.TransformPoint(look),content.up);
            camera.fieldOfView=fov;
            camera.nearClipPlane=.04f;
            camera.farClipPlane=180;
            camera.allowHDR=false;
            camera.GetUniversalAdditionalCameraData().allowXRRendering=false;
            var request=new UniversalRenderPipeline.SingleCameraRequest{destination=target};
            for(int i=0;i<3;i++) RenderPipeline.SubmitRenderRequest(camera,request);
            RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;
            Object.DestroyImmediate(obj);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }
    }

    private static void Require(bool passed,string reason)
    {
        if(!passed) throw new InvalidOperationException(reason);
    }
}
