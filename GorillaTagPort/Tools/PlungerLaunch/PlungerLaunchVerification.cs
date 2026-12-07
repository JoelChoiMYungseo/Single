// Copy to Assets/Editor only inside the map's isolated verification project.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlungerLaunchVerification
{
    private const string ScenePath = "Assets/Scenes/PlungerPort.unity";
    private const string ArtPath = "PlungerPortContent/PlungerLaunchArt";
    private const int ArtLayer = 31;

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var originalColliders = Colliders();
        var originalScript = CustomGameMode();
        var door = GameObject.Find("AccessDoorPlaceholder").transform;
        Debug.Log($"[PlungerArt] Access door at {door.position} looking {door.forward}");
        CaptureSet("before");

        // The shared builder in this disposable copy calls the map art hook.
        SevenPortBuilders.BuildPlunger();
        Require(MapRoot().Find(ArtPath) != null, "Shared rebuild did not run the Plunger art hook.");
        PlungerLaunchArt.Rebuild();
        Require(MapRoot().Find("PlungerPortContent").Cast<Transform>().Count(t => t.name == "PlungerLaunchArt") == 1,
            "Repeated art rebuild duplicated the tunnel.");
        Require(originalColliders.SequenceEqual(Colliders()), "A gameplay collider changed.");
        Require(originalScript == CustomGameMode(), "The attached Luau changed.");
        CaptureSet("after");
        CheckArt();
        CheckStatusLabel();
    }

    public static void CheckStatusLabel()
    {
        var label = GameObject.Find("PlungerStatus").GetComponent<TextMesh>();
        string original = label.text;
        try
        {
            string rules = File.ReadAllText("Assets/Port/PlungerRun.txt");
            string help = System.Text.RegularExpressions.Regex.Match(rules, "Trial.help=\"([^\"]+)\"").Groups[1].Value.Replace("\\n", "\n");
            Require(!string.IsNullOrEmpty(help), "Could not read the Plunger help text.");
            label.text = help;
            var bounds = label.GetComponent<Renderer>().bounds;
            Require(bounds.size.x < 4.95f && bounds.min.y > 2.67f && bounds.max.y < 3.2f,
                $"Runtime help exceeds the entry header: {bounds}");
            Debug.Log($"[PlungerArt] Runtime help fits entry header: {bounds}");
            Capture("after", "05-entry-help", new Vector3(0, 1.67f, .26f), new Vector3(0, 1.6f, 6), 75);
        }
        finally
        {
            label.text = original;
        }
    }

    public static void Export()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string temporary = Path.Combine(project, "PlungerTemp");
        Require(Path.GetFullPath(Application.temporaryCachePath).StartsWith(temporary + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase), $"SDK temporary path is shared: {Application.temporaryCachePath}");
        Debug.Log($"[PlungerArt] Isolated SDK temporary path: {Application.temporaryCachePath}");
        var export = typeof(PortBatchExporter).GetMethod("ExportMaps", BindingFlags.NonPublic | BindingFlags.Static);
        export.Invoke(null, new object[] { new[] { "Plunger" } });
    }

    private static Transform MapRoot() => GameObject.Find("MapRoot").transform;

    private static string CustomGameMode()
    {
        var descriptor = MapRoot().GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "MapDescriptor");
        var script = new SerializedObject(descriptor).FindProperty("CustomGamemode").objectReferenceValue as TextAsset;
        return script.text;
    }

    private static string[] Colliders() => MapRoot().GetComponentsInChildren<Collider>(true)
        .Select(c => $"{c.name} {c.GetType().Name} layer={c.gameObject.layer} {c.enabled} {c.isTrigger} {c.bounds}")
        .OrderBy(line => line).ToArray();

    private static void CheckArt()
    {
        var content = MapRoot().Find("PlungerPortContent");
        var art = content.Find("PlungerLaunchArt");
        var filters = art.GetComponentsInChildren<MeshFilter>();
        Require(filters.Length == 8, $"Expected 8 tunnel meshes, got {filters.Length}.");
        var tunnel = filters.Select(f => f.GetComponent<Renderer>().bounds).Aggregate((a, b) =>
        {
            a.Encapsulate(b);
            return a;
        });
        Require(tunnel.min.z > -.03f && tunnel.max.z > 55 && tunnel.max.z < 56 && tunnel.min.x < -4.6f
            && tunnel.max.x > 4.6f && tunnel.max.y > 5.8f && tunnel.min.y > -.7f,
            $"Unexpected tunnel model axes or scale: {tunnel}");
        int triangles = filters.Sum(f => (int)f.sharedMesh.GetIndexCount(0) / 3);
        Debug.Log($"[PlungerArt] Tunnel bounds: {tunnel}, {filters.Length} meshes, {triangles} triangles");
        var probes = new GameObject("Temporary art occlusion probes");
        try
        {
            foreach (var filter in filters)
                AddProbe(probes.transform, filter);
            for (int i = 0; i < 5; i++)
            {
                var anchor = content.Find($"Anchor_{i}");
                var collider = anchor.GetComponent<BoxCollider>();
                var socket = anchor.Find("SocketVisual").GetComponentInChildren<MeshFilter>();
                var rendered = socket.GetComponent<Renderer>().bounds;
                Require((rendered.center - collider.bounds.center).magnitude < .03f &&
                    (rendered.size - collider.bounds.size).magnitude < .03f,
                    $"Socket {i} model is outside expected box: {rendered} vs {collider.bounds}");
                Require(socket.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color),
                    $"Socket {i} lost Blender vertex colors.");
                AddProbe(probes.transform, socket).name = anchor.name;
            }
            Physics.SyncTransforms();
            for (int i = 0; i < 5; i++)
            {
                var anchor = content.Find($"Anchor_{i}");
                var center = anchor.position;
                float side = Mathf.Sign(center.x);
                CheckRay(anchor, new Vector3(0, 1.33f, center.z - 7), center + new Vector3(.43f, .19f, -.75f));
                CheckRay(anchor, new Vector3(-side * .8f, 1.47f, center.z - 5), center + new Vector3(-.40f, .19f, -.75f));
                CheckRay(anchor, new Vector3(0, 1.42f, center.z - .22f), center + new Vector3(-side * .75f, .19f, .43f));
            }
            foreach (float z in new[] { .5f, 1.25f, 2.5f, 4f, 5f, 13f, 29f, 50f, 51f })
            {
                var feet = new Vector3(0, .18f, z);
                Require(Physics.Raycast(feet, Vector3.down, out _, .25f, ~(1 << ArtLayer)),
                    $"Missing original floor at z={z}");
                Require(!Physics.CheckCapsule(feet, feet + Vector3.up * 1.62f, .10f,
                    ~(1 << ArtLayer), QueryTriggerInteraction.Ignore), $"Original approach is obstructed at z={z}");
            }
            Debug.Log("[PlungerArt] Original collision/Luau unchanged. 15 approach rays, sampled body path and floor passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(probes);
        }
    }

    private static GameObject AddProbe(Transform parent, MeshFilter filter)
    {
        var probe = new GameObject(filter.name) { layer = ArtLayer };
        probe.transform.SetParent(parent);
        probe.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
        probe.transform.localScale = filter.transform.lossyScale;
        probe.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
        return probe;
    }

    private static void CheckRay(Transform anchor, Vector3 hand, Vector3 point)
    {
        var ray = new Ray(hand, point - hand);
        Require(Physics.Raycast(ray, out var hit, 12, ~(1 << ArtLayer), QueryTriggerInteraction.Ignore) &&
            hit.transform == anchor, $"Hand ray from {hand} missed {anchor.name}: {hit.transform?.name}");
        Require(Physics.Raycast(ray, out var visual, 12, 1 << ArtLayer, QueryTriggerInteraction.Ignore) &&
            visual.transform.name == anchor.name && Mathf.Abs(hit.distance - visual.distance) < .09f,
            $"New geometry hides or drifts from {anchor.name}: {visual.transform?.name}, offsets {hit.distance}/{visual.distance}");
    }

    private static void CaptureSet(string variant)
    {
        Capture(variant, "01-entry", new Vector3(0, 1.67f, .26f), new Vector3(0, 1.6f, 6), 75);
        Capture(variant, "02-start", new Vector3(0, 1.67f, 5f), new Vector3(0, 2.1f, 15f), 65);
        Capture(variant, "03-socket", new Vector3(-.45f, 1.67f, 9.29f), new Vector3(-1.50f, 1.93f, 13.5f), 62);
        Capture(variant, "04-exit", new Vector3(0, 1.67f, 45.65f), new Vector3(0, 1.9f, 54.5f), 62);
    }

    private static void Capture(string variant, string frame, Vector3 eye, Vector3 target, float fov)
    {
        var holder = new GameObject("Temporary eye-level still");
        var camera = holder.AddComponent<Camera>();
        camera.enabled = false;
        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.095f, .12f, .167f);
        camera.nearClipPlane = .07f;
        camera.farClipPlane = 100;
        camera.fieldOfView = fov;
        var buffer = RenderTexture.GetTemporary(1440, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
        var pixels = new Texture2D(buffer.width, buffer.height, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = buffer;
            camera.Render();
            RenderTexture.active = buffer;
            pixels.ReadPixels(new Rect(0, 0, buffer.width, buffer.height), 0, 0);
            var folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Captures");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, $"{frame}-{variant}.png"), pixels.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = null;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(buffer);
            UnityEngine.Object.DestroyImmediate(pixels);
            UnityEngine.Object.DestroyImmediate(holder);
        }
    }

    private static void Require(bool success, string message)
    {
        if (!success)
            throw new InvalidOperationException(message);
    }
}
