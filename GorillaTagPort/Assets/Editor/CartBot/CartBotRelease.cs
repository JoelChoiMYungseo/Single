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
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class CartBotRelease
{
    private const string ScenePath = "Assets/Scenes/CartPort.unity";
    private const string SourcePath = "Assets/Port/CartBot/CartBot.txt";
    private const string ScriptPath = "Assets/Port/CartBot/CartBot.asset";
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.GetFullPath(Path.Combine(Project, "../GorillaTagPort/Exports/Cart-2.1.0-bot-qa"));
    private static Assembly Sdk => Assembly.Load("GT_CustomMapSupportEditor");
    private static Type SdkType(string name) => Sdk.GetType("GT_CustomMapSupportEditor." + name, true);
    private static object Call(Type type, string method, params object[] args) => type.GetMethod(method, Static).Invoke(null, args);

    private static void Guard()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1" || Path.GetFileName(Project) != "CartCoopVerify")
            throw new InvalidOperationException("Use isolated CartCoopVerify and Unity 6000.1.9f1.");
    }

    public static void BuildAndExport()
    {
        Guard();
        using (var stream = File.OpenRead(Path.Combine(Application.dataPath, "Scripts/GT_CustomMapSupportEditor.dll")))
        using (var sha = SHA256.Create())
            Require(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "") == "FD6C8C566AE4C65EF0D2F1D4C9EED2296C2A282E399363FD92120B13D9A2756F", "SDK hash changed.");
        Require(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android), "Android support missing.");
        Require(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64), "Windows support missing.");
        Directory.CreateDirectory(Output);
        BuildScene();
        CaptureStates();
        EditorSceneManager.OpenScene(ScenePath);
        var validator = SdkType("MapValidator");
        Require(!(bool)Call(validator, "ValidateMap", false, false, false, false), ValidationMessages(validator));
        Debug.Log("[Cart Coop] SDK VALIDATION PASS " + ValidationMessages(validator));
        var exporter = SdkType("MapExporter");
        try
        {
            Call(exporter, "CreateMissingProjectFolders");
            Call(exporter, "ResetPerExportValues");
            Call(validator, "Reset");
            Call(exporter, "PackageScene_new", ScenePath);
            Require(!(bool)Call(validator, "HasErrors"), ValidationMessages(validator));
            string errors = (string)Call(exporter, "GetFormattedExportErrors");
            Require(string.IsNullOrWhiteSpace(errors), errors);
            Application.logMessageReceived += CaptureNativeReport;
            try
            {
                Call(exporter, "PackageMap", Path.Combine(Output, "CartPort.zip"));
                SaveNativeReport();
            }
            finally { Application.logMessageReceived -= CaptureNativeReport; }
            Require(File.Exists(Path.Combine(Output, "CartPort.zip")), "Missing ZIP.");
            Debug.Log("[Cart Coop] EXPORT COMPLETE " + Output);
        }
        finally
        {
            SdkType("SceneChecker").GetField("disabled", Static).SetValue(null, false);
            EditorSceneManager.OpenScene(ScenePath);
        }
    }

    public static void BuildScene()
    {
        if (Application.unityVersion != "6000.1.9f1") throw new InvalidOperationException("Pinned Unity required.");
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var content = GameObject.Find("CartPortContent").transform;
        var physics = PhysicsSignature(content);
        PrepareCoop(content);
        CartDownhillArt.Apply(content);
        CartCoopArt.Apply(content);
        CompanionMarkers.Build(content);
        PrepareBotGuidance(content);
        VerifyScene(content, physics);
        var script = AttachCoop();
        EditorSceneManager.MarkSceneDirty(scene);
        Require(EditorSceneManager.SaveScene(scene), "Scene save failed.");
        Configure(script);
    }

    private static void PrepareCoop(Transform content)
    {
        foreach (var child in content.Cast<Transform>().ToArray())
            if (child.name.StartsWith("CartStart_") || child.name.StartsWith("CartReady") || child.name.StartsWith("CartSlot_") ||
                child.name.StartsWith("HoverboardDispenser") || child.name.StartsWith("CartCoop") || child.name.StartsWith("CartSolo"))
                Object.DestroyImmediate(child.gameObject);
        EnsureText(content, "CartCoopStatus", new Vector3(0,2.45f,4.7f), "TWO PLAYER CARGO DELIVERY\nWAIT FOR PARTNER AT GREEN ENTRY");
        EnsureText(content, "CartCoopRole_1", new Vector3(-4.4f,9.6f,9), "PLAYER 1 - STAGE 1\nDRIVER: KEEP CARGO ON TRACK\nROLES SWAP AT EACH CHECKPOINT");
        EnsureText(content, "CartCoopRole_2", new Vector3(7f,8.1f,16), "PLAYER 2 - STAGE 1\nOPENER: SWIPE FRONT SWITCH\nROLES SWAP AT EACH CHECKPOINT");
        var walkway = Cube(content,"CartCoopWalkway",new Vector3(5.2f,4,35),new Vector3(2.2f,.35f,61));
        walkway.localRotation = Quaternion.Euler(7.5f,0,0);
        Cube(content,"CartCoopFinishDock",new Vector3(5.2f,-.2f,69),new Vector3(2.2f,.4f,12));
        Cube(content,"CartCoopWalkwayRail",new Vector3(6.45f,4.6f,35),new Vector3(.25f,1.1f,61)).localRotation=walkway.localRotation;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MapPrefabs/HoverboardDispenser.prefab");
        Require(prefab != null,"Official board prefab missing.");
        for (int stage=1; stage<=3; stage++)
        {
            float z=20*stage;
            float body=5-(z-35)*.13165f;
            var barrier=Cube(content,"CartCoopBarrier_"+stage,new Vector3(0,body,z),new Vector3(6,2.5f,.2f));
            var panel=Cube(content,"CartCoopSwitch_"+stage,new Vector3(5.2f,body+.2f,z-3),new Vector3(.7f,.5f,.12f));
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            PanelLabel(panel,"CartCoopSwitchLabel_"+stage,"SWIPE TO\nOPEN ROUTE");
            float startZ=stage==1?6:(stage-1)*20+4;
            var dispenser=(GameObject)PrefabUtility.InstantiatePrefab(prefab,content.gameObject.scene);
            dispenser.name="CartCoopBoard_"+stage;
            dispenser.transform.SetParent(content,false);
            dispenser.transform.localPosition=new Vector3(1.6f,4.9f-(startZ-35)*.13165f,startZ);
        }
        for (int slot=1; slot<=2; slot++)
        {
            var start=slot==1?new Vector3(0,8.81785f,6):new Vector3(5.2f,7.567175f,15.5f);
            var ready=Cube(content,"CartCoopReady_"+slot,start+new Vector3(0,.2f,1),new Vector3(.7f,.5f,.12f));
            Object.DestroyImmediate(ready.GetComponent<Collider>());
            PanelLabel(ready,"CartCoopReadyLabel_"+slot,"SWIPE TO\nREADY");
            var replay=Cube(content,"CartCoopReplay_"+slot,new Vector3(slot==1?-1.6f:1.6f,1.4f,70),new Vector3(.7f,.5f,.12f));
            Object.DestroyImmediate(replay.GetComponent<Collider>());
            PanelLabel(replay,"CartCoopReplayLabel_"+slot,"BOTH SWIPE\nTO REPLAY");
        }
        var cargo=Cube(content,"CartCoopCargo",new Vector3(0,8,6),new Vector3(.55f,.45f,.55f));
        Object.DestroyImmediate(cargo.GetComponent<Collider>());
    }

    private static void PrepareBotGuidance(Transform content)
    {
        content.Find("CartCoopStatus").GetComponent<TextMesh>().text =
            "SOLO + BOT OR TWO PLAYERS\nENTER THE MARKED START AREA\nFOLLOW YOUR ROLE AND BOT";
        var guidance = content.Find("CartCoopGuidance");
        guidance.Find("CoopEntryActionText").GetComponent<TextMesh>().text = "SOLO + BOT OR TWO PLAYERS";
        guidance.Find("CoopRetryGuideText").GetComponent<TextMesh>().text =
            "BOT JOINS AFTER 1.5 SECONDS\nSWAP ROLES AT EACH CHECKPOINT\nREAL PARTNER REPLACES THE BOT";
        var status = content.Find("PracticeCompanion/CompanionStatus").GetComponent<TextMesh>();
        status.characterSize = .42f;
        if (!status.font || status.GetComponent<Renderer>().enabled)
            throw new InvalidOperationException("Bot label font or initial visibility invalid.");
    }

    private static Transform Cube(Transform content,string name,Vector3 position,Vector3 scale)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name=name; obj.transform.SetParent(content,false);
        obj.transform.localPosition=position; obj.transform.localScale=scale;
        obj.GetComponent<Renderer>().sharedMaterial=content.Find("DownhillTrack").GetComponent<Renderer>().sharedMaterial;
        return obj.transform;
    }

    private static void PanelLabel(Transform panel,string name,string value)
    {
        var obj=new GameObject(name,typeof(TextMesh));
        obj.transform.SetParent(panel,false);
        obj.transform.localScale=new Vector3(1/panel.localScale.x,1/panel.localScale.y,1/panel.localScale.z)*.03f;
        obj.transform.localPosition=new Vector3(0,0,-.8f);
        var text=obj.GetComponent<TextMesh>();
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize=48; text.characterSize=1; text.anchor=TextAnchor.MiddleCenter; text.text=value;
        obj.GetComponent<Renderer>().sharedMaterial=text.font.material;
    }

    private static void EnsureText(Transform content, string name, Vector3 position, string text)
    {
        if (content.Find(name)) return;
        var label = new GameObject(name, typeof(TextMesh));
        label.transform.SetParent(content, false);
        label.transform.localPosition = position;
        label.transform.localScale = Vector3.one * .08f;
        var mesh = label.GetComponent<TextMesh>();
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.fontSize = 48;
        mesh.text = text;
    }

    private static string[] PhysicsSignature(Transform content) => content.GetComponentsInChildren<Collider>(true)
        .Where(c => new[] { "EntryPad", "DownhillTrack", "LeftRail", "RightRail", "FinishPad" }.Contains(c.name))
        .Select(c => c.name + " " + c.transform.localPosition.ToString("F5") + " " + c.transform.localScale.ToString("F5") + " " + c.transform.localRotation.ToString("F5"))
        .OrderBy(s => s).ToArray();

    private static void VerifyScene(Transform content,string[] physics)
    {
        Require(PhysicsSignature(content).SequenceEqual(physics),"Original track/rail/finish collider transforms changed.");
        Require(content.Find("CartDownhillScenery").GetComponentsInChildren<MeshFilter>().Length==9,"Missing base Blender art.");
        Physics.SyncTransforms();
        var area=content.Find("HoverboardArea").GetComponent<BoxCollider>();
        for(int i=1;i<=3;i++)
        {
            Require(area.bounds.Contains(content.Find("CartCoopBoard_"+i).position),"Official board outside area.");
            Require(content.Find("CartCoopBarrier_"+i).GetComponent<BoxCollider>()!=null,"Route lock collider missing.");
            float z=20*i-4.5f;
            Require(Physics.Raycast(new Vector3(5.2f,5-(z-35)*.13165f,z),Vector3.down,2f,~0,QueryTriggerInteraction.Ignore),"Opener spawn has no walkway ground.");
        }
        foreach(var text in content.GetComponentsInChildren<TextMesh>(true))
            if(text.name.StartsWith("CartCoop")) Require(text.font!=null,"Font missing: "+text.name);
        Debug.Log("[Cart Coop] GEOMETRY PASS original course, 9 Blender meshes, side walkway/dock, 3 route locks, 3 official board stations.");
    }

    private static TextAsset AttachCoop()
    {
        string code = File.ReadAllText(Path.Combine(Project,"Assets/Port/HandHit.txt"))+"\n"+
            File.ReadAllText(Path.Combine(Project,"Assets/Port/MultiplayerCommon.txt"))+"\n"+
            File.ReadAllText(Path.Combine(Project,"Assets/Port/CompanionCommon.txt"))+"\n"+File.ReadAllText(Path.Combine(Project,SourcePath));
        Require(code.Contains("2.1.0-bot-qa") && code.Contains("CartCoopNet") && !code.Contains("CoopAdventure"), "Coop identity guard failed.");
        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath);
        var updated = new TextAsset(code);
        if (!asset) { AssetDatabase.CreateAsset(updated, ScriptPath); asset = AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath); }
        else { EditorUtility.CopySerialized(updated, asset); EditorUtility.SetDirty(asset); Object.DestroyImmediate(updated); }
        var descriptor = GameObject.Find("MapRoot").GetComponent("MapDescriptor");
        var serialized = new SerializedObject(descriptor);
        serialized.FindProperty("CustomGamemode").objectReferenceValue = asset;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return asset;
    }

    private static void Configure(TextAsset script)
    {
        var type = SdkType("MapExportSettings");
        var settings = (Object)Call(type, "GetOrCreateSettings");
        void Set(string key, object value) => type.GetField(key, Instance).SetValue(settings, value);
        Type modeType = type.GetField("defaultGameMode", Instance).FieldType;
        object custom = Enum.Parse(modeType, "Custom", true);
        var modes = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(modeType));
        modes.Add(custom);
        Set("scenesToExport", new List<string> { ScenePath });
        Set("initialScenes", new List<string> { ScenePath });
        Set("availableGameModes", modes);
        Set("defaultGameMode", custom);
        Set("customGamemode", script);
        Set("maxPlayers", 2);
        Set("allowTwentyPlayerRooms", false);
        Set("devMode", false);
        Set("modioModId", 0L);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
    }

    public static void InspectBuildReport()
    {
        Guard();
        var report = BuildReport.GetLatestReport();
        Require(report != null, "Missing saved build report.");
        var s = report.summary;
        string json = "{\"result\":\"" + s.result + "\",\"platform\":\"" + s.platform + "\",\"errors\":" + s.totalErrors +
            ",\"warnings\":" + s.totalWarnings + ",\"bytes\":" + s.totalSize + "}";
        File.WriteAllText(Path.Combine(Output, "native-build-report.json"), json);
        Debug.Log("[Cart Coop] FINAL BUILD REPORT " + json);
        Require(s.result == BuildResult.Succeeded && s.totalErrors == 0, "Final native BuildReport failed.");
    }

    private static void CaptureNativeReport(string message, string stack, LogType type)
    {
        // The pinned SDK emits these after the preceding BuildAssetBundles call returns.
        // "Build Finished" itself is still inside that call and can expose an older report.
        if (message == "Building Android Asset bundle..." || message == "Creating package.json file...") SaveNativeReport();
    }

    private static void SaveNativeReport()
    {
        var report = BuildReport.GetLatestReport();
        if (report == null) return;
        var summary = report.summary;
        if (summary.platform != BuildTarget.Android && summary.platform != BuildTarget.StandaloneWindows64) return;
        string json = "{\"result\":\"" + summary.result + "\",\"platform\":\"" + summary.platform +
            "\",\"errors\":" + summary.totalErrors + ",\"warnings\":" + summary.totalWarnings +
            ",\"bytes\":" + summary.totalSize + ",\"guid\":\"" + summary.guid + "\"}";
        File.WriteAllText(Path.Combine(Output, "native-build-report-" + summary.platform + ".json"), json);
    }

    private static string ValidationMessages(Type validator)
    {
        var messages = new List<string>();
        foreach (string field in new[] { "validationErrorsByScene", "validationWarningsByScene" })
            foreach (DictionaryEntry entry in (IDictionary)validator.GetField(field, Static).GetValue(null))
                foreach (object item in (IEnumerable)entry.Value)
                    messages.Add(entry.Key + ": " + item.GetType().GetField("_info", Instance)?.GetValue(item));
        return messages.Count == 0 ? "no SDK validation messages" : string.Join(" | ", messages);
    }

    private static void CaptureStates()
    {
        Capture("entry",new Vector3(0,1.65f,.85f),new Vector3(0,2,5));
        Capture("runner",new Vector3(0,9.7f,5.2f),new Vector3(0,9.3f,10));
        Capture("opener",new Vector3(5.2f,8.9f,14.5f),new Vector3(5.2f,8,18));
        Capture("gate1",new Vector3(-1.4f,8.83f,13.6f),new Vector3(0,7.3f,24));
        Capture("finish",new Vector3(0,1.65f,66),new Vector3(0,1.5f,71));
    }

    private static void Capture(string name, Vector3 eye, Vector3 target)
    {
        var rig = new GameObject("CartSolo verification camera");
        var camera = rig.AddComponent<Camera>();
        camera.transform.position = eye;
        camera.transform.LookAt(target);
        camera.fieldOfView = 78;
        camera.nearClipPlane = .03f;
        camera.farClipPlane = 200;
        var buffer = new RenderTexture(1600,1000,24);
        var image = new Texture2D(1600,1000,TextureFormat.RGB24,false);
        try
        {
            buffer.Create();
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = buffer });
            RenderTexture.active = buffer;
            image.ReadPixels(new Rect(0,0,1600,1000),0,0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = null;
            buffer.Release();
            Object.DestroyImmediate(buffer); Object.DestroyImmediate(image); Object.DestroyImmediate(rig);
        }
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
