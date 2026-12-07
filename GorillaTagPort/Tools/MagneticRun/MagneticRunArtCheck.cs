using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MagneticRunArtCheck
{
    private const string ScenePath = "Assets/Scenes/MagneticPort.unity";
    private static readonly string Output = Path.Combine(Application.dataPath, "../Exports/ArtCapture");

    public static void CaptureAndCheck()
    {
        ShaderUtil.allowAsyncCompilation = false;
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene(ScenePath);
        var lab = GameObject.Find("MagneticRunLab");
        Require(!lab, "Restore the baseline scene before running the comparison.");
        Physics.SyncTransforms();
        var originalColliders = Colliders();
        CaptureViews("before");

        MagneticPortBuilder.Build();
        MagneticRunArt.Dress(GameObject.Find("MagneticPortContent").transform);
        Require(GameObject.Find("MagneticPortContent").GetComponentsInChildren<Transform>()
            .Count(child => child.name == MagneticRunArt.RootName) == 1,
            "Repeated art application created duplicate roots.");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Physics.SyncTransforms();
        var rebuilt = Colliders();
        Require(originalColliders.SequenceEqual(rebuilt),
            "Collider names, world bounds or trigger states changed.\n" + string.Join("\n", rebuilt));
        lab = GameObject.Find("MagneticRunLab");
        var meshes = lab.GetComponentsInChildren<MeshFilter>();
        Require(meshes.All(mesh => mesh.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)),
            "A mesh is missing its baked face colors.");
        Debug.Log($"[MagneticArt] Model {meshes.Length} meshes, {meshes.Sum(x => x.sharedMesh.GetIndexCount(0) / 3)} triangles");
        var door = GameObject.Find("AccessDoorPlaceholder").transform;
        var origin = GameObject.Find("PortOrigin").transform;
        Debug.Log($"[MagneticArt] Entry door at {door.position}, forward {door.forward}, origin {origin.position}");
        Require(Vector3.Distance(door.position, origin.position) < .01f && Vector3.Dot(door.forward, origin.forward) > .99f,
            "Door position or approach heading differs from the content origin.");
        Require(lab.GetComponentsInChildren<Collider>().Length == 0, "Art must not add a collision surface.");
        for (int x = -1; x <= 1; x++)
        {
            Require(!Physics.SphereCast(new Vector3(x, 1.1f, 1.25f), .18f, Vector3.forward, out _, 53,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), $"Hand lane at x={x} is blocked.");
            foreach (var z in new[] { 1.25f, 4f, 5f, 18f, 31f, 44f, 55f })
                Require(Physics.Raycast(new Vector3(x, 1.2f, z), Vector3.down, out var floor, 1.3f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.point.y is > -.01f and < .01f,
                    $"Gap in floor at x={x}, z={z}.");
        }

        for (int i = 0; i < 3; i++)
        {
            string name = "MetalGate_" + i;
            var box = GameObject.Find(name).GetComponent<BoxCollider>().bounds;
            var target = meshes.First(mesh => mesh.name == $"Target{i}__Graphite").GetComponent<MeshRenderer>().bounds;
            Debug.Log($"[MagneticArt] {name} col={box} art={target}");
            Require(Vector3.Distance(box.center, target.center) < .04f, "Misaligned " + name);
            foreach (float x in new[] { -.70f, .70f })
            {
                var hand = new Vector3(x, 1.18f, i == 0 ? 2.5f : box.center.z - 13);
                var front = new Vector3(box.center.x, 1.28f, box.min.z - .02f);
                Require(Physics.Raycast(hand, (front - hand).normalized, out var hit, 16,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.name == name,
                    $"Front plate for {name} cannot be hit from the sampled hand pose x={x}.");
                hand = new Vector3(x, 1.18f, box.center.z);
                Require(Physics.Raycast(hand, box.center.x < 0 ? Vector3.left : Vector3.right, out hit, 16,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.name == name,
                    $"Side plate for {name} cannot be hit from the sampled hand pose x={x}.");
            }
        }
        Debug.Log("[MagneticArt] Collider parity, entry ground, clear center hand lane and six front/side pose pairs passed.");
        CaptureViews("after");
    }

    public static void ExportQuest()
    {
        // Reuse the project's version-pinned SDK adapter in this map's isolated copy.
        var method = typeof(PortBatchExporter).GetMethod("ExportMaps", BindingFlags.NonPublic | BindingFlags.Static);
        method.Invoke(null, new object[] { new[] { "Magnetic" } });
    }

    public static void RecaptureSavedScene()
    {
        ShaderUtil.allowAsyncCompilation = false;
        EditorSceneManager.OpenScene(ScenePath);
        Require(GameObject.Find("MagneticRunLab"), "The saved lab scene is missing.");
        CaptureViews("after");
    }

    private static string[] Colliders() => GameObject.Find("MagneticPortContent").GetComponentsInChildren<Collider>()
        .Select(c => $"{c.name}:{c.GetType().Name}:{c.isTrigger}:{c.bounds.center:F4}:{c.bounds.size:F4}")
        .OrderBy(text => text, StringComparer.Ordinal)
        .ToArray();

    private static void CaptureViews(string stage)
    {
        Frame(stage + "-first-target", new Vector3(.05f, 1.47f, 9f), new Vector3(-.8f, 1.62f, 19), 52);
        Frame(stage + "-exit", new Vector3(.14f, 1.47f, 52.2f), new Vector3(0, 1.92f, 58.2f), 52);
        EntryFrame(stage + "-entry");
    }

    private static void EntryFrame(string name) =>
        Frame(name, new Vector3(0, 1.47f, 1.25f), new Vector3(0, 1.51f, 18), 55);

    private static void Frame(string name, Vector3 eye, Vector3 aim, float fov)
    {
        const int width = 1440, height = 810;
        var camera = new GameObject("Temporary eye-level camera").AddComponent<Camera>();
        var buffer = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        var png = new Texture2D(width, height, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            camera.transform.position = eye;
            camera.transform.LookAt(aim);
            camera.fieldOfView = fov;
            camera.nearClipPlane = .055f;
            camera.farClipPlane = 90f;
            camera.targetTexture = buffer;
            // The first manual camera render initializes this project's render pipeline.
            // Discard it, then capture with the initialized material and camera state.
            camera.Render();
            camera.Render();
            RenderTexture.active = buffer;
            png.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), png.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            UnityEngine.Object.DestroyImmediate(png);
            RenderTexture.ReleaseTemporary(buffer);
        }
    }

    private static void Require(bool condition, string issue)
    {
        if (!condition)
            throw new InvalidOperationException(issue);
    }
}
