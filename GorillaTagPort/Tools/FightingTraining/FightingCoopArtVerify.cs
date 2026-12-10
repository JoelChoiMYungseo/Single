using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class FightingCoopArtVerify
{
    public static void InspectRelease()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/FightingPort.unity");
        var content = GameObject.Find("FightingPortContent").transform;
        var guide = content.Find("FightingCoopGuide");
        Require(guide != null && content.Find("FightingSoloGuide") == null, "Expected cooperative release guide");
        Require(guide.GetComponentsInChildren<Collider>(true).Length == 0, "Guide introduced a collider");
        Require(content.Find("Opponent").localPosition == new Vector3(0, 1, 10), "Dummy contract differs");
        Require(content.Find("Opponent").GetComponentsInChildren<Collider>(true).Length == 0, "Dummy collision differs");
        foreach (var text in content.GetComponentsInChildren<TextMesh>(true))
        {
            Require(text.font != null && text.font.name == "LegacyRuntime", "Unexpected font: " + text.name);
            Require(text.GetComponent<Renderer>().sharedMaterial.shader.name == "GUI/Depth Text Shader", "Text must respect depth: " + text.name);
            Require(text.transform.lossyScale.x > 0 && text.transform.lossyScale.y > 0 && text.transform.lossyScale.z > 0, "Negative text scale");
            Require(text.name.EndsWith("StartLabel") || Vector3.Dot(text.transform.forward, Vector3.forward) > .99f, "Wrong text direction");
            foreach (char character in text.text.Where(c => c != '\n'))
                Require(character < 128 && text.font.HasCharacter(character), "Unsupported release glyph");
            CheckWidth(text, text.name == "HandPanelLabel" ? 12 : 36);
        }
        var status = content.Find("FightingStatus").GetComponent<TextMesh>();
        var entry = content.Find("EntryInstruction").GetComponent<TextMesh>();
        Require(status.text.Contains("TWO PLAYERS") && entry.text.Contains("TOGETHER"), "Cooperative entry wording differs");
        Require(!content.Find("HandPanel").GetComponent<Renderer>().enabled &&
            !content.Find("HandPanelLabel").GetComponent<Renderer>().enabled, "Result panel should start hidden");
        Capture("release-entry", new Vector3(0, 1.62f, .75f), new Vector3(0, 1.72f, 7));
        Capture("release-player-a", new Vector3(-.9f, 1.62f, 8.7f), new Vector3(0, 2.05f, 10.8f));
        Capture("release-player-b", new Vector3(.9f, 1.62f, 8.7f), new Vector3(0, 2.05f, 10.8f));
        Capture("release-start-rings", new Vector3(0, 1.62f, 6.7f), new Vector3(0, .03f, 8.7f));
        Debug.Log("[FightingCoopArt] RELEASE PASS actual saved builder scene, cooperative entry, default font, glyphs, direction, positive scale, width, collider-free guides, dummy contract, hidden result panel.");
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/FightingPort.unity");
        var content = GameObject.Find("FightingPortContent").transform;
        string[] interactionNames = { "PortOrigin", "Opponent", "HandPanel", "HandPanelLabel", "FightingStatus", "EntryInstruction", "EntryArrows", "Entry", "ArenaFloor" };
        var originalTransforms = content.GetComponentsInChildren<Transform>(true).Where(t => interactionNames.Contains(t.name))
            .Select(t => (transform: t, matrix: t.localToWorldMatrix)).ToArray();
        var colliders = content.GetComponentsInChildren<Collider>(true).Select(c => c.GetInstanceID()).OrderBy(id => id).ToArray();
        FightingTrainingCoopArt.Apply(content);
        foreach (var item in originalTransforms)
            Require(item.transform.localToWorldMatrix == item.matrix, "Interaction transform moved: " + item.transform.name);
        Require(colliders.SequenceEqual(content.GetComponentsInChildren<Collider>(true).Select(c => c.GetInstanceID()).OrderBy(id => id)), "Collider set changed");
        FightingTrainingCoopArt.Apply(content);
        Require(content.Cast<Transform>().Count(t => t.name == "FightingCoopGuide") == 1, "Duplicate guide root");

        var status = content.Find("FightingStatus").GetComponent<TextMesh>();
        var entry = content.Find("EntryInstruction").GetComponent<TextMesh>();
        var panel = content.Find("HandPanelLabel").GetComponent<TextMesh>();
        foreach (var text in content.GetComponentsInChildren<TextMesh>(true))
        {
            Require(text.GetComponent<Renderer>().sharedMaterial.shader.name == "GUI/Depth Text Shader", "Text must respect depth: " + text.name);
            Require(text.transform.lossyScale.x > 0 && text.transform.lossyScale.y > 0 && text.transform.lossyScale.z > 0, "Negative text scale");
            Require(text.name.EndsWith("StartLabel") || Vector3.Dot(text.transform.forward, Vector3.forward) > .99f, "Text facing wrong way: " + text.name);
            foreach (char character in text.text.Where(c => c != '\n'))
                Require(character < 128 && text.font.HasCharacter(character), "Unsupported font character");
        }
        status.text = "TEAM HP 4 | STAGE 1/3 0/3\nYOU: BLOCK HIGH WITH BOTH HANDS\nBOTH HANDS IN FRONT; FACE DUMMY";
        entry.text = "TWO PLAYERS - ONE TEAM\nENTER TOGETHER\nWAIT HERE FOR YOUR PARTNER";
        foreach (var text in new[] { status, entry }) CheckWidth(text, 36);
        Capture("01-entry", new Vector3(0, 1.55f, 1.25f), new Vector3(0, 1.25f, 8));
        Capture("02-punch-guide", new Vector3(-1.4f, 1.55f, 7.3f), new Vector3(-2.8f, 1.65f, 10.1f));
        Capture("03-block-guide", new Vector3(1.4f, 1.55f, 7.3f), new Vector3(2.8f, 1.65f, 10.1f));
        Capture("04-status", new Vector3(-.9f, 1.55f, 8.7f), new Vector3(0, 3.45f, 13.3f));
        Capture("08-player-a", new Vector3(-.9f, 1.55f, 8.7f), new Vector3(0, 2.0f, 10.8f));
        status.text = "TEAM HP 4 | STAGE 1/3 0/3\nPARTNER BLOCKS; GET READY TO PUNCH\nWAIT FOR GOLD WEAKPOINT TO OPEN";
        Capture("09-player-b", new Vector3(.9f, 1.55f, 8.7f), new Vector3(0, 2.0f, 10.8f));
        status.text = "WAITING FOR YOUR PARTNER\nPARTNER: ENTER THE GREEN AREA\nPRACTICE ONLY - NO TEAM CLEAR";
        Capture("10-partner-wait", new Vector3(-.9f, 1.55f, 8.7f), new Vector3(0, 3.45f, 13.3f));
        status.text = "SHARED CHECKPOINT 2/3\nBOTH SWIPE YOUR READY PLATE\nTHEN SWAP BLOCK / COUNTER ROLES";
        Capture("11-checkpoint", new Vector3(-.9f, 1.55f, 8.7f), new Vector3(0, 3.45f, 13.3f));
        var plate = content.Find("HandPanel");
        plate.GetComponent<Renderer>().enabled = true;
        panel.GetComponent<Renderer>().enabled = true;
        plate.position = new Vector3(0, 1.4f, 9.2f);
        panel.transform.position = plate.position + new Vector3(0, 0, -.09f);
        panel.text = "SWIPE TO\nREADY";
        CheckWidth(panel, 11);
        Capture("05-next-round", new Vector3(0, 1.6f, 8.35f), plate.position);
        panel.text = "SWIPE TO\nRETRY";
        Capture("06-retry", new Vector3(0, 1.6f, 8.35f), plate.position);
        // Width stress uses the widest ASCII glyph, independent of the current dynamic wording.
        status.text = new string('W', 36) + "\n" + new string('W', 36) + "\n" + new string('W', 36);
        Capture("07-status-max-width", new Vector3(-.9f, 1.55f, 8.7f), new Vector3(0, 3.45f, 13.3f));
        AssetDatabase.SaveAssets();
        Debug.Log("[FightingCoopArt] PASS transforms/colliders preserved, repeated Apply, ASCII glyphs, positive scales, front direction, 3x36 status/entry and result plate width.");
    }

    private static void CheckWidth(TextMesh text, int columns)
    {
        Require(text.text.Split('\n').Length <= 3 && text.text.Split('\n').All(line => line.Length <= columns), "Text contract exceeded");
        var background = text.transform.Find("FightingCoopTextBacking");
        if (background != null)
        {
            var box = background.GetComponent<Renderer>().bounds;
            var words = text.GetComponent<Renderer>().bounds;
            Require(words.min.x >= box.min.x && words.max.x <= box.max.x && words.min.y >= box.min.y && words.max.y <= box.max.y, "Text exceeds background: " + text.name);
        }
    }

    private static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private static void Capture(string name, Vector3 eye, Vector3 look)
    {
        string output = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "ArtCaptures");
        Directory.CreateDirectory(output);
        var door = GameObject.Find("VirtualStump_Room");
        bool doorActive = door != null && door.activeSelf;
        if (doorActive) door.SetActive(false);
        var camera = new GameObject("FightingArtCapture", typeof(Camera)).GetComponent<Camera>();
        var target = RenderTexture.GetTemporary(1440, 900, 24);
        var image = new Texture2D(1440, 900, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.04f, .03f, .06f);
            camera.fieldOfView = 66;
            camera.nearClipPlane = .025f;
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1440, 900), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(image);
            if (doorActive) door.SetActive(true);
        }
    }
}
