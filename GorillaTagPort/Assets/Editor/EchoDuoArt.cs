using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Echo's two-player presentation. Interaction objects are supplied by EchoDuoRelease.</summary>
public static class EchoDuoArt
{
    private const string Folder = "Assets/Port/EchoEscape";
    public const int MaxLines = 3;
    public const int MaxColumns = 36;

    public static void Apply(Transform content)
    {
        var cave = content.Find("EchoCrystalCavern");
        var prior = content.Find("EchoDuoPresentation");
        if (prior != null) UnityEngine.Object.DestroyImmediate(prior.gameObject);
        var presentation = new GameObject("EchoDuoPresentation").transform;
        presentation.SetParent(content, false);
        var backing = Material("DuoBoard", new Color32(18, 18, 34, 255));
        var callerColor = Material("DuoCallerCyan", new Color32(63, 225, 237, 255));
        var runnerColor = Material("DuoRunnerAmber", new Color32(255, 184, 73, 255));

        UpdateText(cave.Find("EntryTitle"), "ECHO / TWO TO ESCAPE");
        UpdateText(content.Find("EntryInstruction"), "PULSES ATTRACT THE HUNTER");
        foreach (string obsolete in new[] { "EchoEntryGuide", "EchoRecoveryGuide" })
        {
            var label = cave.Find(obsolete);
            if (label != null) UnityEngine.Object.DestroyImmediate(label.gameObject);
        }
        UpdateText(cave.Find("EchoExitGuide"), "TWO TO ESCAPE\nBOTH PLAYERS REACH THE CYAN PAD");
        UpdateText(content.Find("EchoStatus"), "WAITING FOR PARTNER\nTWO PLAYERS ARE REQUIRED");
        UpdateText(content.Find("HandPanelLabel"), "");
        cave.Find("EntryTitle").localPosition = new Vector3(0, 4.35f, 5.3f);
        content.Find("EntryInstruction").localPosition = new Vector3(0, 3.95f, 5.3f);
        content.Find("EchoStatus").localPosition = new Vector3(0, 3.05f, 5.3f);

        Panel(content.Find("EchoStatus"), "EchoStatusBacking", new Vector2(3.8f, .72f), backing);
        for (int slot = 1; slot <= 2; slot++)
        {
            var role = Require(content, "EchoRole" + slot);
            var label = role.GetComponent<TextMesh>();
            if (label == null) throw new InvalidOperationException(role.name + " needs TextMesh.");
            label.alignment = TextAlignment.Center;
            label.anchor = TextAnchor.MiddleCenter;
            label.characterSize = 1;
            label.lineSpacing = 1.12f;
            role.localPosition = new Vector3(slot == 1 ? -2.15f : 2.15f, 2.05f, 5.55f);
            role.localScale = Vector3.one * .024f;
            SetFont(label);
            Panel(role, "EchoRoleBacking", new Vector2(3.4f, .72f), backing);
        }

        for (int stage = 1; stage <= 3; stage++)
        {
            // The existing marker and collider define the actual interaction.
            var caller = Require(content, "EchoCaller_" + stage);
            caller.GetComponent<Renderer>().sharedMaterial = callerColor;
            caller.GetComponent<MeshFilter>().sharedMesh = CallerRing();
            var safety = Require(content, "EchoSwitch_" + stage);
            safety.GetComponent<Renderer>().sharedMaterial = runnerColor;
            if (stage > 1)
                Label(presentation, "EchoCallerSign_" + stage,
                    new Vector3(caller.localPosition.x, 2.7f, caller.localPosition.z + .75f),
                    "S" + stage + " / CALLER\nRIGHT HAND: PULSE IN CYAN\nPULSES ALSO ATTRACT THE HUNTER", callerColor, backing);
            Label(presentation, "EchoSwitchSign_" + stage,
                new Vector3(safety.localPosition.x, 2.25f, safety.localPosition.z + .35f),
                "S" + stage + " / RUNNER\nAMBER SAFETY SWITCH\nTOUCH WITH EITHER HAND", runnerColor, backing);
        }
        for (int slot = 1; slot <= 2; slot++)
        {
            var plate = Require(content, "EchoConsent_" + slot);
            plate.GetComponent<Renderer>().sharedMaterial = runnerColor;
            var label = Require(content, "EchoConsentLabel_" + slot);
            var text = label.GetComponent<TextMesh>();
            SetFont(text);
            text.alignment = TextAlignment.Center;
            text.anchor = TextAnchor.MiddleCenter;
            text.lineSpacing = 1.12f;
            string before = text.text;
            text.text = "SLOT 2\nTOUCH TO RESUME";
            var panelSize = plate.GetComponent<Renderer>().bounds.size;
            FitText(text, new Vector2(panelSize.x, panelSize.y));
            text.text = before;
        }
    }

    private static Transform Require(Transform content, string name) =>
        content.Find(name) ?? throw new InvalidOperationException("Echo duo art requires " + name);

    private static void UpdateText(Transform target, string message)
    {
        if (target == null) throw new InvalidOperationException("Missing Echo art label.");
        var text = target.GetComponent<TextMesh>();
        text.text = message;
        text.alignment = TextAlignment.Center;
        SetFont(text);
        if (target.childCount > 0)
        {
            var backing = target.GetChild(0).GetComponent<Renderer>();
            if (backing != null)
                FitText(text, new Vector2(backing.bounds.size.x, backing.bounds.size.y));
        }
    }

    private static void SetFont(TextMesh text)
    {
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 48;
        text.font.RequestCharactersInTexture(new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray()), 48);
        const string path = Folder + "/EchoDuoDepthText.mat";
        var shader = Shader.Find("GUI/Depth Text Shader");
        if (shader == null) throw new InvalidOperationException("SDK depth text shader is missing.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader) { name = "EchoDuoDepthText" };
            AssetDatabase.CreateAsset(material, path);
        }
        material.mainTexture = text.font.material.mainTexture;
        text.GetComponent<Renderer>().sharedMaterial = material;
        EditorUtility.SetDirty(material);
    }

    private static void Label(Transform parent, string name, Vector3 position, string message,
        Material accent, Material backing)
    {
        PortBuildCommon.Text(parent, name, message, position, .023f);
        var target = parent.Find(name);
        var text = target.GetComponent<TextMesh>();
        text.lineSpacing = 1.12f;
        UpdateText(target, message);
        Panel(target, name + "Backing", new Vector2(2.4f, .85f), backing);
        var trim = PortBuildCommon.Cube(target, name + "Trim", new Vector3(0, -.45f, .05f) / .023f,
            new Vector3(2.4f, .045f, .04f) / .023f, accent);
        UnityEngine.Object.DestroyImmediate(trim.GetComponent<Collider>());
    }

    private static void Panel(Transform label, string name, Vector2 dimensions, Material material)
    {
        var old = label.Find(name);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        float scale = label.localScale.x;
        if (scale <= 0) throw new InvalidOperationException("Echo label requires positive scale.");
        var panel = PortBuildCommon.Cube(label, name, new Vector3(0, 0, .055f) / scale,
            new Vector3(dimensions.x, dimensions.y, .04f) / scale, material);
        UnityEngine.Object.DestroyImmediate(panel.GetComponent<Collider>());
        var text = label.GetComponent<TextMesh>();
        string original = text.text;
        if (label.name == "EchoStatus" || label.name == "EchoRole1" || label.name == "EchoRole2")
        {
            string widest = new string('W', MaxColumns);
            text.text = widest + "\n" + widest + "\n" + widest;
        }
        FitText(text, dimensions);
        text.text = original;
    }

    private static void FitText(TextMesh text, Vector2 dimensions)
    {
        var bounds = text.GetComponent<Renderer>().bounds;
        float padding = Mathf.Min(.11f, dimensions.y * .12f);
        float fit = Mathf.Min(1, (dimensions.x - 2 * padding) / Mathf.Max(.001f, bounds.size.x),
            (dimensions.y - 2 * padding) / Mathf.Max(.001f, bounds.size.y));
        text.characterSize *= fit;
    }

    private static Material Material(string name, Color color)
    {
        string path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("GorillaTag/UberShader")) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Mesh CallerRing()
    {
        const string path = Folder + "/DuoCallerRing.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        const int count = 48;
        var points = new Vector3[count * 2];
        var indices = new int[count * 6];
        // Builder scales X/Z by 3.5. The outer edge marks the exact 2m body radius.
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2 / count;
            var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            points[i * 2] = direction * (2 / 3.5f);
            points[i * 2 + 1] = direction * (1.86f / 3.5f);
            int next = (i + 1) % count * 2;
            int offset = i * 6;
            indices[offset] = i * 2;
            indices[offset + 1] = i * 2 + 1;
            indices[offset + 2] = next;
            indices[offset + 3] = next;
            indices[offset + 4] = i * 2 + 1;
            indices[offset + 5] = next + 1;
        }
        var mesh = new Mesh { name = "EchoDuoCallerRing", vertices = points, triangles = indices };
        mesh.RecalculateNormals();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
}
