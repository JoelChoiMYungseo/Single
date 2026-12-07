using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CoopAdventurePortBuilder
{
    public const string ScenePath = "Assets/Scenes/CoopAdventurePort.unity";
    public const string SourceManifest = "Assets/Port/CoopAdventure/CoopAdventureSources.json";
    private const string ScriptAsset = "Assets/Port/CoopAdventure/CoopAdventureRun.asset";

    [Serializable]
    private sealed class Sources { public string version; public int maxPlayers; public string scene; public string[] scripts; }

    [MenuItem("Tools/Coop Adventure/Build Campaign Map")]
    public static void Build()
    {
        Scene scene = PortBuildCommon.OpenOrCopyScene(ScenePath);
        Transform root = PortBuildCommon.ResetContent("CoopAdventureContent");
        Material floor = PortBuildCommon.Material("CoopFactoryCream", new Color(.66f,.57f,.39f));
        Material teal = PortBuildCommon.Material("CoopFactoryTeal", new Color(.07f,.25f,.25f));
        Material orange = PortBuildCommon.Material("CoopFactoryOrange", new Color(.95f,.43f,.12f));
        Material cyan = PortBuildCommon.Material("CoopRoleCyan", new Color(.13f,.77f,.81f));
        Material yellow = PortBuildCommon.Material("CoopRoleYellow", new Color(1,.78f,.2f));

        Transform entrance = Zone(root,"CoopEntranceContent",0);
        Transform magnetic = Zone(root,"CoopMagneticContent",8);
        Transform hose = Zone(root,"CoopHoseContent",28);
        Transform friend = Zone(root,"CoopFriendContent",28);
        Transform boss = Zone(root,"CoopBossContent",48);
        Transform exit = Zone(root,"CoopExitContent",70);

        PortBuildCommon.Cube(entrance,"CoopEntryFloor",new(0,-.2f,4),new(12,.4f,8),floor);
        PortBuildCommon.Cube(hose,"CoopRescueFloor",new(0,-.2f,10),new(12,.4f,20),floor);
        PortBuildCommon.Cube(boss,"CoopBossFloor",new(0,-.2f,11),new(20,.4f,22),floor);
        PortBuildCommon.Cube(exit,"CoopExitLanding",new(0,-.2f,14.5f),new(12,.4f,7),floor);
        // Magnetic builders own the two bridge surfaces and their low fall-catch geometry.
        PortBuildCommon.Cube(magnetic,"CoopBridgeCatch",new(0,-1.25f,10),new(12,.35f,20),teal);
        PortBuildCommon.Cube(exit,"CoopExitBridgeCatch",new(0,-1.25f,5.5f),new(12,.35f,11),teal);
        for (int slot=1;slot<=2;slot++)
        {
            float x=slot==1 ? -1.8f : 1.8f;
            var pad=PortBuildCommon.Cube(entrance,"CoopReadyPad_"+slot,new(x,.025f,4),new(2.4f,.05f,2.5f),slot==1?cyan:yellow);
            UnityEngine.Object.DestroyImmediate(pad.GetComponent<Collider>());
            Label(entrance,"CoopReadyLabel_"+slot,"PLAYER "+slot+"\nENTER TO READY",new(x,1.25f,4.75f),.072f);
        }
        var retry=PortBuildCommon.Cube(entrance,"CoopRetryPad",new(0,.03f,7),new(2.2f,.06f,1.5f),orange);
        UnityEngine.Object.DestroyImmediate(retry.GetComponent<Collider>());
        Label(entrance,"CoopRetryLabel","CHECKPOINT RETRY",new(0,1.7f,7.5f),.07f);
        Label(entrance,"CoopStatus","RESCUE YOUR FRIEND\nTWO PLAYERS NEEDED",new(0,3,6.8f),.09f);
        Label(exit,"CoopExitStatus","BRING YOUR FRIEND",new(0,3.6f,16.2f),.08f);

        BuildBossMarkers(boss,exit,orange);
        Call("CoopMagneticBuilder","Build",magnetic);
        Call("CoopMagneticExitBuilder","Build",exit);
        Call("CoopHoseBuilder","Build",hose);
        Call("CoopFriendBuilder","Build",friend);

        Call("CoopMagneticArt","ApplyEntrance",entrance);
        Call("CoopMagneticArt","Apply",magnetic);
        Call("CoopMagneticArt","ApplyExit",exit);
        Call("CoopHoseArt","Apply",hose);
        Call("CoopFriendArt","Apply",friend);
        Call("CoopBossArt","Apply",boss);
        Call("CoopBossArt","ApplyExit",exit);

        // SDK GameObject lookup must see state roots before Luau changes visibility.
        foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
            node.gameObject.SetActive(true);
        AttachCampaign(root.parent.gameObject);
        PortBuildCommon.SaveAndRegister(scene,ScenePath);
        Debug.Log("[CoopAdventure] Campaign shell and available gameplay/art modules built.");
    }

    private static Transform Zone(Transform root,string name,float z)
    {
        var zone=new GameObject(name).transform;
        zone.SetParent(root,false);
        zone.localPosition=new Vector3(0,0,z);
        return zone;
    }

    private static void Label(Transform parent,string name,string text,Vector3 point,float size)
    {
        PortBuildCommon.Text(parent,name,text,point,size);
        var mesh=parent.Find(name).GetComponent<TextMesh>();
        mesh.alignment=TextAlignment.Center;
    }

    private static void BuildBossMarkers(Transform boss,Transform exit,Material orange)
    {
        var shield=PortBuildCommon.Cube(boss,"CoopBossShield",new(0,1.25f,15),Vector3.one*.1f,orange);
        UnityEngine.Object.DestroyImmediate(shield.GetComponent<Collider>());
        shield.GetComponent<MeshRenderer>().enabled=false;
        var core=PortBuildCommon.Cube(boss,"CoopBossWeakpoint",new(0,1.2f,13.5f),new Vector3(.53f,.24f,.20f)*2,orange);
        UnityEngine.Object.DestroyImmediate(core.GetComponent<Collider>());
        core.GetComponent<MeshRenderer>().enabled=false;
        var barrier=PortBuildCommon.Cube(boss,"CoopBossBarrier",new(0,1.5f,21.5f),new(20,3,.25f),orange);
        barrier.GetComponent<MeshRenderer>().enabled=false;
        var gate=PortBuildCommon.Cube(exit,"CoopExitGate",new(0,1.7f,13),new(4.48f,3.4f,.48f),orange);
        gate.GetComponent<MeshRenderer>().enabled=false;
        for (int slot=1;slot<=2;slot++)
        {
            var blade=PortBuildCommon.Cube(boss,"CoopBlade_"+slot,new(0,-20,0),Vector3.one,orange);
            UnityEngine.Object.DestroyImmediate(blade.GetComponent<Collider>());
            PortArt.Skin(blade,"CoopGuardianToyBlade",
                PortArt.Slab(0,0,.56f,.07f,.025f,.96f),
                PortArt.Slab(0,0,.065f,.24f,.035f,.07f),
                PortArt.Slab(0,0,-.07f,.055f,.055f,.18f));
        }
    }

    private static bool Call(string typeName,string method,params Transform[] parents)
    {
        Type type=typeof(CoopAdventurePortBuilder).Assembly.GetType(typeName);
        if (type==null) { Debug.LogWarning("[CoopAdventure] Pending builder "+typeName); return false; }
        var signature=new Type[parents.Length];
        for (int i=0;i<signature.Length;i++) signature[i]=typeof(Transform);
        var entry=type.GetMethod(method,BindingFlags.Public|BindingFlags.Static,null,signature,null);
        if (entry==null) { Debug.LogWarning("[CoopAdventure] Pending hook "+typeName+"."+method); return false; }
        var args=new object[parents.Length];
        for(int i=0;i<parents.Length;i++) args[i]=parents[i];
        entry.Invoke(null,args);
        return true;
    }

    public static string ComposeSource()
    {
        Sources manifest=JsonUtility.FromJson<Sources>(File.ReadAllText(SourceManifest));
        if(manifest.maxPlayers!=2 || manifest.scene!=ScenePath) throw new InvalidDataException("Campaign source manifest");
        var fragments=new List<string>();
        foreach(string file in manifest.scripts)
        {
            fragments.Add(File.ReadAllText(Path.Combine("Assets/Port",file)));
            if(file=="HandHit.txt") fragments.Add("build = \"" + manifest.version + "\"");
        }
        return string.Join("\n",fragments);
    }

    private static void AttachCampaign(GameObject mapRoot)
    {
        var generated=new TextAsset(ComposeSource());
        var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptAsset);
        if(asset==null) { AssetDatabase.CreateAsset(generated,ScriptAsset); asset=generated; }
        else { EditorUtility.CopySerialized(generated,asset); EditorUtility.SetDirty(asset); UnityEngine.Object.DestroyImmediate(generated); }
        var descriptor=new SerializedObject(mapRoot.GetComponent("MapDescriptor"));
        descriptor.FindProperty("CustomGamemode").objectReferenceValue=asset;
        descriptor.ApplyModifiedPropertiesWithoutUndo();
    }
}

