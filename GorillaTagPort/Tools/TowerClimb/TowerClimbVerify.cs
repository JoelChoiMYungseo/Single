// Copy to Assets/Editor/TowerClimb in the isolated Unity project only.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class TowerClimbVerify
{
    private const float EyeHeight = 1.60f;
    private static string Output => Path.Combine(Path.GetDirectoryName(Application.dataPath), "TowerClimbEvidence");

    public static void Baseline()
    {
        EditorSceneManager.OpenScene(TowerClimbArt.ScenePath);
        Transform content = GameObject.Find("TowerPortContent").transform;
        File.WriteAllLines(Path.Combine(Directory.CreateDirectory(Output).FullName, "colliders.txt"),
            ColliderSignature(content));
        CaptureSet(content, "before");
    }

    public static void Candidate()
    {
        Directory.CreateDirectory(Output);
        TowerPortBuilder.Build(); // The validation copy has the replacement hook.
        Transform content = GameObject.Find("TowerPortContent").transform;
        VerifyGeometry(content);
        CaptureSet(content, "after");
    }

    public static void ExportQuest()
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        var export = typeof(PortBatchExporter).GetMethod("ExportMaps", flags)
            ?? throw new MissingMethodException("PortBatchExporter.ExportMaps");
        export.Invoke(null, new object[] { new[] { "Tower" } });

        EditorSceneManager.OpenScene("Assets/Scenes/Exported/TowerPort.unity");
        Transform content = GameObject.Find("TowerPortContent").transform;
        var layout = TowerClimbArt.ReadLayout();
        foreach (var box in layout.boxes)
        {
            var surface = content.Find(box.name);
            var collider = surface != null ? surface.GetComponent<BoxCollider>() : null;
            Require(collider != null && collider.enabled && collider.gameObject.activeInHierarchy,
                $"SDK stripped or disabled the gameplay collider {box.name}.");
        }
        Transform art = content.Find("TowerClimbArt");
        Require(art != null && art.GetComponentsInChildren<MeshRenderer>().Length > 0,
            "The staged SDK scene lost the Tower Climb renderers.");
        Require(art.GetComponentsInChildren<Collider>(true).Length == 0,
            "The staged SDK scene added an art collider.");
        Debug.Log($"[Tower Climb] SDK staging retained {layout.boxes.Length} course colliders and the canyon art.");
    }

    private static string[] ColliderSignature(Transform content) =>
        content.GetComponentsInChildren<BoxCollider>(true)
            .Select(box => FormattableString.Invariant(
                $"{box.name}|{box.transform.localPosition:F4}|{box.transform.localRotation:F4}|{box.transform.localScale:F4}|{box.center:F4}|{box.size:F4}|{box.enabled}|{box.isTrigger}|{box.gameObject.layer}"))
            .OrderBy(row => row, StringComparer.Ordinal).ToArray();

    private static void VerifyGeometry(Transform content)
    {
        var layout = TowerClimbArt.ReadLayout();
        Transform art = content.Find("TowerClimbArt");
        Require(art != null && art.GetComponentsInChildren<Collider>(true).Length == 0, "Art introduced a collider.");
        Require(ColliderSignature(content).SequenceEqual(File.ReadAllLines(Path.Combine(Output, "colliders.txt"))),
            "The collision signature differs from the original scene.");
        var door = GameObject.Find("AccessDoorPlaceholder").transform;
        Vector3 doorPosition = content.InverseTransformPoint(door.position);
        Vector3 doorForward = content.InverseTransformDirection(door.forward);
        Require(doorPosition.sqrMagnitude < .001f && Vector3.Angle(doorForward, Vector3.forward) < .05f,
            $"Entry placement changed: {doorPosition}, {doorForward}");
        Physics.SyncTransforms();

        foreach (var box in layout.boxes)
        {
            float top = box.center.y + box.size.y / 2;
            float x = box.center.x - 12f * Mathf.Round(box.center.x / 12f);
            float side = x < 0 ? -1f : 1f;
            var grip = new Vector3(box.center.x + side * (box.size.x / 2 - .10f), top, box.center.z);
            Require(Physics.Raycast(content.TransformPoint(grip + Vector3.up * .09f), -content.up, out RaycastHit hit,
                        .16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && hit.collider.name == box.name
                    && Mathf.Abs(content.InverseTransformPoint(hit.point).y - top) < .002f,
                $"Top grip probe failed at {box.name} ({hit.collider?.name}).");
        }

        // Approach each ledge from its outer x face with a hand-sized sphere.
        var steps = layout.boxes.Where(box => box.name.Contains("Step")).ToArray();
        foreach (var step in steps)
        {
            float relativeX = step.center.x - 12f * Mathf.Round(step.center.x / 12f);
            float sign = Mathf.Sign(relativeX);
            Vector3 inward = -sign * content.right;
            Vector3 edge = step.center + Vector3.right * sign * (step.size.x * .5f + .32f) + Vector3.up * .08f;
            Require(Physics.SphereCast(content.TransformPoint(edge), .07f, inward, out RaycastHit hit, .38f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.name == step.name,
                $"Hand approach probe failed at {step.name} ({hit.collider?.name}).");
        }

        foreach (float x in new[] { 0f, 12f, 24f })
        {
            for (int i = 0; i < 9; i++)
            {
                float z = 2.1f + i * .2f;
                Require(Physics.Raycast(content.TransformPoint(new Vector3(x, EyeHeight, z)), -content.up,
                            out RaycastHit hit, 1.62f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && Mathf.Abs(content.InverseTransformPoint(hit.point).y) < .002f,
                    $"Entry floor missing at ({x}, {z}).");
            }
        }

        var meshes = art.GetComponentsInChildren<MeshFilter>();
        for (int i = 0; i < 3; i++)
        {
            Transform route = art.Find($"Tower{i + 1:00}");
            Bounds bounds = route.GetComponentsInChildren<MeshRenderer>().First(r => r.sharedMaterial.name == "Edge").bounds;
            Vector3 center = content.InverseTransformPoint(bounds.center);
            Require(Mathf.Abs(center.x - 12 * i) < .01f && Mathf.Abs(center.z - 6f) < .01f,
                $"Imported route {i + 1} does not align with its collider center: {center}.");
            Require(Mathf.Abs(content.InverseTransformPoint(bounds.max).y - .65f * (20 + i * 4)) < .01f,
                $"Imported route {i + 1} does not align with its final step height.");
        }
        long triangles = meshes.Sum(filter => (long)filter.sharedMesh.GetIndexCount(0) / 3);
        string summary = $"Unity {Application.unityVersion} / {EditorUserBuildSettings.activeBuildTarget}\n"
                       + $"Entry door {doorPosition}, forward {doorForward}\n"
                       + $"{layout.boxes.Length} top probes, {steps.Length} hand spherecasts, 27 entry floor probes passed\n"
                       + $"Collider signature identical; new art colliders: 0\n"
                       + $"{meshes.Length} art renderers; {triangles:N0} art triangles\n";
        File.WriteAllText(Path.Combine(Output, "geometry.txt"), summary);
        Debug.Log("[Tower Climb] " + summary);
    }

    private static void CaptureSet(Transform content, string state)
    {
        string folder = Directory.CreateDirectory(Path.Combine(Output, state)).FullName;
        Capture(content, folder, "01-entry", new Vector3(0, EyeHeight, 1.66f), new Vector3(.15f, .04f, 5.55f), 71);
        Capture(content, folder, "02-three-towers", new Vector3(9.2f, EyeHeight, -15.5f), new Vector3(11.8f, 8.9f, 6f), 54);
        Capture(content, folder, "03-grip", new Vector3(-1.46f, 2.60f + EyeHeight, 6.30f), new Vector3(-.79f, 3.47f, 5.10f), 65);
        Capture(content, folder, "04-summit", new Vector3(-.8f, 13.5f + EyeHeight, 4.8f), new Vector3(.4f, 13.7f, 6.7f), 65);
    }

    private static void Capture(Transform content, string folder, string name, Vector3 eye, Vector3 view, float fov)
    {
        var cameraObject = new GameObject("Tower Climb review camera", typeof(Camera));
        var camera = cameraObject.GetComponent<Camera>();
        var target = new RenderTexture(1440, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            { antiAliasing = 4 };
        var image = new Texture2D(1440, 900, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            camera.enabled = false;
            camera.transform.position = content.TransformPoint(eye);
            camera.transform.LookAt(content.TransformPoint(view), content.up);
            camera.fieldOfView = fov;
            camera.nearClipPlane = .045f;
            camera.farClipPlane = 150f;
            camera.allowHDR = false;
            camera.GetUniversalAdditionalCameraData().allowXRRendering = false;
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            Require(RenderPipeline.SupportsRenderRequest(camera, request), "URP camera render request unavailable.");
            // Initialize URP per-material buffers before recording the first batchmode camera.
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(target);
        }
    }

    private static void Require(bool condition, string error)
    {
        if (!condition) throw new InvalidOperationException(error);
    }
}
