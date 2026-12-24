using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Independent cooperative scene generation and pinned SDK export.</summary>
public static class PlungerBotRelease
{
    private const string ScenePath = "Assets/Scenes/PlungerPort.unity";
    private const string ScriptPath = "Assets/Port/PlungerBot/PlungerBot.asset";
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.GetFullPath(Path.Combine(Project, "../GorillaTagPort/Exports/Plunger-2.1.0-bot-qa"));
    private static Type SdkType(string name) => Assembly.Load("GT_CustomMapSupportEditor").GetType("GT_CustomMapSupportEditor." + name, true);
    private static object Call(Type type, string name, params object[] values) => type.GetMethod(name, Static).Invoke(null, values);

    // Art verification uses this exact builder. It does not export or attach a release.
    public static void BuildScene()
    {
        SevenPortBuilders.BuildPlunger();
        var content = GameObject.Find("PlungerPortContent").transform;
        var blue = PortBuildCommon.Material("PlungerCoopHold", new Color(.22f,.78f,1));
        var green = PortBuildCommon.Material("PlungerCoopDock", new Color(.18f,.82f,.46f));
        var orange = PortBuildCommon.Material("PlungerCoopLaunch", new Color(1,.63f,.18f));
        Marker(content,"CoopHoldPad",new Vector3(1.5f,1.3f,9.2f),new Vector3(.5f,.5f,.35f),blue);
        Marker(content,"CoopDock",new Vector3(0,.05f,18),new Vector3(6,.08f,3),green);
        Marker(content,"CoopSocketCue",new Vector3(-1.7f,1.5f,12),Vector3.one*.22f,orange);
        for (int i=1;i<=2;i++)
        {
            Vector3 position=new(i==1 ? -.8f : .8f,1.4f,6);
            Marker(content,"CoopPanel"+i,position,new Vector3(.66f,.48f,.14f),i==1 ? blue : orange);
            PortBuildCommon.Text(content,"CoopPanelLabel"+i,"P"+i+" SWIPE\nTO RESUME",position+new Vector3(0,0,-.09f),.021f);
        }
        PlungerLaunchArt.Apply(content);
        PlungerCoopArt.Apply(content);
        CompanionMarkers.Build(content);
        GameObject.Find("EntryInstruction").GetComponent<TextMesh>().text="SOLO + BOT OR TWO PLAYERS";
        GameObject.Find("CoopEntrySummary").GetComponent<TextMesh>().text="SOLO + BOT OR TWO PLAYERS\nENTER THE MARKED START AREA\nFOLLOW YOUR ROLE AND BOT";
        GameObject.Find("PlungerStatus").GetComponent<TextMesh>().text="SOLO + BOT OR TWO PLAYERS\nENTER THE MARKED START AREA\nFOLLOW YOUR ROLE AND BOT";
        content.Find("PlungerLaunchArt/RecoveryTutorial/Instruction").GetComponent<TextMesh>().text=
            "SOLO: BOT JOINS AFTER 1.5 SECONDS\nSWIPE YOUR PANEL TO RESUME\nREAL PARTNER REPLACES BOT";
        GameObject.Find("GoalZoneInstruction").GetComponent<TextMesh>().text="TEAM EXIT\nMEET YOUR HUMAN OR BOT PARTNER";
        foreach(var text in content.GetComponentsInChildren<TextMesh>(true))
            text.text=text.text.Replace("TWO PLAYERS TO CONTINUE","SOLO + BOT OR TWO PLAYERS")
                .Replace("WAITING FOR A PARTNER","SOLO + BOT OR TWO PLAYERS")
                .Replace("BOTH SWIPE YOUR OWN PANEL","SWIPE YOUR PANEL | BOT FOLLOWS");
        foreach (string name in new[] {"HandPanel","HandPanelLabel","CoopPanel1","CoopPanel2","CoopPanelLabel1","CoopPanelLabel2","AimMarker"})
            GameObject.Find(name).GetComponent<Renderer>().enabled=false;
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[PlungerCoop] Exact cooperative nodes and current art generated.");
    }

    private static void Marker(Transform content,string name,Vector3 position,Vector3 size,Material material)
    {
        var marker=PortBuildCommon.Cube(content,name,position,size,material);
        UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
    }

    public static void BuildAndExport()
    {
        if (!Application.isBatchMode || Application.unityVersion!="6000.1.9f1" || Path.GetFileName(Project)!="PlungerCoopVerify")
            throw new InvalidOperationException("Use PlungerCoopVerify with Unity6000.1.9f1 batch mode.");
        string temporary=Path.GetFullPath(Path.Combine(Project,"TempPlungerCoopSDK"));
        if (!Path.GetFullPath(Application.temporaryCachePath).StartsWith(temporary+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("SDK temporary path is not isolated.");
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
            throw new InvalidOperationException("Android Build Support missing.");
        Directory.CreateDirectory(Output);
        BuildScene();
        string code=File.ReadAllText(Path.Combine(Application.dataPath,"Port/MultiplayerCommon.txt"))+"\n"+
            File.ReadAllText(Path.Combine(Application.dataPath,"Port/CompanionCommon.txt"))+"\n"+
            File.ReadAllText(Path.Combine(Application.dataPath,"Port/PlungerBot/PlungerBot.txt"));
        if (!code.Contains("2.1.0-bot-qa") || !code.Contains("TEAM_CLEAR") || code.Contains("SinglePlungerNet"))
            throw new InvalidOperationException("Wrong cooperative source.");
        var script=AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath);
        var updated=new TextAsset(code);
        if (!script) { AssetDatabase.CreateAsset(updated,ScriptPath); script=AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath); }
        else { EditorUtility.CopySerialized(updated,script); EditorUtility.SetDirty(script); UnityEngine.Object.DestroyImmediate(updated); }
        var root=GameObject.Find("MapRoot");
        var descriptor=root.GetComponents<MonoBehaviour>().Single(item=>item && item.GetType().Name=="MapDescriptor");
        var serialized=new SerializedObject(descriptor);
        serialized.FindProperty("CustomGamemode").objectReferenceValue=script;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Configure(script);
        var validator=SdkType("MapValidator");
        if ((bool)Call(validator,"ValidateMap",false,false,false,false)) throw new InvalidOperationException(Messages(validator));
        Debug.Log("[PlungerCoop] SDK VALIDATION PASS "+Messages(validator));
        var exporter=SdkType("MapExporter");
        Application.logMessageReceived+=CaptureReport;
        try
        {
            Call(exporter,"CreateMissingProjectFolders"); Call(exporter,"ResetPerExportValues"); Call(validator,"Reset");
            Call(exporter,"PackageScene_new",ScenePath);
            if ((bool)Call(validator,"HasErrors")) throw new InvalidOperationException(Messages(validator));
            string errors=(string)Call(exporter,"GetFormattedExportErrors");
            if (!string.IsNullOrWhiteSpace(errors)) throw new InvalidOperationException(errors);
            Call(exporter,"PackageMap",Path.Combine(Output,"PlungerPort.zip"));
            SaveReport("final");
            Debug.Log("[PlungerCoop] EXPORT COMPLETE "+Output);
        }
        finally
        {
            Application.logMessageReceived-=CaptureReport;
            SdkType("SceneChecker").GetField("disabled",Static).SetValue(null,false);
            EditorSceneManager.OpenScene(ScenePath);
        }
    }

    private static void Configure(TextAsset script)
    {
        var type=SdkType("MapExportSettings");
        var settings=(UnityEngine.Object)Call(type,"GetOrCreateSettings");
        void Set(string name,object value)=>type.GetField(name,Instance).SetValue(settings,value);
        Type mode=type.GetField("defaultGameMode",Instance).FieldType;
        object custom=Enum.Parse(mode,"Custom",true);
        var modes=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(mode)); modes.Add(custom);
        Set("scenesToExport",new List<string>{ScenePath}); Set("initialScenes",new List<string>{ScenePath});
        Set("availableGameModes",modes); Set("defaultGameMode",custom); Set("customGamemode",script);
        Set("maxPlayers",2); Set("allowTwentyPlayerRooms",false); Set("devMode",false); Set("modioModId",0L);
        EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets();
    }
    private static string Messages(Type validator)
    {
        var messages=new List<string>();
        foreach (string name in new[]{"validationErrorsByScene","validationWarningsByScene"})
            foreach (DictionaryEntry entry in (IDictionary)validator.GetField(name,Static).GetValue(null))
                foreach (object item in (IEnumerable)entry.Value) messages.Add(entry.Key+": "+item.GetType().GetField("_info",Instance)?.GetValue(item));
        return messages.Count==0 ? "0 messages" : string.Join(" | ",messages);
    }
    private static void CaptureReport(string message,string stack,LogType type)
    {
        if (message.Contains("Build Finished")) SaveReport("observed");
        if (message.Contains("Building Android Asset bundle")) PreserveNativeReport("StandaloneWindows64");
        if (message.Contains("Creating package.json file")) PreserveNativeReport("Android");
    }
    private static void PreserveNativeReport(string platform)
    {
        SaveReport("completed-"+platform);
        string path=Path.Combine(Project,"Library/LastBuild.buildreport");
        if (File.Exists(path)) File.Copy(path,Path.Combine(Output,"native-"+platform+".buildreport"),true);
    }
    private static void SaveReport(string suffix)
    {
        var report=BuildReport.GetLatestReport();
        if (report==null) return;
        var summary=report.summary;
        string json="{\"platform\":\""+summary.platform+"\",\"result\":\""+summary.result+"\",\"errors\":"+summary.totalErrors+
            ",\"warnings\":"+summary.totalWarnings+",\"bytes\":"+summary.totalSize+"}";
        File.WriteAllText(Path.Combine(Output,"build-report-"+summary.platform+"-"+suffix+".json"),json);
    }
    public static void InspectBuildReport()
    {
        Directory.CreateDirectory(Output); SaveReport("reloaded");
        var summary=BuildReport.GetLatestReport().summary;
        if (summary.result!=BuildResult.Succeeded || summary.totalErrors!=0) throw new InvalidOperationException("Native build report failed.");
        Debug.Log("[PlungerCoop] RELOADED BUILD REPORT "+summary.platform+" "+summary.result+" errors="+summary.totalErrors);
    }
}
