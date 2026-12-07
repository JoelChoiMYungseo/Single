using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Presentation for the Fighting 1.3.2 solo interaction contract.</summary>
internal static class FightingTrainingSoloGuide
{
    private const string RootName = "FightingSoloGuide";
    internal const int StatusColumns = 36;
    internal const int StatusLines = 3;

    internal static void Apply(Transform content)
    {
        var previous = content.Find(RootName);
        if (previous != null) Object.DestroyImmediate(previous.gameObject);
        var root = new GameObject(RootName).transform;
        root.SetParent(content, false);
        var backing = Material("GuideBacking", new Color(.045f, .033f, .075f));
        var trim = Material("GuideTrim", new Color(.66f, .40f, .28f));
        var ink = new Color(1, .88f, .72f);

        Style(content.Find("FightingStatus").GetComponent<TextMesh>(), 4.7f, 1.06f,
            36, ink, backing);
        Style(content.Find("EntryInstruction").GetComponent<TextMesh>(), 2.95f, .70f,
            36, new Color(.71f, 1, .84f), backing);
        Style(content.Find("HandPanelLabel").GetComponent<TextMesh>(), .60f, .39f,
            11, Color.white, backing, false);

        Board(root, "PunchGuide", new Vector3(-2.45f, 1.52f, 6.8f),
            "PUNCH THE DUMMY\nEITHER HAND - PUNCH FAST\nRED DUMMY = COUNTER", backing, trim, ink);
        Board(root, "BlockGuide", new Vector3(2.8f, 1.55f, 11.7f),
            "BLOCK WITH BOTH HANDS\nHOLD HANDS IN FRONT OF BODY\nSWIPE RESULT PLATE TO CONTINUE", backing, trim, ink);
        Board(root, "RetryGuide", new Vector3(2.5f, 1.52f, 6.8f),
            "HP EMPTY?\nRETURN TO GREEN ENTRY\nSWIPE RETRY PLATE", backing, trim, ink);
    }

    private static void Board(Transform root, string name, Vector3 position, string words,
        Material backing, Material trim, Color ink)
    {
        var board = new GameObject(name).transform;
        board.SetParent(root, false);
        board.localPosition = position;
        Box(board, "Frame", new Vector3(0, 0, .035f), new Vector3(2.86f, .88f, .055f), trim);
        var text = new GameObject("Words", typeof(TextMesh)).GetComponent<TextMesh>();
        text.transform.SetParent(board, false);
        text.text = words;
        Style(text, 2.76f, .78f, 29, ink, backing);
    }

    private static void Style(TextMesh text, float width, float height, int columns,
        Color ink, Material backing, bool addBacking = true)
    {
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.fontSize = 64;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.GetComponent<Renderer>().sharedMaterial = text.font.material;
        text.lineSpacing = 1.08f;
        text.color = ink;
        string original = text.text;
        text.text = new string('W', columns) + "\n" + new string('W', columns) + "\n" + new string('W', columns);
        text.characterSize = 1;
        var bounds = text.GetComponent<Renderer>().bounds;
        if (!float.IsFinite(bounds.size.x) || !float.IsFinite(bounds.size.y) ||
            bounds.size.x <= 0 || bounds.size.y <= 0)
            throw new InvalidOperationException("Fighting text has invalid font bounds: " + text.name);
        text.characterSize *= Mathf.Min(width * .9f / bounds.size.x, height * .80f / bounds.size.y);
        text.text = original;
        var previous = text.transform.Find("FightingTextBacking");
        if (previous != null) Object.DestroyImmediate(previous.gameObject);
        // The gameplay-owned HandPanel already supplies the moving result background.
        if (!addBacking) return;
        Vector3 scale = text.transform.lossyScale;
        if (scale.x <= 0 || scale.y <= 0 || scale.z <= 0)
            throw new InvalidOperationException("Fighting guide needs positive text scales.");
        Box(text.transform, "FightingTextBacking", new Vector3(0, 0, .018f / scale.z),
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
        box.GetComponent<Renderer>().sharedMaterial = material;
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
}
