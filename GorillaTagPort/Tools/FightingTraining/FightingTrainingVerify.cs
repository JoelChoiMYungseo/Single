using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class FightingTrainingVerify
{
    private static readonly Vector3 EntryEye = new(0, 1.5f, 1.25f);
    private static readonly Vector3 EntryLook = new(0, 1.05f, 8.0f);
    private static readonly Vector3 StanceEye = new(-.15f, 1.52f, 8.35f);
    private static readonly Vector3 StanceLook = new(0, 1.28f, 10);
    private static readonly string Media = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "media");

    public static void CaptureAndCheck()
    {
        Directory.CreateDirectory(Media);
        EditorSceneManager.OpenScene(FightingTrainingArt.ScenePath);
        var baselineColliders = Colliders();
        var baselineDoor = GameObject.Find("AccessDoorPlaceholder").transform.localToWorldMatrix;
        var baselineScript = Script();
        // Match the runtime reset pose in each side of the comparison without saving the baseline.
        GameObject.Find("Opponent").transform.position = new Vector3(0, 1, 10);
        Capture("01-entry-before", EntryEye, EntryLook);
        Capture("03-stance-before", StanceEye, StanceLook);

        // This call uses the Fighting-only integration patched into this verification copy.
        EditorSceneManager.OpenScene(FightingTrainingArt.ScenePath);
        SevenPortBuilders.BuildFighting();
        EditorSceneManager.OpenScene(FightingTrainingArt.ScenePath);
        Check(baselineColliders.SequenceEqual(Colliders()), "The authored physics colliders changed.");
        Check(baselineDoor == GameObject.Find("AccessDoorPlaceholder").transform.localToWorldMatrix,
            "The SDK access door moved.");
        Check(baselineScript == Script(), "The assembled CUSTOM script changed.");
        Check(GameObject.Find("Opponent").transform.position == new Vector3(0, 1, 10), "Dummy reset position");
        Check(GameObject.Find("Opponent").GetComponentsInChildren<Collider>().Length == 0, "Unexpected dummy collider");
        Check(GameObject.Find("Opponent").GetComponent<MeshRenderer>().sharedMaterials.Length == 1,
            "Expected one Luau-tinted material");
        CheckLayout();
        Capture("02-entry-after", EntryEye, EntryLook);
        Capture("04-stance-after", StanceEye, StanceLook);
        var renderer = GameObject.Find("Opponent").GetComponent<MeshRenderer>();
        var preview = new Material(renderer.sharedMaterial);
        var original = renderer.sharedMaterial;
        try
        {
            preview.SetColor("_BaseColor", FightingTrainingArt.Windup);
            renderer.sharedMaterial = preview;
            Capture("05-stance-windup-preview", StanceEye, StanceLook);
        }
        finally
        {
            renderer.sharedMaterial = original;
            Object.DestroyImmediate(preview);
        }
        Capture("06-ring-after", new Vector3(-1.3f, 1.53f, 6.1f), new Vector3(.4f, 2.32f, 14.5f));
        var content = GameObject.Find("FightingPortContent").transform;
        FightingTrainingArt.Apply(content);
        Check(content.Cast<Transform>().Count(t => t.name == "FightingTrainingArt") == 1,
            "The dressing should be safe to apply repeatedly.");
        EditorSceneManager.OpenScene(FightingTrainingArt.ScenePath);
        FightingTrainingArt.ApplyToScene();
        Debug.Log("[FightingTraining] Collider signature, access door, CUSTOM script, floor support, entry and punch clearance, mesh budget, captions and repeat application passed.");
    }

    public static void VerifyAndExport()
    {
        CaptureAndCheck();
        ExportQuest();
    }

    public static void ExportQuest()
    {
        var method = typeof(PortBatchExporter).GetMethod("ExportMaps", BindingFlags.Static | BindingFlags.NonPublic);
        method.Invoke(null, new object[] { new[] { "Fighting" } });
    }

    private static string Script() =>
        AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Port/FightingRun.asset").text;

    private static string[] Colliders() =>
        GameObject.Find("FightingPortContent").GetComponentsInChildren<BoxCollider>()
            .Select(c => c.name + "|" + c.transform.localToWorldMatrix + "|" + c.center + "|" + c.size +
                "|" + c.enabled + "|" + c.isTrigger)
            .OrderBy(name => name, StringComparer.Ordinal).ToArray();

    private static void CheckLayout()
    {
        var root = GameObject.Find("FightingTrainingArt");
        Check(root.GetComponentsInChildren<Collider>().Length == 0, "Art must be collider-free.");
        var filters = root.GetComponentsInChildren<MeshFilter>();
        int triangles = filters.Append(GameObject.Find("Opponent").GetComponent<MeshFilter>())
            .Sum(filter => filter.sharedMesh.triangles.Length / 3);
        Check(filters.Length == 4 && triangles < 24000, "Geometry budget exceeded: " + triangles);
        Physics.SyncTransforms();
        for (int i = 0; i <= 32; i++)
        {
            float z = Mathf.Lerp(1.25f, 9.3f, i / 32f);
            Check(Physics.Raycast(new Vector3(0, .25f, z), Vector3.down, .3f), "Floor gap at " + z);
        }
        // Temporary colliders probe visible geometry too, then are removed before capture/export.
        var temporary = filters.Select(filter =>
        {
            var collider = filter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
            return collider;
        }).ToArray();
        bool previousBackfaces = Physics.queriesHitBackfaces;
        try
        {
            Physics.queriesHitBackfaces = true;
            Physics.SyncTransforms();
            Clear(EntryEye, new Vector3(0, 1.3f, 9.65f), .10f);
            Clear(EntryEye, new Vector3(0, 1.5f, 5.25f), .28f);
            Clear(StanceEye, new Vector3(0, 1.12f, 9.65f), .08f);
            foreach (float side in new[] { -1f, 1f })
            {
                Clear(new Vector3(side * .33f, 1.15f, 8.65f), new Vector3(side * .15f, 1.26f, 9.7f), .12f);
                Clear(new Vector3(side * .52f, 1.48f, 8.65f), new Vector3(side * .32f, 1.48f, 9.65f), .12f);
            }
        }
        finally
        {
            Physics.queriesHitBackfaces = previousBackfaces;
            foreach (var collider in temporary)
                Object.DestroyImmediate(collider);
        }
        Debug.Log("[FightingTraining] " + triangles + " Blender triangles across five mesh renderers.");
    }

    private static void Clear(Vector3 start, Vector3 end, float radius)
    {
        Vector3 path = end - start;
        if (Physics.SphereCast(start, radius, path.normalized, out var hit, path.magnitude))
            throw new InvalidOperationException("Clearance blocked between " + start + " and " + end + " by " + hit.collider.name);
    }

    private static void Check(bool condition, string failure)
    {
        if (!condition)
            throw new InvalidOperationException(failure);
    }

    private static void Capture(string name, Vector3 eye, Vector3 look)
    {
        const int width = 1440;
        const int height = 900;
        var camera = new GameObject("Fighting Preview Camera", typeof(Camera)).GetComponent<Camera>();
        var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32,
            RenderTextureReadWrite.Default, 4);
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        // The SDK removes this Virtual Stump preview when packaging the map.
        var doorPreview = GameObject.Find("VirtualStump_Room");
        bool doorWasActive = doorPreview != null && doorPreview.activeSelf;
        if (doorWasActive)
            doorPreview.SetActive(false);
        try
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.055f, .040f, .083f);
            camera.fieldOfView = 66;
            camera.nearClipPlane = .025f;
            camera.allowHDR = false;
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Media, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            if (doorWasActive)
                doorPreview.SetActive(true);
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(camera.gameObject);
        }
    }
}
