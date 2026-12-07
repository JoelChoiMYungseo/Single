using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CoopSamuraiArtVerify
{
    private static string Output => Environment.GetEnvironmentVariable("COOP_SAMURAI_REPORT")
        ?? Path.Combine(Path.GetDirectoryName(Application.dataPath), "SamuraiArtVerification");

    public static void Run()
    {
        Directory.CreateDirectory(Output);
        CoopBossArt.BuildPrefabs();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var boss = new GameObject("CoopBossContent").transform;
        var exit = new GameObject("CoopExitContent").transform;
        boss.position = new Vector3(0,0,48);
        exit.position = new Vector3(0,0,70);
        Marker(boss,"CoopBossShield",new Vector3(0,1.25f,15),new Vector3(2.9f,2.9f,.16f));
        Marker(boss,"CoopBossWeakpoint",new Vector3(0,1.2f,13.5f),new Vector3(1.06f,.48f,.4f));
        Marker(exit,"CoopExitGate",new Vector3(0,1.7f,13),new Vector3(4.48f,3.4f,.48f));
        foreach (int slot in new[]{1,2})
        {
            var blade=new GameObject("CoopBlade_"+slot,typeof(MeshFilter),typeof(MeshRenderer));
            blade.transform.SetParent(boss,false);
            blade.transform.localPosition=new Vector3(0,-20,0);
        }
        var before = Colliders();
        CoopBossArt.Apply(boss);
        CoopBossArt.ApplyExit(exit);
        CoopBossArt.Apply(boss);
        CoopBossArt.ApplyExit(exit);
        Require(before == Colliders(), "Art changed interaction transforms/colliders.");
        Require(boss.Find(CoopBossArt.BossRoot) != null, "Missing boss art.");
        Require(boss.Cast<Transform>().Count(t=>t.name==CoopBossArt.BossRoot)==1, "Duplicate boss art.");
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "QA floor";
        floor.transform.position = new Vector3(0,-.2f,68);
        floor.transform.localScale = new Vector3(20,.4f,42);
        floor.GetComponent<Renderer>().sharedMaterial = Solid("QAFloor",new Color(.58f,.53f,.43f));
        // Eye-level views use opaque geometry and the same UberShader as the delivery prefabs.
        var camera = new GameObject("QA camera").AddComponent<Camera>();
        camera.nearClipPlane = .06f;
        camera.farClipPlane = 100;
        camera.fieldOfView = 66;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.16f,.24f,.26f);
        Render(camera,new Vector3(0,1.62f,54.5f),new Vector3(0,2.2f,63),"01-shielded.png");
        Visible("CoopGuardianShieldIntact",false);
        Visible("CoopGuardianWeakLocked",false);
        Visible("CoopGuardianShieldBroken",true);
        Visible("CoopGuardianWeakExposed",true);
        GameObject.Find("CoopGuardianInstruction").GetComponent<TextMesh>().text = "PARTNER: CUT THE BRIGHT CORE";
        Render(camera,new Vector3(1.7f,1.62f,58),new Vector3(0,1.9f,62),"02-exposed.png");
        Visible("CoopGuardianRolesRound1",false);
        Visible("CoopGuardianRolesRound2",true);
        Visible("CoopGuardianWeakExposed",false);
        Visible("CoopGuardianWeakCut",true);
        GameObject.Find("CoopGuardianInstruction").GetComponent<TextMesh>().text = "SWAP ROLES";
        Render(camera,new Vector3(0,1.62f,54.5f),new Vector3(0,2.2f,63),"03-role-swap.png");
        Render(camera,new Vector3(0,1.62f,77),new Vector3(0,2.1f,83),"04-gate-closed.png");
        Visible("CoopExitClosed",false);
        Visible("CoopExitOpen",true);
        Visible("CoopExitSuccess",true);
        Render(camera,new Vector3(0,1.62f,77),new Vector3(0,2.1f,83),"05-gate-open.png");

        var weak = GameObject.Find("CoopGuardianWeakExposed").GetComponent<Renderer>().bounds;
        Require(weak.Contains(new Vector3(0,1.2f,61.5f)), "Weakpoint face moved away from contract.");
        foreach (int slot in new[]{1,2})
        {
            var blade=GameObject.Find("CoopBlade_"+slot);
            Require(blade.GetComponent<MeshFilter>().sharedMesh != null, "Missing hand sword mesh");
            Require(blade.transform.localPosition==new Vector3(0,-20,0),"Blade marker transform changed");
        }
        var stateNames = new[]{"CoopGuardianShieldIntact","CoopGuardianShieldBroken","CoopGuardianWeakLocked",
            "CoopGuardianWeakExposed","CoopGuardianWeakCut","CoopGuardianRolesRound1","CoopGuardianRolesRound2",
            "CoopExitClosed","CoopExitOpen","CoopExitSuccess"};
        foreach (var name in stateNames)
        {
            var obj=GameObject.Find(name);
            Require(obj != null && obj.GetComponent<MeshRenderer>() != null, "Runtime state lookup: "+name);
        }
        long triangles=0;
        foreach(var filter in boss.GetComponentsInChildren<MeshFilter>().Concat(exit.GetComponentsInChildren<MeshFilter>()))
        {
            var mesh=filter.sharedMesh;
            Require(mesh != null && mesh.colors.Length==mesh.vertexCount,"Missing colors "+filter.name);
            triangles+=mesh.triangles.Length/3;
        }
        File.WriteAllText(Path.Combine(Output,"verification.txt"),
            $"Unity {Application.unityVersion}\nAll states active and individually renderable.\n"+
            $"Apply is repeatable. Code collider signatures preserved.\n"+
            $"Combined boss/exit meshes {triangles} triangles including mutually exclusive states.\n"+
            "Preview states staged in Editor. Runtime and Quest checks pending.\n");
        Debug.Log("[CoopSamuraiArtQA] Passed. Triangles including all states: "+triangles);
        AssetDatabase.SaveAssets();
    }

    private static Material Solid(string name,Color color)
    {
        var material=new Material(Shader.Find("GorillaTag/UberShader")){name=name};
        material.SetColor("_BaseColor",color);
        return material;
    }

    private static void Marker(Transform parent,string name,Vector3 position,Vector3 size)
    {
        var marker=new GameObject(name,typeof(BoxCollider));
        marker.transform.SetParent(parent,false);
        marker.transform.localPosition=position;
        marker.GetComponent<BoxCollider>().size=size;
        marker.GetComponent<BoxCollider>().isTrigger=true;
    }

    private static string Colliders() => string.Join("|",Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)
        .OrderBy(c=>c.name).Select(c=>$"{c.name}:{c.transform.position}:{c.size}:{c.isTrigger}"));

    private static void Visible(string name,bool visible) =>
        GameObject.Find(name).GetComponent<MeshRenderer>().enabled=visible;

    private static void Require(bool valid,string message)
    {
        if(!valid) throw new InvalidOperationException(message);
    }

    private static void Render(Camera camera,Vector3 point,Vector3 target,string name)
    {
        camera.transform.SetPositionAndRotation(point,Quaternion.LookRotation(target-point));
        var texture=new RenderTexture(1440,900,24){antiAliasing=4};
        camera.targetTexture=texture;
        camera.Render();
        RenderTexture.active=texture;
        var image=new Texture2D(1440,900,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,1440,900),0,0);
        image.Apply();
        File.WriteAllBytes(Path.Combine(Output,name),image.EncodeToPNG());
        RenderTexture.active=null;
        camera.targetTexture=null;
        Object.DestroyImmediate(image);
        Object.DestroyImmediate(texture);
    }
}
