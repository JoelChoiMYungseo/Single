using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

internal static class SquishySquadVerification
{
    private const string Scene = "Assets/Scenes/SquishyPort.unity";
    private static string Project => Path.GetDirectoryName(Application.dataPath);
    private static string Output => Path.Combine(Project, "Exports", "SquishySquad-art-local", "media");
    internal static bool IncludeArt { get; private set; } = true;

    public static void Compare()
    {
        Guard();
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene(Scene);
        IncludeArt = false;
        try { SevenPortBuilders.BuildSquishy(); }
        finally { IncludeArt = true; }
        var baseline = Audit("before");
        CaptureSet("before");
        SevenPortBuilders.BuildSquishy(); // With the Squishy-only call point wired in this verification copy.
        var trial = Audit("after");
        if (!baseline.SequenceEqual(trial))
            throw new InvalidOperationException("Collider inventory or probe results changed.");
        Debug.Log("[Squishy Art] Eye-height comparison and equal collision probes verified.");
    }

    public static void CaptureAndExportQuest()
    {
        Guard();
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene(Scene);
        Audit("after");
        CaptureSet("after");
        EditorSceneManager.OpenScene(Scene);
        ExportQuest();
    }

    public static void ExportQuest()
    {
        Guard();
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        MethodInfo export = typeof(PortBatchExporter).GetMethod("Export", flags);
        if (export == null) throw new InvalidOperationException("Missing pinned SDK batch adapter.");
        string output = Path.Combine(Project, "Exports", "SquishySquad-art-local");
        Directory.CreateDirectory(output);
        Debug.Log("[Squishy Art] TMP=" + Path.GetTempPath() + " persistent=" + Application.temporaryCachePath);
        export.Invoke(null, new object[] { "Squishy", output });
    }

    private static void Guard()
    {
        if (!Application.isBatchMode || Application.unityVersion != "6000.1.9f1" ||
            Path.GetFileName(Project) != "SquishyVerify")
            throw new InvalidOperationException("Run only in the SquishyVerify project using Unity 6000.1.9f1.");
    }

    private static Transform Find(string name) => GameObject.Find(name).transform;

    private static string[] Audit(string phase)
    {
        Transform content = Find("SquishyPortContent");
        Transform door = Find("AccessDoorPlaceholder");
        Physics.SyncTransforms();
        var colliders = content.GetComponentsInChildren<Collider>(true)
            .Select(c => $"{c.name}: {c.GetType().Name} at {c.transform.position:F4}, " +
                         $"scale {c.transform.lossyScale:F4}, " +
                         $"box {(c is BoxCollider box ? box.size.ToString("F4") : "-")}, " +
                         $"enabled={c.enabled}, trigger={c.isTrigger}")
            .OrderBy(s => s).ToList();
        colliders.Add($"Door local: {door.localPosition:F4} / {door.localRotation.eulerAngles:F4}");
        colliders.Add($"Origin: {Find("PortOrigin").position:F4}");
        foreach (float z in new[] { .75f, 2.65f, 4.25f, 5f, 7f, 9f, 18f, 27f })
        {
            if (!Physics.Raycast(new Vector3(0, 1.62f, z), Vector3.down, out RaycastHit hit, 2f))
                throw new InvalidOperationException($"Missing floor at z={z}");
            colliders.Add($"Floor z={z}: y={hit.point.y:F4}");
        }
        foreach (float x in new[] { -.55f, 0, .55f })
        {
            bool collision = Physics.SphereCast(new Vector3(x, 1.12f, 5), .11f, Vector3.forward, out _, 4.2f);
            if (collision) throw new InvalidOperationException($"Blocked hand path at x={x}");
            colliders.Add($"Hand corridor x={x}: clear");
        }
        if (Physics.Linecast(new Vector3(0, 1.62f, 5), Find("Ally").position))
            throw new InvalidOperationException("Ally obscured by a collider.");
        for (int i = 1; i <= 3; i++)
        {
            Vector3 position = new Vector3(i % 2 == 0 ? -5 : 5, 1, 13 + i * 2);
            if (Physics.Linecast(new Vector3(0, 1.62f, 5), position))
                throw new InvalidOperationException("An initial enemy is obscured by a collider.");
        }
        foreach (Transform item in content)
            if (item.name == "Ally" || item.name.StartsWith("Enemy_", StringComparison.Ordinal))
                if (item.GetComponent<Collider>() || !item.GetComponent<MeshRenderer>())
                    throw new InvalidOperationException("Gameplay actor contract changed: " + item.name);
        if (phase == "after")
        {
            Transform art = Find("SquishySquadArt");
            Bounds landing = art.Find("Candy_Landing").GetComponent<MeshFilter>().sharedMesh.bounds;
            Bounds entry = art.Find("Candy_Entry").GetComponent<MeshFilter>().sharedMesh.bounds;
            if (Mathf.Abs(landing.min.z - 9) > .15f || Mathf.Abs(landing.max.z - 27) > .15f ||
                entry.center.z < 4 || entry.center.z > 6)
                throw new InvalidOperationException($"Squishy FBX import changed the arena axes: {entry} / {landing}");
            var meshes = art.GetComponentsInChildren<MeshFilter>().Select(x => x.sharedMesh)
                .Concat(new[] { Find("Ally").GetComponent<MeshFilter>().sharedMesh,
                                Find("Enemy_1").GetComponent<MeshFilter>().sharedMesh,
                                Find("ArenaPost_0").GetComponent<MeshFilter>().sharedMesh }).ToArray();
            int triangles = meshes.Sum(m => m.triangles.Length / 3);
            Debug.Log($"[Squishy Art] {triangles} unique triangles across {meshes.Length} meshes.");
            foreach (Transform item in art)
                if (item.TryGetComponent(out MeshFilter filter))
                    Debug.Log($"[Squishy Art] {item.name} {filter.sharedMesh.bounds}");
        }
        colliders.Add("Eye-to-ally and eye-to-initial-enemy collider rays: clear");
        File.WriteAllLines(Path.Combine(Output, "..", phase + "-probes.txt"), colliders);
        return colliders.ToArray();
    }

    private static void CaptureSet(string phase)
    {
        Capture(phase + "-01-entry", new Vector3(0, 1.62f, .75f), new Vector3(0, 1.72f, 7));
        var enemies = Enumerable.Range(1, 8).Select(i => Find("Enemy_" + i)).ToArray();
        var positions = enemies.Select(x => x.position).ToArray();
        try
        {
            for (int i = 0; i < 8; i++)
            {
                enemies[i].position = new Vector3(i % 2 == 0 ? 5 : -5, 1, 15 + i * 2);
                enemies[i].GetComponent<Renderer>().enabled = i < 3;
            }
            Capture(phase + "-02-pickup", new Vector3(-.75f, 1.62f, 5.42f), new Vector3(.15f, 1.08f, 9));
            Capture(phase + "-03-landing", new Vector3(2.1f, 1.62f, 8.05f), new Vector3(.1f, 1.05f, 18));
        }
        finally
        {
            for (int i = 0; i < 8; i++)
            {
                enemies[i].position = positions[i];
                enemies[i].GetComponent<Renderer>().enabled = true;
            }
        }
    }

    private static void Capture(string name, Vector3 eye, Vector3 subject)
    {
        const int width = 1280, height = 720;
        var rig = new GameObject("Temporary Squishy art camera");
        var camera = rig.AddComponent<Camera>();
        rig.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(subject - eye));
        camera.fieldOfView = 59;
        camera.nearClipPlane = .05f;
        camera.farClipPlane = 130;
        camera.clearFlags = RenderSettings.skybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(148, 177, 205, 255);
        var buffer = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var readback = new Texture2D(width, height, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            buffer.Create();
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = buffer };
            if (!RenderPipeline.SupportsRenderRequest(camera, request))
                throw new InvalidOperationException("URP camera render request is unavailable.");
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = buffer;
            readback.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            readback.Apply();
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), readback.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            buffer.Release();
            UnityEngine.Object.DestroyImmediate(readback);
            UnityEngine.Object.DestroyImmediate(buffer);
            UnityEngine.Object.DestroyImmediate(rig);
        }
    }
}
