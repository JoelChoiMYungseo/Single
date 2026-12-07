using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Readable instructions for the 1.3.2-qa Survivor solo scene.</summary>
public static class SurvivorSoloArt
{
    public const string Version = "1.3.2-qa";
    public const string Folder = "Assets/Port/SurvivorSolo/Art/";

    public static void Apply(Transform content)
    {
        SurvivorArenaArt.Apply(content);
        var previous = content.Find("SurvivorSoloGuides");
        if (previous != null) Object.DestroyImmediate(previous.gameObject);
        var guides = new GameObject("SurvivorSoloGuides").transform;
        guides.SetParent(content, false);
        var dark = Material("Board", new Color(.075f,.12f,.105f));
        var edge = Material("Edge", new Color(.54f,.36f,.19f));
        var green = Material("Green", new Color(.20f,.93f,.50f));

        // The entry and result markers belong to the gameplay code.
        var instruction = content.Find("EntryInstruction");
        instruction.gameObject.SetActive(false);
        var status = content.Find("SurvivorStatus");
        status.localPosition = new Vector3(0,2.45f,1.9f);
        Format(status.GetComponent<TextMesh>(), .032f, 180);
        status.GetComponent<TextMesh>().text = "SURVIVOR  |  SOLO\nFOLLOW GREEN ARROWS TO START\nMOVE TO DODGE - AUTO ATTACK";
        Backing(status, "SoloStatusBacking", new Vector2(5.7f,1.25f), dark, edge);
        Board(guides, "SurvivorSoloWelcome", new Vector3(0,2.55f,5.3f), 0,
            "SURVIVOR ARENA\nSOLO  |  3 LEVELS", new Vector2(3.3f,.88f), .038f, dark, edge);
        Board(guides, "SurvivorSoloTutorial", new Vector3(-3.5f,1.62f,5.8f), 24,
            "MOVE TO DODGE\nAUTO ATTACK WITHIN 7M\nCLEAR 4 / 6 / 8 ENEMIES",
            new Vector2(3.7f,1.13f), .032f, dark, edge);
        Board(guides, "SurvivorSoloRecovery", new Vector3(3.5f,1.62f,5.8f), -24,
            "3 HP  |  AVOID CONTACT\nAFTER FAILURE, FOLLOW GREEN\nRE-ENTER TO TRY AGAIN",
            new Vector2(3.7f,1.13f), .032f, dark, edge);
        Board(guides, "SurvivorSoloReturnGuide", new Vector3(3.5f,1.62f,5.8f), 156,
            "AFTER CLEAR: RETURN HERE\nSWIPE PANEL WITH EITHER HAND\nNEXT LEVEL / REPLAY",
            new Vector2(3.7f,1.13f), .032f, dark, edge, depthOffset:-.16f);

        // Floor marks follow the confirmed body-entry range x +/-3, z2..6.
        foreach (float x in new[] { -2.85f, 2.85f })
            Cube(guides, "GreenEntrySide", new Vector3(x,.022f,4), new Vector3(.07f,.015f,3.8f), green);
        foreach (float z in new[] { 2.05f, 5.95f })
            foreach (float x in new[] { -1.9f, 1.9f })
                Cube(guides, "GreenEntryEnd", new Vector3(x,.022f,z), new Vector3(1.85f,.015f,.07f), green);

        var panel = content.Find("HandPanel");
        var panelLabel = content.Find("HandPanelLabel").GetComponent<TextMesh>();
        Format(panelLabel,.032f,180);
        panelLabel.text = "SWIPE FOR\nNEXT LEVEL";
        // Children follow the code's existing show/hide and position updates.
        var old = panel.Find("SoloPanelRim");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var rim = new GameObject("SoloPanelRim").transform;
        rim.SetParent(panel,false);
        // Local dimensions compensate the existing (.66,.48,.14) plate scale.
        foreach (float x in new[] { -.51f,.51f })
            Cube(rim,"PanelSide",new Vector3(x,0,0),new Vector3(.025f,1.05f,1.08f),green);
        foreach (float y in new[] { -.54f,.54f })
            Cube(rim,"PanelEnd",new Vector3(0,y,0),new Vector3(1.045f,.04f,1.08f),green);
        EditorUtility.SetDirty(panelLabel);
        AssetDatabase.SaveAssets();
    }

    private static void Format(TextMesh label, float scale, float yaw)
    {
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
        label.fontSize = 48;
        label.characterSize = 1;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.lineSpacing = 1;
        label.color = new Color(.92f,.97f,.85f);
        label.transform.localScale = Vector3.one * scale;
        label.transform.localRotation = Quaternion.Euler(0,yaw,0);
    }

    private static void Board(Transform parent, string name, Vector3 position, float yaw,
        string text, Vector2 size, float scale, Material dark, Material edge, float depthOffset=0)
    {
        var obj = new GameObject(name,typeof(TextMesh));
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition = position + Quaternion.Euler(0,yaw,0)*Vector3.forward*depthOffset;
        var label = obj.GetComponent<TextMesh>();
        Format(label,scale,yaw);
        label.text = text;
        Backing(obj.transform,"Backing",size,dark,edge);
    }

    private static void Backing(Transform label, string name, Vector2 size, Material dark, Material edge)
    {
        var old = label.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject(name).transform;
        root.SetParent(label,false);
        root.localScale = Vector3.one / label.localScale.x;
        Cube(root,"Paper",new Vector3(0,0,.06f),new Vector3(size.x,size.y,.10f),dark);
        Cube(root,"TopRail",new Vector3(0,size.y/2+.025f,.06f),new Vector3(size.x+.08f,.05f,.12f),edge);
        Cube(root,"BottomRail",new Vector3(0,-size.y/2-.025f,.06f),new Vector3(size.x+.08f,.05f,.12f),edge);
    }

    private static void Cube(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        var renderer = obj.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static Material Material(string name, Color color)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Port/SurvivorSolo"))
            AssetDatabase.CreateFolder("Assets/Port","SurvivorSolo");
        if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
            AssetDatabase.CreateFolder("Assets/Port/SurvivorSolo","Art");
        string path = Folder+name+".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("GorillaTag/UberShader")) { name="SurvivorSolo"+name };
            AssetDatabase.CreateAsset(material,path);
        }
        material.SetColor("_BaseColor",color);
        EditorUtility.SetDirty(material);
        return material;
    }
}

