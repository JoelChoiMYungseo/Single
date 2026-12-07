using UnityEditor;
using UnityEngine;

public static class CoopMagneticBuilder
{
    public static void Build(Transform parent)
    {
        BuildSection(parent, false);
    }

    internal static void BuildSection(Transform parent, bool finalPassage)
    {
        string prefix = finalPassage ? "CoopFinal" : "CoopMagnetic";
        // Re-running this module replaces only the nodes owned by this section.
        for (int index = parent.childCount - 1; index >= 0; index--)
        {
            Transform child = parent.GetChild(index);
            if (child.name.StartsWith(prefix, System.StringComparison.Ordinal))
                Object.DestroyImmediate(child.gameObject);
        }
        Material deck = PortBuildCommon.Material("CoopMagneticDeck", new Color(.85f, .81f, .66f));
        Material metal = PortBuildCommon.Material("CoopMagneticSteel", new Color(.12f, .30f, .34f));
        Material teal = PortBuildCommon.Material("CoopMagneticTeal", new Color(.05f, .65f, .7f));
        Material yellow = PortBuildCommon.Material("CoopMagneticYellow", new Color(1, .75f, .2f));
        Material orange = PortBuildCommon.Material("CoopMagneticRetry", new Color(.94f, .38f, .12f));
        float nearEnd = finalPassage ? 4 : 5;
        float farStart = finalPassage ? 6 : 11;
        float end = finalPassage ? 18 : 20;
        Box(parent, prefix + "NearBank", new Vector3(0, -.2f, nearEnd / 2),
            new Vector3(12, .4f, nearEnd), deck);
        Box(parent, prefix + "FarBank", new Vector3(0, -.2f, (farStart + end) / 2),
            new Vector3(12, .4f, end - farStart), deck);
        Box(parent, prefix + "SafetyBed", new Vector3(0, -1.5f, (nearEnd + farStart) / 2),
            new Vector3(12, .3f, farStart - nearEnd), metal);
        GameObject bridge = Box(parent, prefix + "Bridge", new Vector3(0, -.15f, (nearEnd + farStart) / 2),
            new Vector3(2.6f, .3f, farStart - nearEnd), metal);
        bridge.GetComponent<BoxCollider>().enabled = false;
        bridge.GetComponent<MeshRenderer>().enabled = false;

        Box(parent, prefix + "NearControl", new Vector3(-3, 1.2f, 2), new Vector3(1.1f, .8f, .14f), teal, true);
        Box(parent, prefix + "FarControl", new Vector3(3, 1.2f, finalPassage ? 8 : 16),
            new Vector3(1.1f, .8f, .14f), yellow, true);
        Box(parent, prefix + "Retry", new Vector3(-4.5f, 1.2f, 1), new Vector3(.7f, .5f, .14f), orange, true);
        PortBuildCommon.Text(parent, prefix + "Status", "ONE HOLDS TEAL\nPARTNER CROSSES TO YELLOW",
            new Vector3(0, 2.5f, 2), .12f);
        PortBuildCommon.Text(parent, prefix + "RetryLabel", "TOUCH TO RETRY",
            new Vector3(-4.5f, 1.8f, 1), .06f);
        var checkpoint = new GameObject(prefix + "Checkpoint");
        checkpoint.transform.SetParent(parent, false);
        checkpoint.transform.localPosition = new Vector3(0, 1.2f, 3);
    }

    private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size,
        Material material, bool trigger = false)
    {
        var marker = new GameObject(name);
        marker.transform.SetParent(parent, false);
        marker.transform.localPosition = position;
        var collider = marker.AddComponent<BoxCollider>();
        collider.size = size;
        collider.isTrigger = trigger;
        var surface = GameObject.CreatePrimitive(PrimitiveType.Cube);
        surface.name = name + "Surface";
        surface.transform.SetParent(marker.transform, false);
        surface.transform.localScale = size;
        Object.DestroyImmediate(surface.GetComponent<Collider>());
        surface.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (name.EndsWith("Bridge", System.StringComparison.Ordinal))
        {
            marker.AddComponent<MeshFilter>().sharedMesh = surface.GetComponent<MeshFilter>().sharedMesh;
            marker.AddComponent<MeshRenderer>().sharedMaterial = material;
            PortArt.Skin(marker, name + "Deck", PortArt.Slab(0, 0, 0, size.x, size.y, size.z));
            Object.DestroyImmediate(surface);
        }
        return marker;
    }
}

public static class CoopMagneticExitBuilder
{
    public static void Build(Transform parent)
    {
        CoopMagneticBuilder.BuildSection(parent, true);
    }
}
