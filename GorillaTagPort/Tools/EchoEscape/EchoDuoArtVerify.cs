// Copy to Assets/Editor only in .codex/EchoArtVerify.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EchoDuoArtVerify
{
    private static Transform Content => GameObject.Find("EchoPortContent").transform;
    private static string Output => Path.Combine(Path.GetDirectoryName(Application.dataPath), "DuoEvidence");
    private const string WorstLine = "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW";

    public static void Run()
    {
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene("Assets/Scenes/EchoPort.unity");
        var content = Content;
        EchoEscapeArt.Apply(content);
        EchoDuoRelease.BuildInteractions(content);
        var objects = content.GetComponentsInChildren<Transform>(true)
            .Where(t => t.name.StartsWith("EchoCaller_") || t.name.StartsWith("EchoSwitch_") ||
                        t.name.StartsWith("EchoConsent_"))
            .ToDictionary(t => t.name, t => (t.localPosition, t.localRotation, t.localScale,
                colliders: t.GetComponents<Collider>().Select(c => c.enabled).ToArray()));
        Check(objects.Count == 8, "three caller, three safety, two consent anchors from code builder");
        EchoDuoArt.Apply(content);
        foreach (var entry in objects)
        {
            var target = content.Find(entry.Key);
            Check(target.localPosition == entry.Value.localPosition &&
                  target.localRotation == entry.Value.localRotation && target.localScale == entry.Value.localScale &&
                  target.GetComponents<Collider>().Select(c => c.enabled).SequenceEqual(entry.Value.colliders),
                  entry.Key + " preserves interaction transform and colliders");
        }
        foreach (var text in content.GetComponentsInChildren<TextMesh>(true))
        {
            Check(text.font != null && text.font.name == "LegacyRuntime", text.name + " LegacyRuntime");
            Check(text.GetComponent<Renderer>().sharedMaterial.shader.name == "GUI/Depth Text Shader",
                  text.name + " SDK depth text material");
            Check(text.transform.lossyScale.x > 0 && text.transform.lossyScale.y > 0 &&
                  text.transform.lossyScale.z > 0, text.name + " positive scale");
            Check(Vector3.Dot(text.transform.forward, Vector3.forward) > .999f,
                  text.name + " front faces the +Z approach");
            Check(text.text.All(c => c == '\n' || (c >= 32 && c <= 126)), text.name + " ASCII");
        }
        foreach (string name in new[] { "EchoStatus", "EchoRole1", "EchoRole2" })
        {
            var label = content.Find(name).GetComponent<TextMesh>();
            var original = label.text;
            label.text = WorstLine + "\n" + WorstLine + "\n" + WorstLine;
            var textBounds = label.GetComponent<Renderer>().bounds;
            var background = label.transform.GetChild(label.transform.childCount - 1).GetComponent<Renderer>().bounds;
            Debug.Log($"[Echo Duo Art] {name} text={textBounds.size} background={background.size}");
            Check(textBounds.size.x <= background.size.x - .1f && textBounds.size.y <= background.size.y - .1f,
                name + " 3x36 worst-width fits");
            label.text = original;
        }
        var cavern = content.Find("EchoCrystalCavern");
        Check(cavern.GetComponentsInChildren<Collider>().Length == 0 &&
              content.Find("EchoDuoPresentation").GetComponentsInChildren<Collider>().Length == 0,
              "new presentation has no hand collision");
        for (int i = 0; i < 5; i++) content.Find("SoundCover_" + i).GetComponent<Renderer>().enabled = false;
        for (int i = 1; i <= 3; i++) content.Find("EchoSwitch_" + i).GetComponent<Renderer>().enabled = false;
        for (int i = 1; i <= 2; i++)
        {
            content.Find("EchoConsent_" + i).GetComponent<Renderer>().enabled = false;
            content.Find("EchoConsentLabel_" + i).GetComponent<Renderer>().enabled = false;
        }
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),
            "Assets/Port/EchoEscape/EchoDuoArtTrial.unity", true);
        AssetDatabase.SaveAssets();
        Capture("entry", new Vector3(0,1.62f,.75f), new Vector3(0,2,6));
        for (int stage = 1; stage <= 3; stage++)
        {
            ShowStage(stage);
            var caller = content.Find("EchoCaller_" + stage);
            var safety = content.Find("EchoSwitch_" + stage);
            safety.GetComponent<Renderer>().enabled = true;
            Capture("caller-" + stage, caller.position + new Vector3(-1,1.59f,-3.1f),
                caller.position + new Vector3(0,1.1f,.75f));
            Capture("switch-" + stage, safety.position + new Vector3(-Mathf.Sign(safety.position.x)*.5f,.47f,-2.4f),
                safety.position + new Vector3(0,.5f,.25f));
        }
        for (int slot = 1; slot <= 2; slot++)
        {
            var plate = content.Find("EchoConsent_" + slot);
            var label = content.Find("EchoConsentLabel_" + slot);
            plate.localPosition = new Vector3(slot == 1 ? -.9f : .9f, 1.3f, 20);
            label.localPosition = plate.localPosition + new Vector3(0,0,-.14f);
            plate.GetComponent<Renderer>().enabled = true;
            label.GetComponent<Renderer>().enabled = true;
            foreach (string action in new[] { "RESUME", "REPLAY" })
            {
                label.GetComponent<TextMesh>().text = "SLOT " + slot + "\nTOUCH TO " + action;
                var size = label.GetComponent<Renderer>().bounds.size;
                var plateSize = plate.GetComponent<Renderer>().bounds.size;
                Check(size.x < plateSize.x - .1f && size.y < plateSize.y - .1f,
                    "slot " + slot + " " + action + " label fits consent panel");
            }
            label.GetComponent<TextMesh>().text = "SLOT " + slot + "\nTOUCH TO RESUME";
        }
        Capture("consent", new Vector3(0,1.62f,18.4f), new Vector3(0,1.3f,20));
        for (int slot = 1; slot <= 2; slot++)
        {
            content.Find("EchoConsent_" + slot).GetComponent<Renderer>().enabled = false;
            content.Find("EchoConsentLabel_" + slot).GetComponent<Renderer>().enabled = false;
        }
        foreach (var state in new[] {
            ("waiting", "WAITING FOR PARTNER\nTWO PLAYERS ARE REQUIRED\nENTER TOGETHER WHEN READY"),
            ("handover", "STAGE 2 | QUIET\nCALLER: PULSE FROM THE CYAN RING\nRUNNER: TOUCH THE AMBER SWITCH"),
            ("recovery", "PARTNER LOST - PAUSED\nRESTORE PARTNER AND HAND TRACKING\nBOTH TOUCH YOUR RESUME PANELS")
        })
        {
            if (state.Item1 == "handover") ShowStage(2);
            content.Find("EchoStatus").GetComponent<TextMesh>().text = state.Item2;
            Capture(state.Item1, new Vector3(0,1.62f,2.1f), content.Find("EchoStatus").position);
        }
        ShowStage(2);
        for (int slot = 1; slot <= 2; slot++)
        {
            var role = content.Find("EchoRole" + slot);
            Capture("role-" + slot, new Vector3(role.position.x,1.62f,2.8f), role.position);
        }
        var testedRole = content.Find("EchoRole1");
        var testedEye = new Vector3(testedRole.position.x, 1.62f, 2.8f);
        var occluder = GameObject.CreatePrimitive(PrimitiveType.Cube);
        occluder.name = "Depth verification occluder";
        occluder.transform.position = (testedEye + testedRole.position) * .5f;
        occluder.transform.localScale = new Vector3(2.6f,.9f,.08f);
        occluder.GetComponent<Renderer>().sharedMaterial =
            testedRole.Find("EchoRoleBacking").GetComponent<Renderer>().sharedMaterial;
        Capture("depth-occluded", testedEye, testedRole.position);
        UnityEngine.Object.DestroyImmediate(occluder);
        Capture("exit", new Vector3(0,1.62f,44), new Vector3(0,1.6f,51));
        EditorSceneManager.OpenScene("Assets/Scenes/EchoPort.unity");
    }

    private static void ShowStage(int stage)
    {
        Content.Find("EchoStatus").GetComponent<TextMesh>().text = "STAGE " + stage + " | QUIET\n" +
            "CALLER: PULSE FROM THE CYAN RING\nRUNNER: TOUCH THE AMBER SWITCH";
        int caller = stage == 2 ? 2 : 1;
        for (int slot = 1; slot <= 2; slot++)
            Content.Find("EchoRole" + slot).GetComponent<TextMesh>().text = "SLOT " + slot + " | " +
                (slot == caller ? "CALLER\nSWING RIGHT HAND IN CYAN RING\nKEEP RUNNER IN PULSE WINDOW" :
                 "RUNNER\nASK FOR PULSE, THEN TOUCH SWITCH\nWAIT FOR YOUR CALLER");
    }

    private static void Check(bool result, string message)
    {
        if (!result) throw new InvalidOperationException("[Echo Duo Art] FAIL " + message);
        Debug.Log("[Echo Duo Art] PASS " + message);
    }

    private static void Capture(string name, Vector3 eye, Vector3 target)
    {
        var obj = new GameObject("EchoDuoArtCamera", typeof(Camera));
        var camera = obj.GetComponent<Camera>();
        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        camera.fieldOfView = 65;
        camera.nearClipPlane = .05f;
        camera.farClipPlane = 85;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.05f,.025f,.09f);
        var surface = new RenderTexture(1440,900,24) { antiAliasing=4 };
        var previous = RenderTexture.active;
        var texture = new Texture2D(1440,900,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture = surface;
            camera.Render();
            camera.Render();
            RenderTexture.active = surface;
            texture.ReadPixels(new Rect(0,0,1440,900),0,0);
            if (name == "depth-occluded")
                Check(texture.GetPixels(620,410,200,80).Count(c => c.r > .7f && c.g > .7f && c.b > .7f) == 0,
                    "opaque foreground hides text in central 200x80 pixels");
            File.WriteAllBytes(Path.Combine(Output,name+".png"),texture.EncodeToPNG());
            Debug.Log("[Echo Duo Art] CAPTURE " + name);
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(obj);
            UnityEngine.Object.DestroyImmediate(surface);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
