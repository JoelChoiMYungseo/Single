using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class MagneticBotRelease
{
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private const string ScriptPath = "Assets/Port/MagneticBot/MagneticBot.asset";
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.GetFullPath(Path.Combine(Project,"../GorillaTagPort/Exports/Magnetic-2.1.0-bot-qa"));
    private static Type Sdk(string name) => Assembly.Load("GT_CustomMapSupportEditor").GetType("GT_CustomMapSupportEditor."+name,true);
    private static object Call(Type type,string method,params object[] args) => type.GetMethod(method,Static).Invoke(null,args);

    [Serializable] private sealed class Sources { public string version; public int maxPlayers; public string scene; public string[] scripts; }
    [Serializable] private sealed class NativeReport
    {
        public string platform,result,outputPath,observedAt,bundleSHA256;
        public int resultValue;
        public int errors,warnings;
        public ulong bytes;
    }

    private static void RequireEditor()
    {
        if (!Application.isBatchMode || Application.unityVersion!="6000.1.9f1" || Path.GetFileName(Project)!="MagneticBotVerify")
            throw new InvalidOperationException("Use MagneticBotVerify and Unity 6000.1.9f1 batch mode.");
    }

    public static string Compose()
    {
        var manifest=JsonUtility.FromJson<Sources>(File.ReadAllText(Path.Combine(Application.dataPath,"Port/MagneticBot/Sources.json")));
        if (manifest.version!="2.1.0-bot-qa" || manifest.maxPlayers!=2 || manifest.scene!="MagneticPort")
            throw new InvalidDataException("Two-player source identity guard failed.");
        var fragments=new List<string>();
        foreach (string file in manifest.scripts)
        {
            fragments.Add(File.ReadAllText(Path.Combine(Application.dataPath,"Port",file)));
            if (file=="HandHit.txt") fragments.Add("build = \""+manifest.version+"\"");
        }
        string source=string.Join("\n",fragments);
        if (!source.Contains("SingleMagneticBot21") || source.Contains("SingleMagneticNet") || source.Contains("Trial.name=") || source.Contains("CoopAdventure/"))
            throw new InvalidDataException("Unexpected gameplay source composition.");
        return source;
    }

    public static void BuildAndExport()
    {
        RequireEditor();
        Directory.CreateDirectory(Output);
        Debug.Log("[Magnetic Coop] ISOLATION project="+Project+" temp="+Path.GetTempPath()+" SDK cache="+Application.temporaryCachePath);
        using (var sha=SHA256.Create())
        using (var stream=File.OpenRead(Path.Combine(Application.dataPath,"Scripts/GT_CustomMapSupportEditor.dll")))
            if (BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!="FD6C8C566AE4C65EF0D2F1D4C9EED2296C2A282E399363FD92120B13D9A2756F")
                throw new InvalidOperationException("Pinned SDK changed.");
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android) ||
            !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
            throw new InvalidOperationException("Android and Windows build support are required.");
        MagneticBotBuilder.Build();
        var scene=EditorSceneManager.GetActiveScene();
        var root=GameObject.Find("MagneticPortContent");
        var signature=Colliders(root);
        MagneticCoopArt.Apply(root.transform);
        MagneticBotBuilder.ApplyInstructions(root.transform);
        if (!signature.SequenceEqual(Colliders(root))) throw new InvalidOperationException("Art reapplication changed gameplay colliders.");
        VerifyBridgeGaps();
        foreach (var text in root.GetComponentsInChildren<TextMesh>(true))
        {
            if (!text.font || !text.font.material) throw new InvalidOperationException("Missing real font on "+text.name);
            if (text.transform.lossyScale.x<=0 || text.transform.lossyScale.y<=0 || text.transform.lossyScale.z<=0)
                throw new InvalidOperationException("Mirrored instruction label "+text.name);
        }
        string code=Compose();
        var script=AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath);
        var updated=new TextAsset(code);
        if (!script) { AssetDatabase.CreateAsset(updated,ScriptPath); script=AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath); }
        else { EditorUtility.CopySerialized(updated,script); EditorUtility.SetDirty(script); UnityEngine.Object.DestroyImmediate(updated); }
        var descriptor=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<MonoBehaviour>(true))
            .Single(x=>x && x.GetType().Name=="MapDescriptor");
        var serialized=new SerializedObject(descriptor);
        serialized.FindProperty("CustomGamemode").objectReferenceValue=script;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Configure(script);
        File.WriteAllText(Path.Combine(Output,"collider-signatures.json"),"[\n"+string.Join(",\n",signature.Select(x=>"\""+x+"\""))+"\n]");
        File.WriteAllText(Path.Combine(Output,"packaged-source.luau"),code,new UTF8Encoding(false));
        Capture("entry",new Vector3(0,1.47f,.8f),new Vector3(0,2.1f,9));
        Capture("holder",new Vector3(-3,1.47f,10.6f),new Vector3(0,1.2f,19));
        Capture("partner",new Vector3(3,1.47f,23.2f),new Vector3(0,1.5f,12));
        EditorSceneManager.OpenScene(MagneticBotBuilder.ScenePath);
        Type validator=Sdk("MapValidator");
        if ((bool)Call(validator,"ValidateMap",false,false,false,false)) throw new InvalidOperationException(Messages(validator));
        Debug.Log("[Magnetic Coop] SDK VALIDATION PASS "+Messages(validator));
        Type exporter=Sdk("MapExporter");
        try
        {
            Call(exporter,"CreateMissingProjectFolders");
            Call(exporter,"ResetPerExportValues");
            Call(validator,"Reset");
            Call(exporter,"PackageScene_new",MagneticBotBuilder.ScenePath);
            if ((bool)Call(validator,"HasErrors")) throw new InvalidOperationException(Messages(validator));
            string errors=(string)Call(exporter,"GetFormattedExportErrors");
            if (!string.IsNullOrWhiteSpace(errors)) throw new InvalidOperationException(errors);
            var captured=new HashSet<string>();
            var captureErrors=new List<string>();
            void ObserveBuild(string message,string stack,LogType type)
            {
                string platform=message.StartsWith("Building Android Asset bundle",StringComparison.Ordinal) ? "Windows" :
                    message.StartsWith("Creating package.json file",StringComparison.Ordinal) ? "Android" : null;
                if (platform==null) return;
                try
                {
                    var report=BuildReport.GetLatestReport();
                    if (!report) throw new InvalidOperationException("Missing native report for "+platform);
                    string raw=Path.Combine(Project,"Library/LastBuild.buildreport");
                    File.Copy(raw,Path.Combine(Output,platform+".buildreport"),true);
                    SaveReport(report,platform,"SDK PackageMap boundary after native "+platform+" bundle returned");
                    captured.Add(platform);
                }
                catch (Exception error) { captureErrors.Add(platform+": "+error.Message); }
            }
            Application.logMessageReceived+=ObserveBuild;
            try { Call(exporter,"PackageMap",Path.Combine(Output,"MagneticPort.zip")); }
            finally { Application.logMessageReceived-=ObserveBuild; }
            if (captured.Count!=2 || captureErrors.Count>0)
                throw new InvalidOperationException("Per-platform BuildReport capture: "+string.Join(" | ",captureErrors));
            Debug.Log("[Magnetic Coop] EXPORT COMPLETE maxPlayers2 "+Output);
        }
        finally
        {
            Sdk("SceneChecker").GetField("disabled",Static).SetValue(null,false);
            EditorSceneManager.OpenScene(MagneticBotBuilder.ScenePath);
        }
    }

    public static void InspectBuildReport()
    {
        RequireEditor();
        foreach (string platform in new[]{"Windows","Android"})
        {
            string path=Path.Combine(Output,platform+".buildreport");
            var loaded=UnityEditorInternal.InternalEditorUtility.LoadSerializedFileAndForget(path);
            var report=loaded.OfType<BuildReport>().Single();
            SaveReport(report,platform,"Fresh editor reload of captured native "+platform+".buildreport");
            var expected=platform=="Windows" ? BuildTarget.StandaloneWindows64 : BuildTarget.Android;
            if (report.summary.platform!=expected || report.summary.result!=BuildResult.Succeeded || report.summary.totalErrors!=0)
                throw new InvalidOperationException("Native "+platform+" bundle build failed.");
        }
    }

    private static void SaveReport(BuildReport report,string platform,string observedAt)
    {
        var summary=report.summary;
        var result=new NativeReport {platform=summary.platform.ToString(),result=summary.result.ToString(),
            resultValue=(int)summary.result,errors=summary.totalErrors,warnings=summary.totalWarnings,
            bytes=summary.totalSize,outputPath=summary.outputPath,observedAt=observedAt};
        string bundle=Path.Combine(Application.temporaryCachePath,"MagneticPort_"+(platform=="Windows"?"win64":"android"));
        if (File.Exists(bundle))
            using (var sha=SHA256.Create())
                result.bundleSHA256=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(bundle))).Replace("-","").ToLowerInvariant();
        string resultPath=Path.Combine(Output,"native-build-report-"+platform+".json");
        if (result.bundleSHA256==null && File.Exists(resultPath))
            result.bundleSHA256=JsonUtility.FromJson<NativeReport>(File.ReadAllText(resultPath)).bundleSHA256;
        Directory.CreateDirectory(Output);
        File.WriteAllText(resultPath,JsonUtility.ToJson(result,true));
        Debug.Log("[Magnetic Coop] NATIVE REPORT "+JsonUtility.ToJson(result));
    }

    private static void Configure(TextAsset script)
    {
        Type type=Sdk("MapExportSettings");
        var settings=(UnityEngine.Object)Call(type,"GetOrCreateSettings");
        void Set(string name,object value)=>type.GetField(name,Instance).SetValue(settings,value);
        Type mode=type.GetField("defaultGameMode",Instance).FieldType;
        object custom=Enum.Parse(mode,"Custom",true);
        var modes=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(mode)); modes.Add(custom);
        Set("scenesToExport",new List<string>{MagneticBotBuilder.ScenePath});
        Set("initialScenes",new List<string>{MagneticBotBuilder.ScenePath});
        Set("availableGameModes",modes); Set("defaultGameMode",custom);
        Set("customGamemode",script); Set("maxPlayers",2); Set("allowTwentyPlayerRooms",false);
        Set("devMode",false); Set("modioModId",0L);
        EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets();
    }

    private static string[] Colliders(GameObject root)=>root.GetComponentsInChildren<Collider>(true)
        .Select(c=>$"{c.name}:{c.isTrigger}:{c.bounds.center:F4}:{c.bounds.size:F4}")
        .OrderBy(x=>x,StringComparer.Ordinal).ToArray();

    private static void VerifyBridgeGaps()
    {
        var origin=GameObject.Find("PortOrigin").transform;
        for (int index=1;index<=3;index++)
        {
            float baseZ=8+(index-1)*20;
            var bridge=GameObject.Find("MC_Bridge_"+index).GetComponent<BoxCollider>();
            bridge.enabled=false;
            Physics.SyncTransforms();
            foreach (float offset in new[]{6f,8f,10f})
            {
                Vector3 point=origin.TransformPoint(new Vector3(0,.5f,baseZ+offset));
                if (Physics.Raycast(point,Vector3.down,out var hiddenFloor,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    throw new InvalidOperationException("Closed bridge has a hidden walkable surface: "+hiddenFloor.collider.name);
            }
            bridge.enabled=true;
            Physics.SyncTransforms();
            if (!Physics.Raycast(origin.TransformPoint(new Vector3(0,.5f,baseZ+8)),Vector3.down,out var hit,1,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.collider!=bridge)
                throw new InvalidOperationException("Open bridge has no traversable collider.");
            bridge.enabled=false;
        }
        Physics.SyncTransforms();
        Debug.Log("[Magnetic Coop] GEOMETRY PASS three closed gaps / three enabled crossing surfaces.");
    }

    private static string Messages(Type validator)
    {
        var messages=new List<string>();
        foreach (string field in new[]{"validationErrorsByScene","validationWarningsByScene"})
            foreach (DictionaryEntry entry in (IDictionary)validator.GetField(field,Static).GetValue(null))
                foreach (object item in (IEnumerable)entry.Value)
                    messages.Add(entry.Key+": "+item.GetType().GetField("_info",Instance)?.GetValue(item));
        return messages.Count==0 ? "no SDK validation messages" : string.Join(" | ",messages);
    }

    private static void Capture(string name,Vector3 eye,Vector3 target)
    {
        var rig=new GameObject("Magnetic cooperation verification camera");
        var camera=rig.AddComponent<Camera>();
        camera.transform.position=eye; camera.transform.LookAt(target);
        camera.fieldOfView=78; camera.nearClipPlane=.03f; camera.farClipPlane=150;
        var buffer=new RenderTexture(1600,1000,24);
        var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);
        try
        {
            buffer.Create();
            RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=buffer});
            RenderTexture.active=buffer; image.ReadPixels(new Rect(0,0,1600,1000),0,0); image.Apply();
            File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=null; buffer.Release();
            UnityEngine.Object.DestroyImmediate(buffer); UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(rig);
        }
    }
}
