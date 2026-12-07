// Copy into Assets/Editor in the dedicated TowerArtVerify project.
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

public static class TowerSoloArtVerify
{
    private static string Output => Path.Combine(Path.GetDirectoryName(Application.dataPath), "TowerSoloArtEvidence");
    private static readonly string[] Samples =
    {
        "TOWER 1 / 3\nFOLLOW GREEN ARROWS\nENTER START PAD",
        "TOWER 2 / 3\nHEIGHT 16m / BEST 18m\nREACH THE GREEN SUMMIT",
        "FELL - TRY AGAIN\nRETURNED TO START\nFOLLOW GREEN ARROWS",
        "HAND TRACKING LOST\nCHECK YOUR CONTROLLERS\nRESUME WHEN HANDS RETURN",
        "MAP OBJECT MISSING\nREJOIN THIS MAP\nREPORT THIS MESSAGE",
        "TOWER 1 CLEAR\nTOUCH THE GREEN PANEL\nNEXT TOWER",
        "ALL 3 TOWERS CLEAR\nTOUCH THE GREEN PANEL\nPLAY AGAIN"
    };

    public static void ContractPreview()
    {
        Guard();
        Directory.CreateDirectory(Output);
        TowerPortBuilder.Build();
        Transform content = GameObject.Find("TowerPortContent").transform;
        // Match the code owner's solo contract in this preview fixture.
        PortBuildCommon.HandPanel(content, new Vector3(24, 19.9f, 6.8f), "_L3", "TOUCH TO\nPLAY AGAIN");
        for (int stage = 1; stage <= 3; stage++)
        {
            string suffix = stage == 1 ? "" : "_L" + stage;
            content.Find("TowerStatus" + suffix).GetComponent<TextMesh>().text = Samples[0];
            content.Find("HandPanelLabel_L" + stage).GetComponent<TextMesh>().text =
                stage == 3 ? "TOUCH TO\nPLAY AGAIN" : "TOUCH FOR\nNEXT TOWER";
        }
        CheckAndCapture(content, "Code-owner solo contract preview fixture");
    }

    public static void ReviewPreparedSoloScene()
    {
        Guard();
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene(TowerClimbArt.ScenePath);
        Transform content = GameObject.Find("TowerPortContent").transform;
        for (int stage = 1; stage <= 3; stage++)
            Require(content.Find("HandPanel_L" + stage) != null, "Prepare the solo release scene with all three panels.");
        CheckAndCapture(content, "Prepared code-owner solo release scene");
    }

    private static void Guard()
    {
        Require(Application.unityVersion == "6000.1.9f1" && Application.isBatchMode &&
                new DirectoryInfo(Path.GetDirectoryName(Application.dataPath)).Name == "TowerArtVerify",
            "Run in the dedicated TowerArtVerify project using Unity 6000.1.9f1 batchmode.");
    }

    private static string[] MarkerSignature(Transform content) =>
        content.GetComponentsInChildren<Transform>(true)
            .Where(t => t.name == "PortOrigin" || t.name.StartsWith("HandPanel_L", StringComparison.Ordinal))
            .Select(t => $"{t.name}|{t.localPosition:F5}|{t.localRotation:F5}|{t.localScale:F5}")
            .OrderBy(value => value, StringComparer.Ordinal).ToArray();

    private static string[] ColliderSignature(Transform content) =>
        content.GetComponentsInChildren<Collider>(true).Select(c =>
            $"{c.name}|{c.transform.localPosition:F5}|{c.transform.localRotation:F5}|{c.transform.localScale:F5}|{c.enabled}|{c.isTrigger}")
            .OrderBy(value => value, StringComparer.Ordinal).ToArray();

    private static void CheckAndCapture(Transform content, string source)
    {
        string[] markers = MarkerSignature(content);
        string[] colliders = ColliderSignature(content);
        TowerClimbArt.ApplySoloGuidance(content);
        TowerClimbArt.ApplySoloGuidance(content);
        Require(markers.SequenceEqual(MarkerSignature(content)), "Guidance changed an interaction marker.");
        Require(colliders.SequenceEqual(ColliderSignature(content)), "Guidance changed gameplay collision.");
        Require(content.Cast<Transform>().Count(t => t.name == "TowerSoloGuidance") == 1, "Guidance rebuild duplicated its root.");

        int sampleChecks = 0;
        for (int stage = 1; stage <= 3; stage++)
        {
            string suffix = stage == 1 ? "" : "_L" + stage;
            foreach (string name in new[] { "TowerStatus" + suffix, "TowerSummitStatus_L" + stage })
            {
                TextMesh label = content.Find(name).GetComponent<TextMesh>();
                Require(label.font != null && label.fontStyle == FontStyle.Normal, "Default font unavailable.");
                Require(Vector3.Angle(label.transform.forward, content.forward) < .01f, "Text faces away from -Z viewers.");
                Require(label.transform.localScale.x > 0 && label.transform.localScale.y > 0 && label.transform.localScale.z > 0,
                    "Text uses a reflected scale.");
                string saved = label.text;
                foreach (string sample in Samples.Concat(new[] { string.Join("\n", Enumerable.Repeat(new string('W', 36), 3)) }))
                {
                    Require(sample.Split('\n').Length <= 3 && sample.Split('\n').All(line => line.Length <= 36),
                        "Sample exceeds the code-owner text contract.");
                    Require(sample.All(character => character == '\n' || character >= 32 && character <= 126), "Non-ASCII sample.");
                    label.text = sample;
                    Require(label.GetComponent<MeshRenderer>().bounds.size.x <= 2.72f &&
                            label.GetComponent<MeshRenderer>().bounds.size.y <= .76f, "Status text exceeds its board.");
                    sampleChecks++;
                }
                label.text = saved;
            }
        }
        foreach (TextMesh label in content.Find("TowerSoloGuidance").GetComponentsInChildren<TextMesh>())
            Require(label.GetComponent<MeshRenderer>().bounds.size.x <= 2.40f, "Tutorial text is clipped.");

        for (int stage = 1; stage <= 3; stage++)
        {
            float x = 12 * (stage - 1);
            float top = 13.5f + 2.6f * (stage - 1);
            TextMesh panel = content.Find("HandPanelLabel_L" + stage).GetComponent<TextMesh>();
            Require(panel.GetComponent<MeshRenderer>().bounds.size.x <= .59f &&
                    panel.GetComponent<MeshRenderer>().bounds.size.y <= .40f, "Touch label exceeds its actual green panel.");
            content.Find("TowerSummitStatus_L" + stage).GetComponent<TextMesh>().text = stage == 3 ? Samples[6] : Samples[5];
            Capture(content, $"summit-L{stage}", new Vector3(x - .45f, top + 1.60f, 5.0f),
                new Vector3(x, top + 1.50f, 7.5f), 68);
        }
        Capture(content, "entry-eye", new Vector3(0, 1.6f, 1.0f), new Vector3(0, 1.32f, 4.3f), 72);
        Capture(content, "start-pad-eye", new Vector3(0, 1.6f, 3.20f), new Vector3(1.5f, 1.42f, 4.05f), 74);
        content.Find("TowerStatus").GetComponent<TextMesh>().text = Samples[3];
        Capture(content, "tracking-feedback-eye", new Vector3(.4f, 1.6f, 2.7f), new Vector3(1.9f, 1.39f, 3.87f), 68);
        string result = source + "\nUnity " + Application.unityVersion +
            $"\n{sampleChecks} status sample bounds checks passed; tutorials and three panel labels fit." +
            "\nASCII/default font, positive scale, -Z text fronts checked." +
            "\nGuidance applied twice; interaction markers and collision signatures identical.\n";
        File.WriteAllText(Path.Combine(Output, "review.txt"), result);
        Debug.Log("[Tower Solo Art] " + result);
    }

    private static void Capture(Transform content, string name, Vector3 eye, Vector3 targetPoint, float fov)
    {
        var cameraObject = new GameObject("Tower solo art camera", typeof(Camera));
        Camera camera = cameraObject.GetComponent<Camera>();
        var target = new RenderTexture(1440, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1440, 900, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            camera.enabled = false;
            camera.transform.position = content.TransformPoint(eye);
            camera.transform.LookAt(content.TransformPoint(targetPoint), content.up);
            camera.fieldOfView = fov;
            camera.nearClipPlane = .04f;
            camera.farClipPlane = 180;
            camera.allowHDR = false;
            camera.GetUniversalAdditionalCameraData().allowXRRendering = false;
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            for (int i = 0; i < 3; i++) RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }
    }

    private static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidOperationException(reason);
    }
}
