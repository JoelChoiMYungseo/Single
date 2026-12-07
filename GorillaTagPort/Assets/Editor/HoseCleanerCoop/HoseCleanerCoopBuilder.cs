using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class HoseCleanerCoopBuilder
{
    public static void PrepareScene()
    {
        string project=Path.GetFileName(Path.GetDirectoryName(Application.dataPath));
        if (Application.unityVersion!="6000.1.9f1" || !project.StartsWith("HoseCleaner",StringComparison.Ordinal))
            throw new InvalidOperationException("Use an isolated HoseCleaner verification project with Unity6000.1.9f1.");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/HoseCleanerPort.unity");
        var content=GameObject.Find("HoseCleanerPortContent");
        if (!content) throw new InvalidOperationException("Missing existing wash-bay scene.");
        Build(content.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    // This is the single marker builder used by both art verification and final export.
    public static void Build(Transform content)
    {
        if (!content || content.name!="HoseCleanerPortContent") throw new ArgumentException("Expected HoseCleanerPortContent.");
        var green=PortBuildCommon.Material("HoseCoopReady",new Color(.2f,.8f,.5f));
        var yellow=PortBuildCommon.Material("HoseCoopPump",new Color(1,.7f,.2f));
        for (int i=0;i<5;i++)
        {
            Marker(content,"HosePump_"+i,new Vector3(i%2==0?1.8f:-1.8f,1.1f,10+8*i),Vector3.one,yellow);
            var status=content.Find("HoseStationStatus_"+i); if (status) Object.DestroyImmediate(status.gameObject);
            PortBuildCommon.Text(content,"HoseStationStatus_"+i,"ONE PUMPS - THE OTHER SPRAYS\nSWAP JOBS AFTER EACH CLEAN PLATE",
                new Vector3(0,2.55f,9+8*i),.075f);
        }
        for (int i=1;i<=2;i++)
        {
            Marker(content,"HoseReady_"+i,new Vector3(i==1?-1.5f:1.5f,1.2f,4),Vector3.one,green);
            Marker(content,"HoseNext_"+i,new Vector3(i==1?-1.2f:1.2f,1.2f,50),new Vector3(.66f,.48f,.14f),green);
            var old=content.Find("HoseNextLabel_"+i); if (old) Object.DestroyImmediate(old.gameObject);
            PortBuildCommon.Text(content,"HoseNextLabel_"+i,"SWIPE FOR\nNEXT AREA",
                new Vector3(i==1?-1.2f:1.2f,1.2f,49.91f),.08f);
        }
        HoseCleanerWashBay.Apply(content);
        foreach (string name in new[]{"HandPanel","HandPanelLabel","HoseNext_1","HoseNext_2","HoseNextLabel_1","HoseNextLabel_2"})
        {
            var item=content.Find(name);
            if (item && item.GetComponent<Renderer>()) item.GetComponent<Renderer>().enabled=false;
        }
        Debug.Log("[Hose Coop] Built actual markers, applied cooperative art, hid result panels.");
    }

    private static void Marker(Transform parent,string name,Vector3 position,Vector3 size,Material material)
    {
        var old=parent.Find(name); if (old) Object.DestroyImmediate(old.gameObject);
        var marker=PortBuildCommon.Cube(parent,name,position,size,material);
        Object.DestroyImmediate(marker.GetComponent<Collider>());
    }
}
