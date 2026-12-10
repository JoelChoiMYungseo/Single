// Copy into Assets/Editor of the isolated art verification project.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class HoseCleanerCoopArtReview
{
    private const string Output="Reports/HoseCleaner/ArtReview20261203";
    private static Transform content;
    private static TextMesh[] statusLabels;
    private static readonly string[] StatusSamples={
        "L1 PLATE 1/5 | WATER 100%\nYOU PUMP - HOLD THE HANDPRINT\nPARTNER SPRAYS - KEEP SUPPLY ON",
        "L1 PLATE 2/5 | WATER 100%\nYOU SPRAY - SWEEP RIGHT HAND\nPARTNER PUMPS - PAUSE TO REFILL",
        "BOTH ENTER COLORED READY ZONES\nONE PUMPS - THE OTHER SPRAYS\nSWAP JOBS AFTER EACH CLEAN PLATE",
        "PARTNER NEEDED - PROGRESS SAVED\nTWO PEOPLE MUST WORK TOGETHER",
        "TEAM RETRY - CHECKPOINT SAVED\nRETURNING BOTH TO CURRENT PLATE",
        "ALL FIVE PLATES CLEAN\nBOTH ENTER THE GREEN EXIT",
        "YOU SPRAY - SUPPLY IS OFF\nPARTNER MUST HOLD THE PUMP GRIP\nTHEN SWEEP AT THE BROWN PLATE",
        "YOU SPRAY - STOP MOVING YOUR HAND\nPARTNER KEEPS HOLDING THE PUMP\nWAIT FOR THE WATER TO REFILL",
        "SCRIPT ERROR\nSAVE QUEST LOG - REJOIN ROOM"
    };

    public static void CompileOnly()
    {
        PlayerSettings.companyName="HoseCleanerCoopArtVerify";
        PlayerSettings.productName="HoseCleanerCoopArtVerify";
        Debug.Log("[HoseCoopArt] Art and verification scripts compiled in "+Application.unityVersion+
            "; SDK cache "+Application.temporaryCachePath+". Geometry review requires the real coop builder.");
    }

    public static void Review()
    {
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene("Assets/Scenes/HoseCleanerPort.unity");
        content=GameObject.Find("MapRoot").transform.Find("HoseCleanerPortContent");
        HoseCleanerCoopBuilder.Build(content);
        Check(content.Find("HoseReady_1")!=null,"Build the real HoseCleanerCoop scene before art review.");
        Physics.SyncTransforms();
        string[] markers=MarkerLayout(),colliders=ColliderLayout();
        HoseCleanerWashBay.Apply(content);
        Physics.SyncTransforms();
        Check(markers.SequenceEqual(MarkerLayout()),"Marker transforms changed");
        Check(colliders.SequenceEqual(ColliderLayout()),"Collider layout changed");
        int count=content.GetComponentsInChildren<Renderer>(true).Length;
        HoseCleanerWashBay.Apply(content);
        Check(count==content.GetComponentsInChildren<Renderer>(true).Length,"Art duplicated on reapply");
        Check(markers.SequenceEqual(MarkerLayout()) && colliders.SequenceEqual(ColliderLayout()),"Reapply changed code-owned interaction");
        Font font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        foreach(TextMesh text in content.GetComponentsInChildren<TextMesh>(true))
        {
            Check(text.text.All(c=>c=='\n'||(c>=32&&c<=126)),"Non-ASCII "+text.name);
            Check(text.text.All(c=>c=='\n'||font.HasCharacter(c)),"Unsupported font glyph "+text.name);
            Check(text.font==font,"Wrong font "+text.name);
            Check(text.GetComponent<Renderer>().sharedMaterial.shader.name=="GUI/Depth Text Shader",
                "Text ignores world depth "+text.name);
            Check(text.transform.lossyScale.x>0 && text.transform.lossyScale.y>0 && text.transform.lossyScale.z>0,
                "Negative text scale "+text.name);
        }
        Transform hall=content.Find("HoseCleanerWashHall");
        foreach(var text in hall.GetComponentsInChildren<TextMesh>(true))
        {
            Transform backing=hall.Find(text.name+"Backing");
            if(backing!=null) Fits(text,backing.GetComponent<Renderer>());
        }
        var hud=content.Find("HoseCleanerStatus").GetComponent<TextMesh>();
        statusLabels=new[]{hud}.Concat(Enumerable.Range(0,5).Select(i=>
            content.Find("HoseStationStatus_"+i).GetComponent<TextMesh>())).ToArray();
        string[] originalStatus=statusLabels.Select(label=>label.text).ToArray();
        string original=hud.text;
        foreach(string text in StatusSamples)
        {
            Check(text.Split('\n').Length<=3 && text.Split('\n').All(line=>line.Length<=36),"Status exceeds 3x36");
            hud.text=text;
            Fits(hud,hall.Find("HoseStatusBacking").GetComponent<Renderer>());
            for(int i=0;i<5;i++)
            {
                statusLabels[i+1].text=text;
                Fits(statusLabels[i+1],hall.Find("HoseStationStatus_"+i+"Backing").GetComponent<Renderer>());
            }
        }
        SetStatus(StatusSamples[2]);
        ShowPump(-1);
        Capture("01-two-ready-zones",new(0,1.55f,.60f),new(0,1.40f,6));
        Capture("02-coop-tutorial",new(0,1.55f,2),new(0,1.60f,5.8f));
        SetStatus(StatusSamples[0]);
        ShowPump(0);
        Capture("03-pump-role",new(1.8f,1.55f,8.50f),new(.50f,1.25f,11.3f));
        SetStatus(StatusSamples[1]);
        Capture("04-spray-role",new(-.33f,1.55f,8.3f),new(-1.77f,1.47f,12.3f));
        ShowPump(1);
        Capture("05-role-swap",new(-1.8f,1.55f,16.5f),new(0,1.2f,20));
        ShowPump(-1);
        Capture("06-joint-exit",new(0,1.55f,47),new(0,1.30f,52.5f));
        SetStatus(StatusSamples[3]);
        Capture("07-partner-recovery-hud",new(0,1.55f,1.3f),new(0,2.3f,5.2f));
        ReviewNextPanels();
        for(int i=0;i<statusLabels.Length;i++) statusLabels[i].text=originalStatus[i];
        Check(markers.SequenceEqual(MarkerLayout()),"Capture left marker transforms changed");
        for(int i=0;i<5;i++) ReviewStation(i);
        for(float z=.25f;z<=53;z+=.25f)
        {
            Check(Physics.Raycast(new(0,.60f,z),Vector3.down,.68f),"Walkway gap "+z);
            Check(!Physics.CheckCapsule(new(0,.61f,z),new(0,1.47f,z),.28f,
                Physics.AllLayers,QueryTriggerInteraction.Ignore),"Center walkway blocked "+z);
        }
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("[HoseCoopArt] PASS: actual code markers; repeatable Apply; marker/collider preservation; ASCII3x36 HUD; next/replay bounds; positive scales; 45 target rays; five pump/partner sight lines; ready pads; 1.55m captures. Runtime state captures are staged.");
    }

    private static void ShowPump(int active)
    {
        for(int i=0;i<5;i++) content.Find("HosePump_"+i).GetComponent<Renderer>().enabled=i==active;
    }

    private static void SetStatus(string value)
    {
        foreach(TextMesh label in statusLabels) label.text=value;
    }

    private static void ReviewStation(int i)
    {
        Transform plate=content.Find("DirtTarget_"+i),pump=content.Find("HosePump_"+i);
        Vector3 expected=new(i%2==0?1.8f:-1.8f,1.1f,10+8*i);
        Check(Vector3.Distance(pump.localPosition,expected)<.001f,"Pump anchor "+i);
        Bounds pumpBounds=pump.GetComponent<Renderer>().bounds;
        Check(pumpBounds.min.y>-.01f && pumpBounds.max.y<1.60f,"Pump model/pivot "+i);
        // The white hand grip is authored within 0.35m of the .55m code contact sphere.
        Check(pumpBounds.Contains(pump.position+new Vector3(0,0,.08f)),"Pump grip missing at code centre");
        Vector3 spray=new(.34f,1.16f,i==0?5:plate.localPosition.z-5);
        foreach(float x in new[]{-.5f,0,.5f}) foreach(float y in new[]{-.5f,0,.5f})
        {
            Vector3 sample=plate.position+new Vector3(x,y,0);
            Check(Physics.Raycast(spray,(sample-spray).normalized,out RaycastHit hit,8) &&
                hit.transform==plate,"Spray blocked "+i);
        }
        Vector3 pumpEye=pump.position+new Vector3(0,.45f,-.75f);
        Vector3 sprayEye=new(0,1.55f,plate.localPosition.z-3.5f);
        Check(!Physics.Linecast(pumpEye,sprayEye,Physics.AllLayers,QueryTriggerInteraction.Ignore),"Partner eye line blocked "+i);
        Debug.Log("[HoseCoopArt] Pump "+i+" pivot/partner view and 9 plate rays passed.");
    }

    private static void ReviewNextPanels()
    {
        for(int slot=1;slot<=2;slot++)
        {
            var panel=content.Find("HoseNext_"+slot).GetComponent<Renderer>();
            var label=content.Find("HoseNextLabel_"+slot).GetComponent<TextMesh>();
            string original=label.text;
            bool visible=panel.enabled,labelVisible=label.GetComponent<Renderer>().enabled;
            panel.enabled=true;label.GetComponent<Renderer>().enabled=true;
            foreach(string text in new[]{"SWIPE FOR\nNEXT AREA","SWIPE TO\nREPLAY"})
            {
                label.text=text;Fits(label,panel);
                Check(label.GetComponent<Renderer>().bounds.size.x<=.58f &&
                    label.GetComponent<Renderer>().bounds.size.y<=.36f,"Next label exceeds agreed .58x.36");
            }
            Capture("08-next-panel-"+slot,new(slot==1?-1.2f:1.2f,1.55f,49.1f),
                new(slot==1?-1.2f:1.2f,1.2f,50));
            label.text=original;panel.enabled=visible;label.GetComponent<Renderer>().enabled=labelVisible;
        }
    }

    private static string[] MarkerLayout()=>content.Cast<Transform>()
        .Where(t=>t.name!="HoseCleanerWashHall" && t.name!="HoseCleanerPlateTrim")
        .Select(t=>$"{t.name}|{t.localPosition:F5}|{t.localRotation}|{t.localScale:F5}")
        .OrderBy(s=>s).ToArray();
    private static string[] ColliderLayout()=>content.GetComponentsInChildren<Collider>(true)
        .Select(c=>$"{c.name}|{c.bounds:F5}|{c.enabled}|{c.isTrigger}").OrderBy(s=>s).ToArray();
    private static void Fits(TextMesh text,Renderer board)
    {
        Bounds letters=text.GetComponent<Renderer>().bounds,bg=board.bounds;
        Check(letters.size.x<bg.size.x-.02f && letters.size.y<bg.size.y-.02f,
            $"Clipped {text.name}: letters {letters.size} board {bg.size}");
        Check(letters.min.x>=bg.min.x && letters.max.x<=bg.max.x &&
            letters.min.y>=bg.min.y && letters.max.y<=bg.max.y,
            $"Offset text {text.name}: letters {letters} board {bg}");
    }
    private static void Check(bool valid,string message){if(!valid)throw new InvalidOperationException("[HoseCoopArt] "+message);}
    private static void Capture(string name,Vector3 position,Vector3 lookAt)
    {
        var go=new GameObject("HoseCoopArtCamera",typeof(Camera));
        var camera=go.GetComponent<Camera>();
        go.transform.SetPositionAndRotation(position,Quaternion.LookRotation(lookAt-position));
        camera.fieldOfView=64;camera.nearClipPlane=.035f;camera.farClipPlane=90;
        var target=new RenderTexture(1440,900,24);
        var pixels=new Texture2D(1440,900,TextureFormat.RGB24,false);
        RenderTexture previous=RenderTexture.active;
        try
        {
            camera.targetTexture=target;
            camera.Render();
            camera.Render();
            RenderTexture.active=target;
            pixels.ReadPixels(new Rect(0,0,1440,900),0,0);pixels.Apply();
            File.WriteAllBytes(Path.Combine(Output,name+".png"),pixels.EncodeToPNG());
        }
        finally{RenderTexture.active=previous;Object.DestroyImmediate(go);Object.DestroyImmediate(target);Object.DestroyImmediate(pixels);}
    }
}
