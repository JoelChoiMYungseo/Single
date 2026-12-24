using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class MagneticBotBuilder
{
    public const string ScenePath = "Assets/Scenes/MagneticPort.unity";

    public static void Build()
    {
        var scene = PortBuildCommon.OpenOrCopyScene(ScenePath);
        Transform content = PortBuildCommon.ResetContent("MagneticPortContent");
        Material cream = PortBuildCommon.Material("MagneticCoopCream", new Color(.82f,.79f,.65f));
        Material steel = PortBuildCommon.Material("MagneticCoopSteel", new Color(.09f,.25f,.29f));
        Material teal = PortBuildCommon.Material("MagneticCoopTeal", new Color(.07f,.72f,.77f));
        Material yellow = PortBuildCommon.Material("MagneticCoopYellow", new Color(1,.76f,.18f));
        Material orange = PortBuildCommon.Material("MagneticCoopOrange", new Color(.95f,.4f,.12f));
        Material green = PortBuildCommon.Material("MagneticCoopGreen", new Color(.12f,.8f,.45f));
        Box(content,"MC_EntryFloor",new Vector3(0,-.2f,4),new Vector3(12,.4f,8),cream);
        Box(content,"MC_ExitFloor",new Vector3(0,-.2f,72),new Vector3(12,.4f,8),cream);
        for (int index=1;index<=3;index++)
        {
            float origin=8+(index-1)*20;
            Box(content,"MC_NearBank_"+index,new Vector3(0,-.2f,origin+2.5f),new Vector3(12,.4f,5),cream);
            Box(content,"MC_FarBank_"+index,new Vector3(0,-.2f,origin+15.5f),new Vector3(12,.4f,9),cream);
            Box(content,"MC_Safety_"+index,new Vector3(0,-1.5f,origin+8),new Vector3(12,.3f,6),steel);
            var bridge=Box(content,"MC_Bridge_"+index,new Vector3(0,-.15f,origin+8),new Vector3(2.6f,.3f,6),steel);
            bridge.GetComponent<BoxCollider>().enabled=false;
            bridge.GetComponent<MeshRenderer>().enabled=false;
            Box(content,"MC_Near_"+index,new Vector3(-3,1.2f,origin+2),new Vector3(1.1f,.8f,.14f),teal,true);
            Box(content,"MC_Far_"+index,new Vector3(3,1.2f,origin+16),new Vector3(1.1f,.8f,.14f),yellow,true);
            Box(content,"MC_Retry_"+index,new Vector3(-4.5f,1.2f,origin+1),new Vector3(.7f,.5f,.14f),orange,true);
            Label(content,"MC_Status_"+index,new Vector3(0,2.8f,origin+2),.055f,
                "HOLD TEAL FOR YOUR PARTNER\nCROSS THEN HOLD YELLOW\nSWAP ROLES AND JOIN TOGETHER");
            Label(content,"MC_RetryLabel_"+index,new Vector3(-4.5f,1.8f,origin+1),.035f,"TOUCH TO RETRY");
        }
        for (int index=1;index<=2;index++)
        {
            float x=index==1 ? -1.8f : 1.8f;
            Box(content,"MC_Ready_"+index,new Vector3(x,.025f,4),new Vector3(2.4f,.05f,2.4f),index==1?teal:yellow,true);
            Box(content,"MC_Replay_"+index,new Vector3(x,.025f,73),new Vector3(2.4f,.05f,2.4f),green,true);
            Label(content,"MC_ReadyLabel_"+index,new Vector3(x,1.4f,4.8f),.04f,"PLAYER "+index+"\nENTER TO READY");
            Label(content,"MC_ReplayLabel_"+index,new Vector3(x,1.4f,74.2f),.04f,"ENTER TO REPLAY\nBOTH PLAYERS");
            Label(content,"MC_Role_"+index,new Vector3(index==1?-3.5f:3.5f,2.7f,6.5f),.05f,"PLAYER "+index+"\nWATCH YOUR PARTNER");
        }
        Label(content,"MC_Status",new Vector3(0,3,6.5f),.06f,"MAGNETIC RUN | TWO-PLAYER COOP\nBOTH ENTER YOUR READY CIRCLES\nTEAL HOLDS, YELLOW CROSSES");
        var art=typeof(MagneticBotBuilder).Assembly.GetType("MagneticCoopArt");
        if (art==null) throw new InvalidOperationException("MagneticCoopArt must be integrated before release.");
        art.GetMethod("Apply").Invoke(null,new object[]{content});
        CompanionMarkers.Build(content);
        ApplyInstructions(content);
        PortBuildCommon.SaveAndRegister(scene,ScenePath);
    }

    public static void ApplyInstructions(Transform content)
    {
        SetInstruction(content,"MC_Status","SOLO + BOT OR TWO PLAYERS\nENTER YOUR MARKED START CIRCLE\nFOLLOW YOUR ROLE AND BOT");
        SetInstruction(content,"MC_ReadyLabel_1","YOU: ENTER TO START\nBOT JOINS IN ABOUT 1.5S");
        SetInstruction(content,"MC_ReadyLabel_2","HUMAN OR BOT PARTNER\nREADY AFTER YOUR INPUT");
        for (int i=1;i<=2;i++)
            SetInstruction(content,"MC_ReplayLabel_"+i,"STEP OUT THEN RE-ENTER\nHUMAN INPUT STARTS REPLAY");
        SetInstruction(content,"MC_Role_1","YOU SWAP ROLES\nHUMAN JOINS: BOT EXITS\nFOLLOW TEAL / YELLOW");
        var companion=content.Find("PracticeCompanion/CompanionStatus").GetComponent<TextMesh>();
        companion.characterSize=.42f;
    }
    private static void SetInstruction(Transform content,string name,string value)
    {
        content.GetComponentsInChildren<TextMesh>(true).First(t=>t.name==name).text=value;
    }

    private static GameObject Box(Transform parent,string name,Vector3 position,Vector3 size,Material material,bool trigger=false)
    {
        var marker=GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name=name;
        marker.transform.SetParent(parent,false);
        marker.transform.localPosition=position;
        marker.GetComponent<BoxCollider>().size=size;
        marker.GetComponent<BoxCollider>().isTrigger=trigger;
        marker.GetComponent<MeshRenderer>().sharedMaterial=material;
        PortArt.Skin(marker,name+"Mesh",PortArt.Slab(0,0,0,size.x,size.y,size.z));
        return marker;
    }

    private static void Label(Transform parent,string name,Vector3 position,float scale,string value)
    {
        PortBuildCommon.Text(parent,name,value,position,scale);
        var text=parent.Find(name).GetComponent<TextMesh>();
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
        text.fontSize=48; text.characterSize=.8f;
        text.alignment=TextAlignment.Center;
    }
}
