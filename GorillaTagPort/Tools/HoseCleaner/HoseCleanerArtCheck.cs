// Copy to Assets/Editor in the isolated validation project.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class HoseCleanerArtCheck
{
    private static readonly string Output = Path.Combine("Exports", "HoseCleaner-art-local", "media");
    private static Transform Content => GameObject.Find(HoseCleanerWashBay.ContentName).transform;

    public static void CaptureAndCheck()
    {
        Directory.CreateDirectory(Output);
        string scene = HoseCleanerWashBay.ScenePath;
        EditorSceneManager.OpenScene(scene);
        Physics.SyncTransforms();
        string[] collisions = ColliderLayout();
        CaptureEntry("01-entry-before");
        CaptureBay("03-target-before");

        // Invoke the integration point in the verification copy, including BuildAll's path.
        SevenPortBuilders.BuildHoseCleaner();
        Physics.SyncTransforms();
        Check(ColliderLayout().SequenceEqual(collisions), "Collider layout changed");
        Check(GameObject.Find("AccessDoorPlaceholder") != null &&
              GameObject.Find("PortOrigin").transform.position == Vector3.zero, "Missing entry anchors");
        var hall = Content.Find("HoseCleanerWashHall");
        var hallRenderers = hall.GetComponentsInChildren<MeshRenderer>()
            .Where(r => r.GetComponent<MeshFilter>() != null).ToArray();
        Bounds bounds = hallRenderers[0].bounds;
        foreach (MeshRenderer renderer in hallRenderers) bounds.Encapsulate(renderer.bounds);
        Debug.Log($"[Hose Art] Hall bounds {bounds}; geometry spans the start and wash course.");
        Check(bounds.min.z >= 0 && bounds.min.z <= 2.7f && bounds.max.z > 53 && bounds.max.z < 55 &&
              bounds.min.y >= -.01f && bounds.max.y < 5, "FBX is on the wrong axis or scale");
        var valves = hall.Find("WashHall_Amber").GetComponent<MeshFilter>();
        Vector3[] valveVertices = valves.sharedMesh.vertices.Select(valves.transform.TransformPoint).ToArray();
        Vector3 ground = new(0, -.03f, 0);
        for (float z = .25f; z <= 53; z += .25f)
        {
            Check(Physics.Raycast(new Vector3(0, .60f, z), Vector3.down, .68f), $"Floor gap at {z}");
            ground.z = z;
            Check(!Physics.CheckCapsule(ground + Vector3.up*.64f, ground + Vector3.up*1.50f,
                .28f, Physics.AllLayers, QueryTriggerInteraction.Ignore), $"Centerline blocked at {z}");
        }
        foreach (int index in Enumerable.Range(0, 5))
        {
            Transform target = Content.Find("DirtTarget_" + index);
            Vector3 p = target.position;
            Check(valveVertices.Any(v => Mathf.Abs(v.x - Mathf.Sign(p.x)*3.68f) < .4f &&
                  v.z > p.z + .4f && v.z < p.z + 1.8f && v.y > .8f), $"Valve {index} is on the wrong side");
            Bounds face = target.GetComponent<MeshRenderer>().bounds;
            Check(face.center.z < p.z && face.min.z >= p.z - .22f && face.extents.y > .7f &&
                  Mathf.Abs(face.center.x - p.x) < .01f, $"Target {index} face is misaligned: {face}");
            int rays = 0;
            foreach (float x in new[] {-.50f, 0, .50f})
            foreach (float y in new[] {-.50f, 0, .50f})
            {
                Vector3 sample = p + new Vector3(x, y, 0);
                float approach = index == 0 ? 5 : p.z-5;
                Vector3 hand = new(.34f, 1.16f, approach);
                Check(Physics.Raycast(hand, (sample-hand).normalized, out RaycastHit hit, 8,
                    Physics.AllLayers, QueryTriggerInteraction.Ignore) && hit.collider.transform == target,
                    $"Target {index} hand ray obstructed at {x},{y}");
                Check(Mathf.Abs(hit.point.x-p.x) <= 1.02f && Mathf.Abs(hit.point.y-p.y) <= 1.02f &&
                      Mathf.Abs(hit.point.z-p.z) <= .22f, $"Target {index} hit outside Luau bounds");
                rays++;
            }
            Debug.Log($"[Hose Art] Target {index}: {rays} in-range hits within unchanged Luau bounds.");
        }
        var added = hallRenderers.Select(r => r.GetComponent<MeshFilter>())
            .Concat(Content.Find("HoseCleanerPlateTrim").GetComponentsInChildren<MeshFilter>())
            .Concat(Enumerable.Range(0, 5).Select(i => Content.Find("DirtTarget_" + i).GetComponent<MeshFilter>()))
            .ToArray();
        long triangles = added.Sum(f => (long)f.sharedMesh.GetIndexCount(0) / 3);
        Check(added.All(f => f.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)),
              "Missing FBX vertex shades");
        var board = Content.Find("HoseCleanerStatus").GetComponent<Renderer>().bounds;
        Check(board.size.x < 3.85f && board.min.y > 2.32f && board.max.y < 2.74f,
            "Runtime help does not fit the entry board");
        Debug.Log($"[Hose Art] Collider layout unchanged ({collisions.Length}); " +
                  $"added/replaced geometry {added.Length} renderers, {triangles} triangles before SDK packaging.");
        CaptureEntry("02-entry-after");
        CaptureBay("04-target-dirty");
        var first = Content.Find("DirtTarget_0").GetComponent<MeshRenderer>();
        var clean = new Material(first.sharedMaterial);
        clean.SetColor("_BaseColor", new Color(.20f, .80f, .70f));
        Material original = first.sharedMaterial;
        try { first.sharedMaterial = clean; CaptureBay("05-target-clean-simulation"); }
        finally { first.sharedMaterial = original; Object.DestroyImmediate(clean); }
    }

    public static void Export()
    {
        string temporary = Path.GetFullPath("TempHoseCleaner");
        Directory.CreateDirectory(temporary);
        Environment.SetEnvironmentVariable("TMP", temporary);
        Environment.SetEnvironmentVariable("TEMP", temporary);
        PlayerSettings.companyName = "HoseCleanerArtValidation";
        PlayerSettings.productName = "HoseCleanerArtValidation";
        Debug.Log("[Hose Art] SDK temporary cache " + Application.temporaryCachePath);
        Check(Application.temporaryCachePath.Contains("HoseCleanerArtValidation"),
            "SDK temporary cache must be isolated to Hose Cleaner");
        HoseCleanerWashBay.ApplyToScene();
        string[] colliders = ColliderLayout();
        int renderers = Content.GetComponentsInChildren<Renderer>().Length;
        HoseCleanerWashBay.ApplyToScene();
        Physics.SyncTransforms();
        Check(Content.GetComponentsInChildren<Renderer>().Length == renderers &&
              ColliderLayout().SequenceEqual(colliders), "Art application is not repeatable");
        Debug.Log("[Hose Art] Repeated art application preserves renderer count and collider layout.");
        var method = typeof(PortBatchExporter).GetMethod("ExportMaps", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new MissingMethodException(nameof(PortBatchExporter), "ExportMaps");
        method.Invoke(null, new object[] { new[] { "HoseCleaner" } });
    }

    private static string[] ColliderLayout() => Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
        .Select(c => $"{c.name}|{c.GetType().Name}|{c.bounds.ToString("F5")}|{c.isTrigger}|{c.enabled}")
        .OrderBy(s => s).ToArray();

    private static void CaptureEntry(string name) =>
        Capture(name, new Vector3(0, 1.55f, .58f), new Vector3(0, .92f, 5.1f));

    private static void CaptureBay(string name) =>
        Capture(name, new Vector3(-.33f, 1.55f, 8.3f), new Vector3(-1.77f, 1.47f, 12.3f));

    private static void Capture(string name, Vector3 position, Vector3 lookAt)
    {
        const int width = 1440, height = 900;
        var cameraObject = new GameObject("Temporary QA Camera", typeof(Camera));
        var camera = cameraObject.GetComponent<Camera>();
        cameraObject.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt-position));
        camera.fieldOfView = 57;
        camera.nearClipPlane = .04f;
        camera.farClipPlane = 90;
        var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(target);
        }
    }

    private static void Check(bool result, string detail)
    {
        if (!result) throw new InvalidOperationException("[Hose Art] " + detail);
    }
}
