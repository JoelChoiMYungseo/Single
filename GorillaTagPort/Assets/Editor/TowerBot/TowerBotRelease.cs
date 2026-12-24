using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TowerBotRelease
{
    private const BindingFlags Static=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    private const BindingFlags Instance=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    private static string Project=>Path.GetDirectoryName(Application.dataPath);
    private static string Output=>Path.GetFullPath(Path.Combine(Project,"../GorillaTagPort/Exports/Tower-2.1.0-bot-qa"));
    private static bool readingReport;
    private static Type Sdk(string name)=>Assembly.Load("GT_CustomMapSupportEditor").GetType("GT_CustomMapSupportEditor."+name,true);
    private static object Call(Type type,string name,params object[] args)=>(type.GetMethod(name,Static)??throw new MissingMethodException(name)).Invoke(null,args);

    private static void Guard()
    {
        if (!Application.isBatchMode || Application.unityVersion!="6000.1.9f1" || Path.GetFileName(Project)!="TowerCoopVerify")
            throw new InvalidOperationException("Use TowerCoopVerify with Unity 6000.1.9f1 batch mode.");
    }

    public static void BuildAndValidate()
    {
        Guard();
        TowerBotBuilder.Build();
        VerifyScene();
        Configure();
        var validator=Sdk("MapValidator");
        if ((bool)Call(validator,"ValidateMap",false,false,false,false)) throw new InvalidOperationException(Messages(validator));
        Debug.Log("[Tower Coop Release] SDK VALIDATION PASS "+Messages(validator));
    }

    public static void BuildAndExport()
    {
        BuildAndValidate();
        Directory.CreateDirectory(Output);
        using(var sha=SHA256.Create())
        using(var file=File.OpenRead(Path.Combine(Application.dataPath,"Scripts/GT_CustomMapSupportEditor.dll")))
            if (BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")!="FD6C8C566AE4C65EF0D2F1D4C9EED2296C2A282E399363FD92120B13D9A2756F")
                throw new InvalidOperationException("Pinned SDK differs.");
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android) ||
            !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
            throw new InvalidOperationException("Android and Windows build support required.");
        var validator=Sdk("MapValidator");var exporter=Sdk("MapExporter");
        foreach (string platform in new[]{"StandaloneWindows64","Android"})
        {
            string previous=Path.Combine(Output,"native-build-report-"+platform+".json");
            if (File.Exists(previous)) File.Delete(previous);
        }
        Application.logMessageReceived+=CaptureReport;
        try
        {
            Call(exporter,"CreateMissingProjectFolders");Call(exporter,"ResetPerExportValues");Call(validator,"Reset");
            Call(exporter,"PackageScene_new",TowerBotBuilder.ScenePath);
            if ((bool)Call(validator,"HasErrors")) throw new InvalidOperationException(Messages(validator));
            string errors=(string)Call(exporter,"GetFormattedExportErrors");
            if (!string.IsNullOrWhiteSpace(errors)) throw new InvalidOperationException(errors);
            var origin=GameObject.Find("PortOrigin");
            if (!origin || Quaternion.Angle(origin.transform.rotation,Quaternion.identity)>.1f)
                throw new InvalidOperationException("Export origin must have identity rotation.");
            Call(exporter,"PackageMap",Path.Combine(Output,"TowerCoopPort.zip"));
            Debug.Log("[Tower Coop Release] WINDOWS AND ANDROID EXPORT COMPLETE "+Output);
        }
        finally
        {
            Application.logMessageReceived-=CaptureReport;
            Sdk("SceneChecker").GetField("disabled",Static).SetValue(null,false);
            EditorSceneManager.OpenScene(TowerBotBuilder.ScenePath);
        }
    }

    private static void CaptureReport(string message,string stack,LogType type)
    {
        string platform=message.Contains("Building Android Asset bundle") ? "StandaloneWindows64" :
            (message.Contains("Creating package.json file") ? "Android" : null);
        if (readingReport || platform==null) return;
        readingReport=true;
        try
        {
            var report=BuildReport.GetLatestReport();
            if (report==null) return;
            var s=report.summary;
            if (s.platform.ToString()!=platform) return;
            var evidence=new NativeReport { result=s.result.ToString(),resultValue=(int)s.result,platform=s.platform.ToString(),
                errors=s.totalErrors,warnings=s.totalWarnings,bytes=s.totalSize,
                started=s.buildStartedAt.ToUniversalTime().ToString("O"),ended=s.buildEndedAt.ToUniversalTime().ToString("O") };
            File.WriteAllText(Path.Combine(Output,"native-build-report-"+s.platform+".json"),JsonUtility.ToJson(evidence,true));
            File.Copy(Path.Combine(Project,"Library/LastBuild.buildreport"),Path.Combine(Output,"native-"+platform+".buildreport"),true);
            Debug.Log("[Tower Coop Release] CAPTURED PLATFORM REPORT "+JsonUtility.ToJson(evidence));
        }
        catch (Exception problem)
        {
            Debug.LogError("[Tower Coop Release] Platform report capture failed: "+problem);
        }
        finally { readingReport=false; }
    }

    public static void InspectBuildReport()
    {
        Guard();Directory.CreateDirectory(Output);
        var report=BuildReport.GetLatestReport();
        if (report==null) throw new InvalidOperationException("Missing native BuildReport.");
        var summary=report.summary;
        var evidence=new NativeReport { result=summary.result.ToString(),resultValue=(int)summary.result,
            platform=summary.platform.ToString(),errors=summary.totalErrors,warnings=summary.totalWarnings,bytes=summary.totalSize };
        File.WriteAllText(Path.Combine(Output,"native-build-report.json"),JsonUtility.ToJson(evidence,true));
        Debug.Log("[Tower Coop Release] NATIVE REPORT "+JsonUtility.ToJson(evidence));
        if (summary.result!=BuildResult.Succeeded || summary.totalErrors!=0)
            throw new InvalidOperationException("Native asset bundle build report failed.");
        foreach (string platform in new[]{"StandaloneWindows64","Android"})
        {
            string path=Path.Combine(Output,"native-build-report-"+platform+".json");
            if (!File.Exists(path)) throw new InvalidOperationException("Missing captured per-platform BuildReport: "+platform);
            var recorded=JsonUtility.FromJson<NativeReport>(File.ReadAllText(path));
            if (recorded.resultValue!=(int)BuildResult.Succeeded || recorded.errors!=0)
                throw new InvalidOperationException("Captured platform report failed: "+platform);
            Debug.Log("[Tower Coop Release] CAPTURED PLATFORM REPORT "+JsonUtility.ToJson(recorded));
        }
    }
    [Serializable] private sealed class NativeReport
    {
        public string result,platform,started,ended;public int resultValue,errors,warnings;public ulong bytes;
    }

    public static void VerifyScene()
    {
        var content=GameObject.Find("TowerPortContent").transform;
        if (!content.Find("TowerCoopArt")) throw new InvalidOperationException("Missing final cooperative art.");
        if (content.Find("TowerCoopArt").GetComponentsInChildren<Collider>(true).Length!=0)
            throw new InvalidOperationException("Static art added a climbing bypass.");
        int checkedSteps=0;
        foreach (var step in content.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name.StartsWith("CoopStep_")))
        {
            var renderer=step.GetComponent<MeshRenderer>();
            if (step.enabled || renderer.enabled || step.gameObject.isStatic || !step.GetComponent<MeshFilter>().sharedMesh.name.Contains("CooperativeGrip"))
                throw new InvalidOperationException("Conditional step starts open or lost dynamic single-renderer art: "+step.name);
            step.enabled=true;renderer.enabled=true;Physics.SyncTransforms();
            Vector3 point=step.transform.position+Vector3.up*(step.transform.lossyScale.y*.5f+.06f);
            if (!Physics.Raycast(point,Vector3.down,out RaycastHit hit,.13f) || hit.collider!=step)
                throw new InvalidOperationException("Opened step collision differs from visible grip "+step.name);
            step.enabled=false;renderer.enabled=false;checkedSteps++;
        }
        if (checkedSteps!=72) throw new InvalidOperationException("Expected 20/24/28 dynamic steps.");
        foreach (var label in content.GetComponentsInChildren<TextMesh>(true))
            if (!label.font || label.transform.lossyScale.x<=0 || label.transform.lossyScale.y<=0)
                throw new InvalidOperationException("Missing font or mirrored label "+label.name);
        if (content.GetComponentsInChildren<Collider>(true).Length!=79)
            throw new InvalidOperationException("Unexpected additional cooperative course collider.");
        TextAsset script=AssetDatabase.LoadAssetAtPath<TextAsset>(TowerBotBuilder.ScriptPath);
        if (!script || script.text!=TowerBotBuilder.Compose() || !script.text.Contains("2.1.0-bot-qa") || !script.text.Contains("SAFETY_LOCKED"))
            throw new InvalidOperationException("Cooperative script composition mismatch.");
        Debug.Log("[Tower Coop Release] GEOMETRY PASS 72 single-renderer step collision toggles, 79 total colliders, art bypass check, positive text fonts and exact cooperative source.");
    }

    private static void Configure()
    {
        Type type=Sdk("MapExportSettings");
        var settings=(UnityEngine.Object)Call(type,"GetOrCreateSettings");
        void Set(string name,object value)=>type.GetField(name,Instance).SetValue(settings,value);
        Type modeType=type.GetField("defaultGameMode",Instance).FieldType;
        object custom=Enum.Parse(modeType,"Custom",true);
        var modes=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(modeType));modes.Add(custom);
        Set("scenesToExport",new List<string>{TowerBotBuilder.ScenePath});Set("initialScenes",new List<string>{TowerBotBuilder.ScenePath});
        Set("availableGameModes",modes);Set("defaultGameMode",custom);
        Set("customGamemode",AssetDatabase.LoadAssetAtPath<TextAsset>(TowerBotBuilder.ScriptPath));
        Set("maxPlayers",2);Set("allowTwentyPlayerRooms",false);Set("devMode",false);Set("modioModId",0L);
        EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
    }
    private static string Messages(Type validator)
    {
        var messages=new List<string>();
        foreach (string name in new[]{"validationErrorsByScene","validationWarningsByScene"})
        {
            var entries=(IDictionary)validator.GetField(name,Static).GetValue(null);
            foreach (DictionaryEntry entry in entries)
                foreach (object value in (IEnumerable)entry.Value)
                    messages.Add(entry.Key+": "+value.GetType().GetField("_info",Instance)?.GetValue(value));
        }
        return messages.Count==0?"no SDK validation messages":string.Join(" | ",messages);
    }
}
