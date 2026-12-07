using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Presentation for CartSolo 1.3.2-qa. Interaction transforms belong to the release builder.</summary>
internal static class CartSoloArt
{
    internal const string Version = "1.3.2-qa";
    private const string RootName = "CartSoloGuidance";
    private static readonly Color Cream = new Color32(255, 237, 208, 255);
    private static readonly Color Cyan = new Color32(99, 234, 243, 255);
    private static readonly Color Gold = new Color32(255, 187, 74, 255);
    private static readonly Color Green = new Color32(90, 237, 143, 255);

    internal static void Apply(Transform content)
    {
        var old = content.Find(RootName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject(RootName).transform;
        root.SetParent(content, false);

        var dark = Material("SoloSignDark", new Color32(27, 35, 49, 255));
        var trim = Material("SoloSignTrim", Gold);
        var cyan = Material("SoloPickupCyan", Cyan);
        var green = Material("SoloEntryGreen", Green);

        Status(content, root, "CartStatus", new Vector3(0, 2.55f, 4.70f),
            new Vector3(0, 1.65f, .85f), "FOLLOW GREEN ARROWS TO JOIN\nTAKE A BOARD AT THE TOP\nSWIPE START WITH EITHER HAND", dark, trim, 4.5f);
        Status(content, root, "CartTopStatus", new Vector3(-4.4f, 10.15f, 8.9f),
            new Vector3(0, 9.82f, 6), "TAKE A BOARD FROM THE CYAN BAY\nSWIPE START WITH EITHER HAND\nGATES 01 > 02 > 03 > FINISH", dark, trim, 3.5f);
        Status(content, root, "CartFinishStatus", new Vector3(-4.1f, 2.0f, 70f),
            new Vector3(0, 1.7f, 66), "PASS ALL 3 GATES TO FINISH\nSWIPE NEXT LEVEL AFTER CLEAR\nFELL? FOLLOW GREEN ARROWS", dark, trim, 3.5f);

        var start = Required(content, "CartStartPanel");
        start.GetComponent<MeshRenderer>().sharedMaterial = cyan;
        var startLabel = Required(content, "CartStartLabel").GetComponent<TextMesh>();
        startLabel.transform.localPosition = start.localPosition + new Vector3(0, 0, -.071f);
        startLabel.transform.localRotation = start.localRotation;
        SetText(startLabel, "SWIPE TO\nSTART", .59f, .35f, "SWIPE TO\nSTART");
        startLabel.color = new Color32(17, 33, 45, 255);

        var nextLabel = Required(content, "HandPanelLabel").GetComponent<TextMesh>();
        SetText(nextLabel, "SWIPE FOR\nNEXT LEVEL", .55f, .32f, "SWIPE FOR\nNEXT LEVEL");
        nextLabel.color = Cream;
        Required(content, "HandPanel").GetComponent<MeshRenderer>().sharedMaterial = dark;

        var entry = Required(content, "EntryInstruction").GetComponent<TextMesh>();
        SetText(entry, "FOLLOW GREEN ARROWS", 2.66f, .21f, "FOLLOW GREEN ARROWS");

        var board = Required(content, "HoverboardDispenser").localPosition;
        float floor = TrackHeight(board.z);
        Box(root, "PickupBay", new Vector3(board.x, floor + .018f, board.z),
            new Vector3(1.22f, .025f, 1.32f), dark);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(root, "PickupEdge" + side, new Vector3(board.x + side * .64f, floor + .044f, board.z),
                new Vector3(.055f, .025f, 1.45f), cyan);
            Box(root, "PickupCap" + side, new Vector3(board.x, floor + .044f, board.z + side * .70f),
                new Vector3(1.32f, .025f, .055f), cyan);
        }
        Sign(root, "BoardPickupGuide", "TAKE A BOARD\nTHEN SWIPE START",
            new Vector3(2.37f, 10.05f, 7.95f), new Vector3(0, 9.82f, 6),
            1.55f, .61f, dark, cyan);
        Sign(root, "StartTutorial", "BOARD FIRST\nEITHER HAND: SWIPE START\n01 > 02 > 03 > FINISH",
            new Vector3(0, 10.55f, 8.7f), new Vector3(0, 9.82f, 6),
            2.8f, .92f, dark, trim);
        Sign(root, "WorkshopSoloFascia", "TAKE BOARD / SWIPE START / RACE",
            new Vector3(0, 11.86f, 10.497f), new Vector3(0, 11.86f, 6),
            6.78f, .45f, dark, trim);
        Sign(root, "RetryInstruction", "FELL OR TIMED OUT?\nFOLLOW GREEN ARROWS TO RETRY",
            new Vector3(0, .94f, 4.46f), new Vector3(0, 1.65f, 1.25f),
            3.2f, .51f, dark, green);

        GameObjectUtility.SetStaticEditorFlags(root.gameObject, StaticEditorFlags.BatchingStatic);
    }

    private static Transform Required(Transform content, string name)
    {
        var found = content.Find(name);
        if (found == null) throw new InvalidOperationException("CartSolo art requires " + name + ".");
        return found;
    }

    private static void Status(Transform content, Transform root, string name, Vector3 position,
        Vector3 eye, string sample, Material dark, Material trim, float width)
    {
        var text = Required(content, name).GetComponent<TextMesh>();
        text.transform.localPosition = position;
        text.transform.localRotation = Facing(position, eye);
        var sizing = new string('W', 36);
        SetText(text, sample, width - .32f, .64f, sizing + "\n" + sizing + "\n" + sizing);
        text.color = Cream;
        var board = Box(root, name + "Backdrop", position, new Vector3(width, 1.05f, .09f), dark);
        board.transform.localRotation = text.transform.localRotation;
        board.transform.localPosition += text.transform.localRotation * new Vector3(0, 0, .075f);
        var border = Box(root, name + "GoldTrim", position, new Vector3(width, .04f, .025f), trim);
        border.transform.localRotation = text.transform.localRotation;
        border.transform.localPosition += text.transform.localRotation * new Vector3(0, .525f, .014f);
    }

    private static void Sign(Transform parent, string name, string value, Vector3 position, Vector3 eye,
        float width, float height, Material dark, Material trim)
    {
        var rotation = Facing(position, eye);
        var backdrop = Box(parent, name, position, new Vector3(width, height, .065f), dark);
        backdrop.transform.localRotation = rotation;
        var stripe = Box(parent, name + "Trim", position + rotation * new Vector3(0, height * .5f, -.025f),
            new Vector3(width, .025f, .02f), trim);
        stripe.transform.localRotation = rotation;
        var text = new GameObject(name + "Text", typeof(TextMesh)).GetComponent<TextMesh>();
        text.transform.SetParent(parent, false);
        text.transform.localPosition = position + rotation * new Vector3(0, 0, -.042f);
        text.transform.localRotation = rotation;
        SetText(text, value, width - .16f, height - .12f, value);
        text.color = Cream;
    }

    private static void SetText(TextMesh text, string value, float width, float height, string sizing)
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) throw new InvalidOperationException("Built-in LegacyRuntime.ttf is missing.");
        text.font = font;
        text.fontSize = 64;
        text.characterSize = 1;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.lineSpacing = 1.05f;
        text.transform.localScale = Vector3.one * .04f;
        var renderer = text.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = font.material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        text.text = sizing;
        var size = renderer.localBounds.size * text.transform.localScale.x;
        float factor = Mathf.Min(width / Mathf.Max(.001f, size.x), height / Mathf.Max(.001f, size.y));
        text.transform.localScale *= factor;
        text.text = value;
    }

    private static Quaternion Facing(Vector3 position, Vector3 eye) =>
        Quaternion.LookRotation(new Vector3(position.x - eye.x, 0, position.z - eye.z));

    private static float TrackHeight(float z) =>
        4 - (z - 35) * Mathf.Tan(7.5f * Mathf.Deg2Rad) + .177f;

    private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = size;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        var renderer = obj.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return obj;
    }

    private static Material Material(string name, Color color)
    {
        const string folder = "Assets/Port/CartDownhill/Materials";
        string path = folder + "/" + name + ".mat";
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

