using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class SurvivorArenaVerify
{
    const string ScenePath = "Assets/Scenes/SurvivorPort.unity";
    static string Output => Path.Combine(Environment.CurrentDirectory, "SurvivorQA");

    public static void Baseline()
    {
        EditorSceneManager.OpenScene(ScenePath);
        Compare("before");
    }

    public static void CompareBuild()
    {
        Baseline();
        Art();
    }

    public static void Art()
    {
        EditorSceneManager.OpenScene(ScenePath);
        SevenPortBuilders.BuildSurvivor();
        CheckArt();
        Compare("after");
    }

    public static void Apply()
    {
        SurvivorArenaArt.ApplyToScene();
        CheckArt();
        Compare("after");
    }

    public static void Inspect()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var content = Origin.parent;
        foreach (var filter in content.Find("SurvivorArenaArt").GetComponentsInChildren<MeshFilter>()
                     .Append(content.Find("Enemy_1").GetComponent<MeshFilter>()))
        {
            var renderer = filter.GetComponent<Renderer>();
            var asset = AssetDatabase.GetAssetPath(filter.sharedMesh);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(asset);
            var node = model.GetComponentInChildren<MeshFilter>();
            Debug.Log($"[SurvivorQA] {filter.name} mesh {filter.sharedMesh.bounds} render {renderer.bounds} " +
                $"world {filter.transform.position} rotation {filter.transform.eulerAngles} scale {filter.transform.lossyScale}; " +
                $"FBX template root {model.transform.localToWorldMatrix} child {node.transform.localToWorldMatrix}");
        }
    }

    public static void Export()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("Use Unity 6000.1.9f1 in the Survivor validation copy.");
        string temporary = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "SurvivorTemp"));
        if (Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) != temporary)
            throw new InvalidOperationException("Launch Unity with SurvivorTemp assigned to TMP and TEMP.");
        Directory.CreateDirectory(Output);
        typeof(PortBatchExporter).GetMethod("Export", BindingFlags.NonPublic | BindingFlags.Static)
            .Invoke(null, new object[] { "Survivor", Output });
    }

    static Transform Origin => GameObject.Find("PortOrigin").transform;
    static Vector3 World(Vector3 p) => Origin.TransformPoint(p);

    static void Compare(string pass)
    {
        Directory.CreateDirectory(Output);
        var door = GameObject.Find("AccessDoorPlaceholder").transform;
        Debug.Log($"[SurvivorQA] AccessDoorPlaceholder {door.position}; PortOrigin {Origin.position}");
        foreach (var c in door.GetComponentsInChildren<Collider>(true))
            Debug.Log($"[SurvivorQA] SDK door collider {c.name} {c.bounds}");
        Capture(pass + "-entry", new Vector3(0, 1.62f, .75f), new Vector3(0, .24f, 8));
        Capture(pass + "-arena", new Vector3(0, 1.62f, 7), new Vector3(0, 1.30f, 20));
        var enemy = GameObject.Find("Enemy_1");
        enemy.transform.position = World(new Vector3(-1.6f, 1, 12));
        GameObject.Find("Enemy_2").transform.position = World(new Vector3(2.2f, 1, 15));
        Capture(pass + "-combat", new Vector3(0, 1.62f, 8.5f), new Vector3(0, 1.20f, 17));
    }

    static void Capture(string file, Vector3 position, Vector3 focus)
    {
        var obj = new GameObject("Temporary QA Camera", typeof(Camera));
        var camera = obj.GetComponent<Camera>();
        obj.transform.position = World(position);
        obj.transform.LookAt(World(focus));
        camera.fieldOfView = 61;
        camera.nearClipPlane = .05f;
        camera.farClipPlane = 140;
        var target = new RenderTexture(1440, 810, 24) { antiAliasing = 4 };
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            File.WriteAllBytes(Path.Combine(Output, file + ".png"), image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(obj);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(target);
        }
    }

    static void CheckArt()
    {
        var content = Origin.parent;
        var art = content.Find("SurvivorArenaArt");
        if (art.GetComponentsInChildren<Collider>(true).Length != 0)
            throw new Exception("Survivor art hierarchy added collision.");
        var all = content.GetComponentsInChildren<Collider>(true);
        var names = all.Select(c => c.name).OrderBy(n => n).ToArray();
        string[] expected = { "ArenaFloor", "ArenaPost_0", "ArenaPost_1", "ArenaPost_2", "ArenaPost_3", "Entry" };
        if (!names.SequenceEqual(expected)) throw new Exception("Collider names changed: " + string.Join(", ", names));
        var door = GameObject.Find("AccessDoorPlaceholder").transform;
        if (Origin.InverseTransformPoint(door.position).sqrMagnitude > .0001f || Vector3.Dot(door.forward, Origin.forward) < .999f)
            throw new Exception("SDK access door no longer aligns with the approach.");
        var markers = art.GetComponentsInChildren<MeshRenderer>().Single(renderer => renderer.name == "StartChevrons");
        var approach = new Bounds();
        approach.SetMinMax(Origin.InverseTransformPoint(markers.bounds.min), Origin.InverseTransformPoint(markers.bounds.max));
        if (approach.min.z < 1.25f || approach.min.z > 2f || approach.max.z < 3.5f ||
            approach.max.z > 6f || approach.size.x > 2f || approach.max.y > .07f)
            throw new Exception("Start chevrons are outside the doorway-to-trigger route: " + approach);
        Physics.SyncTransforms();
        foreach (float z in new[] { .1f, .75f, 1.25f, 2f, 4f, 5f, 7f, 15f, 28.8f })
        {
            if (!Physics.Raycast(World(new Vector3(0, 1, z)), Vector3.down, out var ground, 1.05f) ||
                Mathf.Abs(Origin.InverseTransformPoint(ground.point).y) > .005f)
                throw new Exception($"Ground continuity failed at z={z}.");
            foreach (float x in new[] { -.95f, 0, .95f })
                if (Physics.CheckSphere(World(new Vector3(x, .8f, z)), .19f))
                    throw new Exception($"Hand clearance failed at x={x} z={z}.");
        }
        foreach (float x in new[] { -11f, -5f, 0f, 5f, 11f })
            foreach (float height in new[] { .32f, .8f, 1.25f })
                if (Physics.SphereCast(World(new Vector3(x, height, 4.5f)), .19f, Vector3.forward, out var blocked, 23.5f))
                    throw new Exception($"Hand sweep blocked by {blocked.collider.name} at x={x} y={height}.");

        for (int i = 1; i <= 8; ++i)
        {
            var enemy = content.Find("Enemy_" + i);
            Vector3 position = new Vector3(i % 2 == 0 ? -10 : 10, 1, 10 + i * 2);
            var mesh = enemy.GetComponent<MeshFilter>().sharedMesh;
            if (enemy.localPosition != position || enemy.GetComponent<Renderer>() == null ||
                enemy.GetComponentsInChildren<Renderer>().Length != 1 || enemy.GetComponent<Collider>() != null ||
                !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))
                throw new Exception($"Enemy_{i} contracts failed.");
            if (mesh.bounds.min.y < -1f || mesh.bounds.min.y > -.90f || mesh.bounds.max.y < .55f)
                throw new Exception("Enemy FBX orientation or scale is incorrect: " + mesh.bounds);
            if (Physics.Linecast(World(new Vector3(0, 1.62f, 5)), enemy.position))
                throw new Exception($"Enemy_{i} sightline blocked.");
        }
        var filters = art.GetComponentsInChildren<MeshFilter>();
        int triangles = filters.Sum(f => f.sharedMesh.triangles.Length / 3);
        Debug.Log($"[SurvivorQA] SDK door alignment, chevron placement, floor continuity, 27 hand clearance samples, 15 hand sweeps and 8 target sightlines passed. {filters.Length} scenery renderers; {triangles} scenery triangles; {content.Find("Enemy_1").GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3} triangles per enemy.");
    }
}
