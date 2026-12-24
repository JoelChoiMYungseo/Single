using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Actual independent two-person Tower map, including its SDK interaction objects.</summary>
public static class TowerBotBuilder
{
    public const string ScenePath = "Assets/Scenes/TowerCoopPort.unity";
    public const string ScriptPath = "Assets/Port/TowerBot/TowerBot.asset";

    [MenuItem("Tools/Tower Bot/Build Practice Map")]
    public static void Build()
    {
        var scene = PortBuildCommon.OpenOrCopyScene(ScenePath);
        Transform content = PortBuildCommon.ResetContent("TowerPortContent");
        Material stone = PortBuildCommon.Material("TowerStone", new Color(.36f,.50f,.59f));
        Material green = PortBuildCommon.Material("TowerCoopStep", new Color(.22f,.88f,.45f));
        Material blue = PortBuildCommon.Material("TowerCoopHold", new Color(.12f,.48f,1));
        Material gold = PortBuildCommon.Material("TowerCoopLock", new Color(1,.74f,.12f));
        Material mint = PortBuildCommon.Material("TowerGoal", new Color(.18f,.82f,.62f));
        PortBuildCommon.Cube(content,"EntryBridge",new Vector3(0,-.25f,2.5f),new Vector3(2.8f,.5f,5),stone);
        Vector2[] corners = { new Vector2(-.85f,5.25f),new Vector2(.85f,5.25f),new Vector2(.85f,6.75f),new Vector2(-.85f,6.75f) };
        for (int stage=1;stage<=3;stage++)
        {
            float x=(stage-1)*12;
            float top=13.5f+(stage-1)*2.6f;
            int count=20+(stage-1)*4;
            PortBuildCommon.Cube(content,"StartGround_L"+stage,new Vector3(x,-.25f,6),new Vector3(7,.5f,stage==1?5:8),stone);
            PortBuildCommon.Cube(content,"GoalPlatform_L"+stage,new Vector3(x,top-.2f,6),new Vector3(3.5f,.4f,3.5f),mint);
            for (int i=1;i<=count;i++)
            {
                Vector2 corner=corners[(i-1)%4];
                float width=stage==1?1.8f:(stage==2?1.6f:1.4f);
                GameObject step=PortBuildCommon.Cube(content,$"CoopStep_L{stage}_{i}",new Vector3(x+corner.x,.65f*i-.16f,corner.y),new Vector3(width,.32f,width),green);
                step.isStatic=false;
                step.GetComponent<MeshRenderer>().enabled=false;
                step.GetComponent<BoxCollider>().enabled=false;
            }
            Label(content,"CoopStatus_L"+stage,"SOLO + BOT OR TWO PLAYERS\nENTER THE MARKED START AREA\nFOLLOW YOUR ROLE AND BOT",new Vector3(x+1.95f,1.55f,3.92f));
            Label(content,"CoopSummitStatus_L"+stage,"CLIMBER - LOCK THE PATH\nTHEN BOTH REACH THIS SUMMIT\nCONFIRM TOGETHER TO SWAP ROLES",new Vector3(x,top+2.3f,7.9f));
            Panel(content,"HoldPanel_L"+stage,new Vector3(x-2.4f,1.25f,4.5f),blue,"HOLDER\nKEEP HAND ON");
            Panel(content,"LockPanel_L"+stage,new Vector3(x,top+1.2f,6.8f),gold,"CLIMBER\nLOCK THE PATH");
            Panel(content,"NextA_L"+stage,new Vector3(x-1,top+1.2f,6.8f),blue,"PLAYER A\nCONFIRM");
            Panel(content,"NextB_L"+stage,new Vector3(x+1,top+1.2f,6.8f),gold,"PLAYER B\nCONFIRM");
        }
        TowerCoopArt.ApplyCoop(content);
        CompanionMarkers.Build(content);
        for (int stage=1;stage<=3;stage++)
        {
            Transform tutorial=content.Find("TowerCoopArt/CoopTutorialText_L"+stage);
            if (tutorial==null) throw new InvalidOperationException("Missing bot tutorial board.");
            tutorial.GetComponent<TextMesh>().text="SOLO + BOT OR TWO PLAYERS\nBOT JOINS AFTER 1.5 SECONDS\nSWAP ROLES / HUMAN REPLACES BOT";
        }
        ConfigureSky(content.parent);
        AttachScript();
        PortBuildCommon.SaveAndRegister(scene,ScenePath);
        Debug.Log("[Tower Coop] Actual two-player scene built: 20/24/28 conditional steps, hold/lock/A/B panels and cooperative art.");
    }

    public static string Compose() => File.ReadAllText(Path.Combine(Application.dataPath,"Port/CompanionCommon.txt"))+"\n"+  File.ReadAllText(Path.Combine(Application.dataPath,"Port/MultiplayerCommon.txt"))+"\n"+
        File.ReadAllText(Path.Combine(Application.dataPath,"Port/TowerBot/TowerBot.txt"));

    private static void AttachScript()
    {
        TextAsset asset=AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath);
        var updated=new TextAsset(Compose());
        if (asset==null) AssetDatabase.CreateAsset(updated,ScriptPath);
        else { EditorUtility.CopySerialized(updated,asset);EditorUtility.SetDirty(asset);UnityEngine.Object.DestroyImmediate(updated); }
        asset=AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath);
        var descriptor=new SerializedObject(GameObject.Find("MapRoot").GetComponent("MapDescriptor"));
        descriptor.FindProperty("CustomGamemode").objectReferenceValue=asset;
        descriptor.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Panel(Transform parent,string name,Vector3 position,Material material,string title)
    {
        GameObject panel=PortBuildCommon.Cube(parent,name,position,new Vector3(.66f,.48f,.14f),material);
        UnityEngine.Object.DestroyImmediate(panel.GetComponent<Collider>());
        Label(parent,name+"Label",title,position+new Vector3(0,0,-.09f));
        TextMesh label=parent.Find(name+"Label").GetComponent<TextMesh>();
        label.transform.localScale=Vector3.one*.08f;
        label.characterSize=.35f;
    }

    private static void Label(Transform parent,string name,string title,Vector3 position)
    {
        PortBuildCommon.Text(parent,name,title,position);
        TextMesh text=parent.Find(name).GetComponent<TextMesh>();
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
        text.alignment=TextAlignment.Center;
    }

    private static void ConfigureSky(Transform root)
    {
        Cubemap sky=AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/Port/TowerClimb/CanyonSky.png");
        if (sky==null) throw new InvalidOperationException("Missing Tower canyon sky.");
        var descriptor=new SerializedObject(root.GetComponent("MapDescriptor"));
        descriptor.FindProperty("AddSkybox").boolValue=true;
        descriptor.FindProperty("CustomSkybox").objectReferenceValue=sky;
        descriptor.FindProperty("CustomSkyboxTint").colorValue=Color.white;
        descriptor.ApplyModifiedPropertiesWithoutUndo();
        RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>("Assets/Port/TowerClimb/CanyonSky.mat");
    }
}
