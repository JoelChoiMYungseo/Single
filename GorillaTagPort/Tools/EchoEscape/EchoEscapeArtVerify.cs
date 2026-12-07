// Copy into Assets/Editor of the isolated Echo validation project.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EchoEscapeArtVerify
{
    private static string Output => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Evidence");
    private static Transform Content => GameObject.Find("EchoPortContent").transform;
    private static BoxCollider Goal => Content.Find("GoalPad").GetComponent<BoxCollider>();

    public static void Run()
    {
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene(EchoEscapeArt.ScenePath);
        CaptureSuite("before", false);
        EditorSceneManager.OpenScene(EchoEscapeArt.ScenePath);
        EchoEscapeArt.BuildTrial();
        CheckLayout();
        EditorSceneManager.OpenScene(EchoEscapeArt.ScenePath);

        // This runs the proposed one-line hook in the copied SevenPortBuilders.
        SevenPortBuilders.BuildEcho();
        CheckLayout();
        CheckSigns();
        CaptureSuite("cavern", true);
        CaptureSigns();
        EditorSceneManager.OpenScene(EchoEscapeArt.ScenePath);
    }

    private static void CheckSigns()
    {
        foreach (var text in Content.GetComponentsInChildren<TextMesh>(true))
        {
            Check(text.font != null && text.font.name == "LegacyRuntime", text.name + " explicit legacy font");
            Check(text.text.All(c => c == '\n' || (c >= 32 && c <= 126)), text.name + " ASCII");
            Check(text.transform.lossyScale.x > 0 && text.transform.lossyScale.y > 0 &&
                  text.transform.lossyScale.z > 0, text.name + " positive scale");
        }
        var label = Content.Find("EchoStatus").GetComponent<TextMesh>();
        string before = label.text;
        foreach (string message in new[] {
            "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW\nWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW\nWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW",
            "SWING RIGHT HAND TO REVEAL COVER\nPULSE MAKES NOISE / MOVE SLOWLY",
            "HEARD! STOP OR HIDE\nWAIT FOR QUIET",
            "LEVEL CLEAR\nSWIPE PANEL FOR NEXT LEVEL",
            "ALL 3 LEVELS CLEAR\nSWIPE PANEL TO REPLAY",
            "FOLLOW GREEN ARROWS TO RETRY"
        })
        {
            label.text = message;
            Check(message.Split('\n').Length <= 3 && message.Split('\n').All(line => line.Length <= 36),
                  "status contract 3 lines / 36 ASCII chars");
            var bounds = label.GetComponent<Renderer>().bounds;
            var board = label.transform.Find("EchoStatusBacking").GetComponent<Renderer>().bounds;
            Debug.Log($"[Echo QA] Status text {bounds.size} plate {board.size}");
            Check(bounds.size.x < board.size.x - .1f && bounds.size.y < board.size.y - .08f,
                  "max width status stays inside backing");
        }
        label.text = before;
    }

    private static void CaptureSigns()
    {
        Capture("tutorial", new Vector3(0,1.62f,4.3f), new Vector3(-1.5f,1.6f,7.9f));
        var label = Content.Find("EchoStatus").GetComponent<TextMesh>();
        foreach (var state in new[] {
            ("heard", "HEARD! STOP OR HIDE\nWAIT FOR QUIET"),
            ("failure", "FOLLOW GREEN ARROWS\nENTER TO RETRY"),
            ("max-status", "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW\nWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW\nWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW")
        })
        {
            label.text = state.Item2;
            Capture(state.Item1, new Vector3(0,1.62f,2.7f), label.transform.position);
        }
        var plate = Content.Find("HandPanel");
        var panelLabel = Content.Find("HandPanelLabel");
        plate.localPosition = new Vector3(0,1.4f,50);
        panelLabel.localPosition = plate.localPosition + new Vector3(0,0,-.09f);
        plate.GetComponent<Renderer>().enabled = true;
        panelLabel.GetComponent<Renderer>().enabled = true;
        var panelText = panelLabel.GetComponent<TextMesh>();
        foreach (var state in new[] { ("next-panel", "SWIPE FOR\nNEXT LEVEL"), ("replay-panel", "SWIPE TO\nREPLAY") })
        {
            panelText.text = state.Item2;
            var bounds = panelLabel.GetComponent<Renderer>().bounds;
            Check(bounds.size.x < .6f && bounds.size.y < .42f, "result label fits existing panel");
            Capture(state.Item1, new Vector3(0,1.62f,49.2f), plate.position);
        }
    }

    public static void RunAndExport()
    {
        Run();
        ExportQuest();
    }

    public static void ExportQuest()
    {
        Check(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android),
              "Android build support");
        EditorSceneManager.OpenScene(EchoEscapeArt.ScenePath);
        CheckLayout();
        var method = typeof(PortBatchExporter).GetMethod("ExportMaps", BindingFlags.Static | BindingFlags.NonPublic);
        method.Invoke(null, new object[] { new[] { "Echo" } });
    }

    private static void CheckLayout()
    {
        Transform root = Content.parent;
        Transform door = root.Find("AccessDoorPlaceholder");
        Check(door != null && Vector3.Distance(door.position, Content.position) < .01f &&
              Vector3.Angle(door.forward, Content.forward) < .1f, "SDK entry anchor at origin facing +Z");
        var descriptor = root.GetComponents<MonoBehaviour>().Single(c => c != null && c.GetType().Name == "MapDescriptor");
        var script = new SerializedObject(descriptor).FindProperty("CustomGamemode").objectReferenceValue as TextAsset;
        Check(script != null && script.text == PortBuildCommon.ReadLuau("Assets/Port/EchoRun.txt", true), "same CUSTOM script");
        var cavern = Content.Find("EchoCrystalCavern");
        Check(cavern != null && cavern.GetComponentsInChildren<MeshFilter>().Length == 3 &&
              cavern.GetComponentsInChildren<Collider>().Length == 0,
              "three decoration chunks without colliders");
        Physics.SyncTransforms();
        for (int i = 0; i < 5; i++)
        {
            var cover = Content.Find("SoundCover_" + i);
            float x = i % 2 == 0 ? -2.5f : 2.5f;
            float z = 12 + i * 8;
            var collider = cover.GetComponent<BoxCollider>();
            Check(cover.localPosition == new Vector3(x, 1.1f, z) && collider.enabled &&
                  collider.size == Vector3.one && cover.localScale == new Vector3(2, 2.2f, 2),
                  cover.name + " existing collision footprint");
            var visible = cover.GetComponent<MeshRenderer>().bounds;
            Bounds tolerance = collider.bounds;
            tolerance.Expand(.12f);
            Check(tolerance.Contains(visible.min) && tolerance.Contains(visible.max), cover.name + " mesh within collider tolerance");
            cover.GetComponent<MeshRenderer>().enabled = false;
            Check(Physics.SphereCast(new Vector3(x, 1.1f, z - 3), .16f, Vector3.forward,
                                     out var hit, 3, ~0, QueryTriggerInteraction.Ignore) && hit.collider == collider,
                  cover.name + " hand sweep contacts cover while hidden");
            cover.GetComponent<MeshRenderer>().enabled = true;
        }

        Check(Content.Find("Opponent").GetComponent<Collider>() == null, "hunter contact handled by existing rules");
        foreach (float x in new[] { -.95f, 0, .95f })
        foreach (float y in new[] { .32f, 1.32f, 1.75f })
            Check(!Physics.SphereCast(new Vector3(x, y, .35f), .18f, Vector3.forward,
                                      out _, 49, ~0, QueryTriggerInteraction.Ignore), $"entry and course sphere sweep x={x}, y={y}");
        Check(Physics.Raycast(new Vector3(0, 1.62f, .55f), Vector3.down, out var ground, 2) &&
              ground.collider.name == "Entry", "entry floor under eye position");
        foreach (float x in new[] { -1.1f, 0, 1.1f })
        {
            Vector3 eye = new(x, 1.62f, 39.5f);
            Vector3 line = Goal.bounds.center + new Vector3(0, .14f, 0) - eye;
            Check(Physics.Raycast(eye, line, out var hit, line.magnitude + .2f) && hit.collider == Goal,
                  $"goal visible from x={x} at z=39.5");
        }
        int triangles = Content.GetComponentsInChildren<MeshFilter>()
            .Where(m => m.sharedMesh != null && AssetDatabase.GetAssetPath(m.sharedMesh).StartsWith("Assets/Port/EchoEscape/"))
            .Sum(m => m.sharedMesh.triangles.Length / 3);
        Debug.Log($"[Echo QA] {triangles} placed Blender triangles.");
    }

    private static void Check(bool condition, string detail)
    {
        if (!condition) throw new InvalidOperationException("[Echo QA] FAIL " + detail);
        Debug.Log("[Echo QA] PASS " + detail);
    }

    private static void CaptureSuite(string prefix, bool comparePulse)
    {
        SetCoverVisibility(false);
        Capture(prefix + "-entry", new Vector3(0, 1.62f, .55f), new Vector3(0, 1.25f, 12f));
        var hunter = Content.Find("Opponent");
        hunter.localPosition = new Vector3(0, 1, 16.8f);
        var eye = new Vector3(.16f, 1.62f, 8.1f);
        var look = new Vector3(-.54f, 1.28f, 16);
        SetCoverVisibility(true);
        Capture(prefix + "-pulse", eye, look);
        if (comparePulse)
        {
            SetCoverVisibility(false);
            Capture(prefix + "-quiet", eye, look);
        }
        Capture(prefix + "-exit", new Vector3(.25f, 1.62f, 41.2f), new Vector3(0, .85f, 52));
    }

    private static void SetCoverVisibility(bool visible)
    {
        for (int i = 0; i < 5; i++)
            Content.Find("SoundCover_" + i).GetComponent<MeshRenderer>().enabled = visible;
    }

    private static void Capture(string name, Vector3 eye, Vector3 look)
    {
        const int width = 1440, height = 900;
        var cameraObject = new GameObject("Echo QA Camera");
        var camera = cameraObject.AddComponent<Camera>();
        var cameraTransform = cameraObject.transform;
        cameraTransform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
        camera.fieldOfView = 59;
        camera.nearClipPlane = .045f;
        camera.farClipPlane = 90;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.09f, .06f, .15f);
        var target = new RenderTexture(width, height, 24) { antiAliasing = 4 };
        var previous = RenderTexture.active;
        var frame = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            frame.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), frame.EncodeToPNG());
            Debug.Log("[Echo QA] Captured " + name);
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(cameraObject);
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(frame);
        }
    }
}
