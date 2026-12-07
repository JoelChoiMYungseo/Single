using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CartArtVerify
{
    private static string Output => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Captures");

    public static void BuildAndCapture()
    {
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene(CartDownhillArt.ScenePath);
        var baseline = Gameplay();
        Capture("before");
        CartPortBuilder.Build();
        CartDownhillArt.ApplyAndSave();
        var gameplay = Gameplay();
        Require(gameplay.SequenceEqual(baseline), "Gameplay snapshot changed. Baseline: " +
            string.Join(" | ",baseline) + " Current: " + string.Join(" | ",gameplay));
        var scenery = GameObject.Find("CartDownhillScenery");
        Require(scenery != null && Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name == scenery.name) == 1,
            "Reapplying art should leave exactly one scenery instance.");
        Require(scenery.GetComponentsInChildren<Collider>().Length == 0, "Art must not set new physics.");
        var sections = scenery.GetComponentsInChildren<MeshFilter>();
        Require(sections.Length == 9, "Expected nine Blender mesh sections.");
        long triangles = 0;
        foreach (var filter in sections)
        {
            var mesh = filter.sharedMesh;
            Require(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), filter.name + " missing vertex tint.");
            triangles += (long)mesh.GetIndexCount(0) / 3;
            Debug.Log($"[CartArt] {filter.name}: {filter.GetComponent<Renderer>().bounds} {mesh.GetIndexCount(0)/3} tris");
        }
        for (int i = 1; i <= 3; i++)
        {
            var bounds = GameObject.Find("RaceGate0" + i).GetComponent<Renderer>().bounds;
            Require(Mathf.Abs(bounds.center.z - i*20) < 1f, "FBX orientation or gate depth.");
        }
        Physics.SyncTransforms();
        var dispenser = GameObject.Find("HoverboardDispenser");
        var area = GameObject.Find("HoverboardArea").GetComponent<BoxCollider>();
        Require(area.isTrigger && area.bounds.Contains(dispenser.transform.position), "Dispenser outside area.");
        CheckFree(new Vector3(0,.14f,.55f), new Vector3(0,1.7f,1.95f), .12f);
        CheckFree(new Vector3(0,.21f,2.1f), new Vector3(0,1.7f,4.12f), .18f);
        for (int i=0; i<122; i++)
        {
            float z=5.5f+i*.5f;
            float y=4-(z-35)*Mathf.Tan(7.5f*Mathf.Deg2Rad)+.177f;
            foreach (var x in new[] { -2.45f, -1.4f, 0f, 1.4f, 2.45f })
            {
                Require(!Physics.CheckSphere(new Vector3(x,y+.32f,z),.16f,~0,QueryTriggerInteraction.Ignore),
                    $"Hand-path proxy contact at x={x} z={z}");
                Require(Physics.Raycast(new Vector3(x,y+.30f,z),Vector3.down,.5f,~0,QueryTriggerInteraction.Ignore),
                    $"No track support at x={x} z={z}");
            }
        }
        Debug.Log($"[CartArt] Geometry verified: {sections.Length} meshes, {triangles} triangles, 610 hand-clearance and ground samples.");
        foreach (var item in gameplay) Debug.Log("[CartArt] " + item);
        Capture("after");
    }

    public static void Export()
    {
        var export = typeof(PortBatchExporter).GetMethod("ExportMaps", BindingFlags.Static | BindingFlags.NonPublic);
        export.Invoke(null, new object[] { new[] { "Cart" } });
    }

    private static string[] Gameplay()
    {
        var root = GameObject.Find("MapRoot");
        var content = root.transform.Find("CartPortContent");
        var items = new List<string>();
        foreach (var col in root.GetComponentsInChildren<BoxCollider>())
        {
            items.Add($"{col.name}: {col.transform.position.ToString("F4")} / {col.transform.rotation.eulerAngles.ToString("F4")} / " +
                $"{col.transform.lossyScale.ToString("F4")} center={col.center.ToString("F4")} size={col.size.ToString("F4")} trigger={col.isTrigger}");
        }
        foreach (var name in new[] { "PortOrigin", "HoverboardDispenser", "EntryArrows", "EntryInstruction",
                     "Checkpoint_1", "Checkpoint_2", "Checkpoint_3", "FinishSign" })
        {
            var child = content.Find(name);
            items.Add($"{name}: {child.position.ToString("F4")} / {child.rotation.eulerAngles.ToString("F4")}");
        }
        items.Add("AccessDoorPlaceholder: " + root.transform.Find("AccessDoorPlaceholder").position.ToString("F4"));
        var descriptor = new SerializedObject(root.GetComponent("MapDescriptor"));
        var script = (TextAsset)descriptor.FindProperty("CustomGamemode").objectReferenceValue;
        Require(script != null, "Missing CUSTOM gamemode.");
        using var sha = System.Security.Cryptography.SHA256.Create();
        items.Add("Luau SHA256: " + BitConverter.ToString(sha.ComputeHash(script.bytes)));
        return items.OrderBy(item => item).ToArray();
    }

    private static void CheckFree(Vector3 bottom, Vector3 top, float radius)
    {
        Require(!Physics.CheckCapsule(bottom + Vector3.up*radius, top, radius, ~0, QueryTriggerInteraction.Ignore),
            $"Unexpected collider from {bottom} to {top}");
    }

    private static void Capture(string variant)
    {
        var cameraObject = new GameObject("Cart local capture camera");
        var camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 61;
        camera.nearClipPlane = .05f;
        camera.farClipPlane = 400;
        try
        {
            Frame(camera, variant, "01-entry", new Vector3(0,1.65f,.85f), new Vector3(0,.85f,4.3f));
            Frame(camera, variant, "02-workshop", new Vector3(-1.20f,9.77f,5.0f), new Vector3(.15f,9.70f,11.8f));
            Frame(camera, variant, "03-gate-01", new Vector3(-1.37f,8.83f,13.6f), new Vector3(-.88f,7.34f,24f));
            Frame(camera, variant, "04-gate-02", new Vector3(1.39f,6.04f,33.65f), new Vector3(.46f,4.66f,43f));
            Frame(camera, variant, "05-gate-03", new Vector3(-1.41f,3.37f,53.65f), new Vector3(-.61f,1.83f,64f));
            Frame(camera, variant, "07-pickup-pad", new Vector3(1.55f,9.58f,8.32f), new Vector3(0,9.08f,5.6f));
            Frame(camera, variant, "06-finish", new Vector3(-1.37f,2.25f,62), new Vector3(0,1.28f,69));
        }
        finally { Object.DestroyImmediate(cameraObject); }
    }

    private static void Frame(Camera camera, string variant, string file, Vector3 eye, Vector3 target)
    {
        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target-eye));
        var render = new RenderTexture(1440,810,24,RenderTextureFormat.ARGB32) { antiAliasing=4 };
        var image = new Texture2D(1440,810,TextureFormat.RGB24,false);
        var previous = RenderTexture.active;
        try
        {
            camera.targetTexture=render;
            camera.Render();
            RenderTexture.active=render;
            image.ReadPixels(new Rect(0,0,1440,810),0,0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Output,variant+"-"+file+".png"),image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;
            camera.targetTexture=null;
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(render);
        }
    }

    private static void Require(bool valid, string reason)
    {
        if (!valid) throw new InvalidOperationException(reason);
    }
}

