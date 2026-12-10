using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Fighting 1.5.0 cooperative presentation. Gameplay owns interaction transforms.</summary>
internal static class FightingTrainingCoopArt
{
    internal const string RootName = "FightingCoopGuide";
    internal const int TextColumns = 36;
    internal const int TextLines = 3;

    internal static void Apply(Transform content)
    {
        Remove(content, RootName);
        Remove(content, "FightingSoloGuide");
        var root = new GameObject(RootName).transform;
        root.SetParent(content, false);
        var dark = Material("CoopBoard", new Color(.035f, .025f, .06f));
        var guard = Material("CoopGuard", new Color(.20f, .91f, .82f));
        var counter = Material("CoopCounter", new Color(1f, .74f, .29f));
        var neutral = Material("CoopSlot", new Color(.67f, .62f, .90f));
        var white = new Color(1, .94f, .83f);

        Style(RequireText(content, "FightingStatus"), 4.8f, 1.12f, 36, white, dark);
        Style(RequireText(content, "EntryInstruction"), 3.15f, .76f, 36,
            new Color(.74f, 1f, .90f), dark);
        // HandPanel is already the gameplay-owned moving background.
        Style(RequireText(content, "HandPanelLabel"), .60f, .40f, 12, white, null);

        Board(root, "GuardInstructions", new Vector3(-2.8f, 1.65f, 10.1f),
            "DEFEND THE DUMMY ATTACK\nHIGH: BOTH HANDS UP FRONT\nMID: BOTH HANDS LOW FRONT", guard, dark);
        Board(root, "CounterInstructions", new Vector3(2.8f, 1.65f, 10.1f),
            "PARTNER OPENS THE WEAK SPOT\nPUNCH ONLY WHEN IT IS OPEN\nSWAP ROLES AFTER EACH HIT", counter, dark);
        Board(root, "TeamInstructions", new Vector3(-2.65f, 1.55f, 5.9f),
            "THREE COUNTERS = NEXT STAGE\nTHREE STAGES = TEAM CLEAR\nBOTH SWIPE TO READY OR RETRY", neutral, dark);
        Board(root, "PartnerInstructions", new Vector3(2.65f, 1.55f, 5.9f),
            "TWO PLAYERS - ONE TEAM\nWAIT HERE FOR YOUR PARTNER\nRESUME FROM YOUR CHECKPOINT", neutral, dark);

        // Slot markings identify starting positions. Combat roles alternate between the slots.
        Slot(root, -.9f, "A", neutral);
        Slot(root, .9f, "B", neutral);
    }

    private static void Slot(Transform root, float x, string letter, Material material)
    {
        var slot = new GameObject("Player" + letter + "StartMark", typeof(MeshFilter), typeof(MeshRenderer));
        slot.transform.SetParent(root, false);
        slot.transform.localPosition = new Vector3(x, .026f, 8.7f);
        slot.GetComponent<MeshFilter>().sharedMesh = SlotMesh();
        slot.GetComponent<MeshRenderer>().sharedMaterial = material;
        var label = NewText(slot.transform, "Player" + letter + "StartLabel", "PLAYER " + letter);
        label.transform.localPosition = new Vector3(0, .006f, -.52f);
        label.transform.localRotation = Quaternion.Euler(90, 0, 0);
        Style(label, .79f, .15f, 8, new Color(.80f, .76f, 1), null, 1);
    }

    private static Mesh SlotMesh()
    {
        const string path = "Assets/Port/FightingTraining/CoopStartRing.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool created = mesh == null;
        var vertices = new Vector3[64];
        var triangles = new int[192];
        for (int i = 0; i < 32; i++)
        {
            float angle = i * Mathf.PI * 2 / 32;
            var direction = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            vertices[i * 2] = direction * .40f;
            vertices[i * 2 + 1] = direction * .435f;
            int next = (i + 1) % 32 * 2;
            int index = i * 6;
            triangles[index] = i * 2;
            triangles[index + 1] = i * 2 + 1;
            triangles[index + 2] = next;
            triangles[index + 3] = next;
            triangles[index + 4] = i * 2 + 1;
            triangles[index + 5] = next + 1;
        }
        if (created) mesh = new Mesh { name = "CoopStartRing" };
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        if (created) AssetDatabase.CreateAsset(mesh, path);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static void Board(Transform root, string name, Vector3 position, string words,
        Material accent, Material background)
    {
        var board = new GameObject(name).transform;
        board.SetParent(root, false);
        board.localPosition = position;
        Box(board, "Frame", new Vector3(0, 0, .055f), new Vector3(2.56f, .83f, .048f), accent);
        var text = NewText(board, "Words", words);
        Style(text, 2.46f, .73f, 29, accent.GetColor("_BaseColor"), background);
    }

    private static TextMesh NewText(Transform parent, string name, string words)
    {
        var text = new GameObject(name, typeof(TextMesh)).GetComponent<TextMesh>();
        text.transform.SetParent(parent, false);
        text.text = words;
        return text;
    }

    private static TextMesh RequireText(Transform content, string name) =>
        content.Find(name)?.GetComponent<TextMesh>() ?? throw new InvalidOperationException("Missing cooperative label: " + name);

    private static void Style(TextMesh text, float width, float height, int columns,
        Color ink, Material backing, int lines = 3)
    {
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var renderer = text.GetComponent<Renderer>();
        renderer.sharedMaterial = DepthTextMaterial(text.font);
        text.fontSize = 64;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.lineSpacing = 1.04f;
        text.color = ink;
        string original = text.text;
        text.text = string.Join("\n", Array.ConvertAll(new int[lines], _ => new string('W', columns)));
        text.characterSize = 1;
        var size = renderer.bounds.size;
        if (!float.IsFinite(size.x) || !float.IsFinite(size.y) || size.x <= 0 || size.y <= 0)
            throw new InvalidOperationException("Invalid cooperative font bounds: " + text.name);
        // Floor text uses world Z for its vertical dimension.
        float measuredHeight = Mathf.Max(size.y, size.z);
        text.characterSize *= Mathf.Min(width * .92f / size.x, height * .82f / measuredHeight);
        text.text = original;
        Remove(text.transform, "FightingTextBacking");
        Remove(text.transform, "FightingCoopTextBacking");
        if (backing == null) return;
        var scale = text.transform.lossyScale;
        if (scale.x <= 0 || scale.y <= 0 || scale.z <= 0)
            throw new InvalidOperationException("Cooperative text needs positive scale: " + text.name);
        Box(text.transform, "FightingCoopTextBacking", new Vector3(0, 0, .017f / scale.z),
            new Vector3(width / scale.x, height / scale.y, .018f / scale.z), backing);
    }

    private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = size;
        Object.DestroyImmediate(box.GetComponent<Collider>());
        var renderer = box.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static void Remove(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child != null) Object.DestroyImmediate(child.gameObject);
    }

    private static Material Material(string name, Color color)
    {
        string path = "Assets/Port/FightingTraining/" + name + ".mat";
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

    private static Material DepthTextMaterial(Font font)
    {
        const string path = "Assets/Port/FightingTraining/CoopDepthFont.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("GUI/Depth Text Shader");
            if (shader == null) throw new InvalidOperationException("Missing SDK depth text shader.");
            material = new Material(shader) { name = "FightingCoopDepthFont" };
            AssetDatabase.CreateAsset(material, path);
        }
        string ascii = "";
        for (int code = 32; code <= 126; code++) ascii += (char)code;
        font.RequestCharactersInTexture(ascii, 64, FontStyle.Normal);
        material.mainTexture = font.material.mainTexture;
        EditorUtility.SetDirty(material);
        return material;
    }
}
