// Run only inside the isolated Plunger art review project.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlungerArtReview
{
    private static string Output => Path.Combine(Path.GetDirectoryName(Application.dataPath), "ArtReview");
    private static readonly List<string> Evidence = new();

    public static void Run()
    {
        Directory.CreateDirectory(Output);
        PlungerCoopRelease.BuildScene();
        var content = GameObject.Find("PlungerPortContent").transform;
        Require(content.Find("CoopHoldPad") != null, "Cooperative builder did not create safety pad.");
        Evidence.Add("Using actual PlungerCoopRelease.BuildScene interaction nodes.");
        string before = InteractionSnapshot(content);
        PlungerLaunchArt.Apply(content);
        PlungerCoopArt.Apply(content);
        string first = HierarchySnapshot(content);
        PlungerLaunchArt.Apply(content);
        PlungerCoopArt.Apply(content);
        Require(first == HierarchySnapshot(content), "Apply duplicates art nodes.");
        Require(before == InteractionSnapshot(content), "Apply changed an interaction transform or collider.");
        foreach (var node in content.GetComponentsInChildren<Transform>(true))
            Require(node.localScale.x > 0 && node.localScale.y > 0 && node.localScale.z > 0,
                $"Non-positive scale {node.name}");
        foreach (var text in content.GetComponentsInChildren<TextMesh>(true))
        {
            Require(text.font != null, $"Missing explicit font {text.name}");
            Require(text.GetComponent<Renderer>().sharedMaterial.shader.name == "GUI/Depth Text Shader",
                $"Text must depth-test against background plates {text.name}");
            Require(text.text.All(c => c == '\n' || c >= 32 && c <= 126), $"Non-ASCII text {text.name}");
            Require(text.text.Where(c => c != '\n').All(c => text.font.HasCharacter(c)), $"Missing glyph {text.name}");
        }
        VerifyBoard(content.Find("PlungerLaunchArt/RightHandTutorial"), 3.05f, 1.45f);
        VerifyBoard(content.Find("PlungerLaunchArt/GoalTutorial"), 3.05f, 1.45f);
        VerifyBoard(content.Find("PlungerLaunchArt/RecoveryTutorial"), 3.05f, 1.45f);
        var status = content.Find("PlungerStatus").GetComponent<TextMesh>();
        string initial = status.text;
        string stress = new string('W', 36);
        status.text = $"{stress}\n{stress}\n{stress}";
        var stateBounds = status.GetComponent<Renderer>().bounds;
        Require(stateBounds.size.x < 3.05f && stateBounds.min.y > 2.0f && stateBounds.max.y < 2.8f,
            $"36-column state text exceeds backing {stateBounds}");
        Evidence.Add($"3 x 36 W contract bounds {stateBounds}");
        var hudBacking = content.Find("PlungerCoopArt/CoopStatusBacking").GetComponent<Renderer>().bounds;
        Require(hudBacking.min.y > 1.67f, "Forward HUD covers the eye-height socket aim line.");
        Evidence.Add($"HUD lower edge {hudBacking.min.y:F3}m clears the 1.67m eye-height aim line.");
        status.text = initial;
        EditorSceneManager.SaveScene(content.gameObject.scene);
        foreach (int slot in new[] { 1, 2 })
        {
            content.Find("CoopPanel" + slot).GetComponent<Renderer>().enabled = false;
            content.Find("CoopPanelLabel" + slot).GetComponent<Renderer>().enabled = false;
        }
        Capture("01-entry", new Vector3(0, 1.67f, .3f), new Vector3(0, 1.8f, 7), 75);
        Capture("02-hold-role", new Vector3(-.2f, 1.67f, 3.0f), new Vector3(-4.25f, 1.72f, 6.4f), 64);
        Capture("03-launch-role", new Vector3(.2f, 1.67f, 3.0f), new Vector3(4.25f, 1.72f, 6.4f), 64);
        Capture("04-recovery-tutorial", new Vector3(0, 1.67f, .3f), new Vector3(4.25f, 1.72f, 1.2f), 64);
        Capture("05-sockets", new Vector3(-.45f, 1.67f, 9.29f), new Vector3(-1.50f, 1.93f, 13.5f), 62);
        Capture("06-hold-pad-and-dock", new Vector3(0, 1.67f, 5.0f), new Vector3(.6f, 1.3f, 13), 62);
        status.text = "HOLD ROLE | STAGE 1/3\nKEEP RIGHT HAND ON BLUE PAD\nPARTNER MUST REACH GREEN DOCK";
        Capture("07-holder-status", new Vector3(0, 1.67f, 5), new Vector3(0, 2.15f, 7.5f), 75);
        status.text = "LAUNCH ROLE | STAGE 1/3\nPARTNER IS HOLDING THE PAD\nFLICK THEN PULL BACK 27 CM";
        Capture("08-launcher-status", new Vector3(0, 1.67f, 5), new Vector3(0, 2.15f, 7.5f), 75);
        status.text = "PARTNER MISSING\nWAIT AT SHARED CHECKPOINT\nBOTH SWIPE PANELS TO RESUME";
        Capture("09-partner-missing", new Vector3(0, 1.67f, 5), new Vector3(0, 2.15f, 7.5f), 75);
        status.text = initial;
        VerifyPanel(content);
        Evidence.Add("Interaction names, transforms, collider count and serialized collider data preserved.");
        Evidence.Add("Idempotent Apply, explicit built-in font, depth-tested font material, ASCII glyphs, positive scale passed.");
        Evidence.Add("Captures are Unity editor camera renders at eye height 1.67m. Runtime messages were supplied for visual QA.");
        File.WriteAllLines(Path.Combine(Output, "checks.txt"), Evidence);
        Debug.Log("[PlungerArtReview] " + string.Join("\n", Evidence));
    }

    private static void VerifyBoard(Transform board, float width, float height)
    {
        foreach (var text in board.GetComponentsInChildren<TextMesh>())
        {
            var bounds = text.GetComponent<Renderer>().bounds;
            foreach (float x in new[] { bounds.min.x, bounds.max.x })
                foreach (float y in new[] { bounds.min.y, bounds.max.y })
                    foreach (float z in new[] { bounds.min.z, bounds.max.z })
                    {
                        var local = board.InverseTransformPoint(new Vector3(x, y, z));
                        Require(Mathf.Abs(local.x) < width / 2 && Mathf.Abs(local.y) < height / 2,
                            $"Tutorial text exceeds backing {board.name}/{text.name}: {local}");
                    }
            Require(Vector3.Dot(-text.transform.forward, -board.position.WithY(0)) > 0,
                $"Wall text faces away from the tunnel {board.name}");
        }
    }

    private static void VerifyPanel(Transform content)
    {
        var plate = content.Find("CoopPanel1");
        var label = content.Find("CoopPanelLabel1").GetComponent<TextMesh>();
        Vector3 platePosition = plate.position;
        Vector3 labelPosition = label.transform.position;
        string original = label.text;
        try
        {
            plate.GetComponent<Renderer>().enabled = true;
            label.GetComponent<Renderer>().enabled = true;
            plate.position = new Vector3(0, 1.35f, 6);
            label.transform.position = plate.position + new Vector3(0, 0, -.09f);
            foreach (string text in new[] { "P1 SWIPE\nTO RESUME", "P1 SWIPE\nTO RESTART" })
            {
                label.text = text;
                var bounds = label.GetComponent<Renderer>().bounds;
                Require(bounds.size.x < .61f && bounds.size.y < .43f, $"Panel clipping {text}: {bounds}");
                Require(label.transform.localScale.x > 0 && label.transform.forward.z > .99f,
                    "Panel text should face the player approaching from -Z with positive scale.");
                Evidence.Add($"Panel {text.Replace('\n', '/')} bounds {bounds.size}");
                Capture(text.Contains("RESUME") ? "10-recovery-panel" : "11-restart-panel",
                    new Vector3(0, 1.67f, 5.12f), new Vector3(0, 1.35f, 6), 68);
            }
        }
        finally
        {
            plate.GetComponent<Renderer>().enabled = false;
            label.GetComponent<Renderer>().enabled = false;
            plate.position = platePosition;
            label.transform.position = labelPosition;
            label.text = original;
        }
    }

    private static string HierarchySnapshot(Transform content) =>
        string.Join("\n", content.GetComponentsInChildren<Transform>(true).Select(t => t.name));

    private static string InteractionSnapshot(Transform content)
    {
        string[] names = { "Anchor_0", "Anchor_1", "Anchor_2", "Anchor_3", "Anchor_4",
            "PortOrigin", "AimMarker", "HandPanel", "HandPanelLabel", "GoalPad", "Entry", "CourseFloor",
            "CoopHoldPad", "CoopDock", "CoopSocketCue", "CoopPanel1", "CoopPanel2" };
        var values = names.Where(n => n != "HandPanelLabel").Select(name =>
        {
            var t = content.Find(name);
            Require(t != null, $"Missing interaction {name}");
            return $"{name}: {t.localPosition} {t.localRotation} {t.localScale}";
        });
        var colliders = content.GetComponentsInChildren<Collider>(true)
            .Select(c => $"{c.name}: {EditorJsonUtility.ToJson(c)}").OrderBy(line => line);
        return string.Join("\n", values.Concat(colliders));
    }

    private static void Capture(string name, Vector3 eye, Vector3 target, float fov)
    {
        var holder = new GameObject("Temporary Plunger review camera");
        var camera = holder.AddComponent<Camera>();
        camera.enabled = false;
        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.095f, .12f, .167f);
        camera.nearClipPlane = .05f;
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
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), pixels.EncodeToPNG());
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
        if (!success) throw new InvalidOperationException(message);
    }

    private static Vector3 WithY(this Vector3 point, float y) => new Vector3(point.x, y, point.z);
}
