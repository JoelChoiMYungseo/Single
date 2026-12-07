using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Solo Samurai visual guidance. Gameplay markers and transforms remain code-owned.</summary>
public static class SamuraiGuidanceArt
{
    public const string RootName = "SamuraiGuidanceArt";
    public const string AssetPath = "Assets/Port/SamuraiArt";
    public const int StatusLines = 3;
    public const int StatusColumns = 36;

    public static void Apply(Transform arena)
    {
        if (arena == null || arena.name != "SamuraiPortContent")
            throw new ArgumentException("Use SamuraiPortContent.", nameof(arena));
        EnsureFolder();
        var old = arena.Find(RootName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var priorHelp = arena.Find("SamuraiHelp");
        if (priorHelp != null) Object.DestroyImmediate(priorHelp.gameObject);

        var root = new GameObject(RootName).transform;
        root.SetParent(arena, false);
        var wood = Material("SignWood", new Color(.18f,.105f,.08f));
        var gold = Material("SignGold", new Color(.78f,.47f,.20f));
        var green = Material("EntryJade", new Color(.10f,.72f,.34f));
        var cyan = Material("ReachBlue", new Color(.18f,.65f,.93f));
        var amber = Material("PowerGold", new Color(.96f,.54f,.12f));
        var textMaterial = TextMaterial();

        for (int i = 1; i <= 5; i++)
        {
            var status = arena.Find("DojoBoard_" + i + "/SamuraiStatus_" + i);
            if (status == null) throw new InvalidOperationException("Missing SamuraiStatus_" + i);
            StyleText(status.GetComponent<TextMesh>(), textMaterial, .55f);
            var backing = status.parent.Find("BoardBacking");
            if (backing == null) throw new InvalidOperationException("Missing status backing " + i);
            backing.localScale = new Vector3(6.25f,1.48f,.12f);
            backing.GetComponent<MeshRenderer>().sharedMaterial = wood;
        }

        Board(root, "SamuraiSwordGuide", new Vector3(-4.10f,1.67f,1.45f), -68,
            new Vector2(3.35f,1.23f),
            "RIGHT HAND: SWING THE SWORD\nCLEAR 3 WAVES: 3 / 5 / 7 CUTS\nKEEP MOVING TO AVOID HITS", wood, gold, textMaterial, .043f);
        Board(root, "SamuraiUpgradeGuide", new Vector3(7.05f,1.90f,7.17f), 180,
            new Vector2(5.8f,1.50f),
            "WHEN UPGRADE APPEARS\nGOLD +1 POWER / BLUE +0.32m REACH\nWALK INTO ONE COLORED CIRCLE", wood, gold, textMaterial, .057f);

        var help = MakeText(arena, "SamuraiHelp",
            "RIGHT HAND: SWING TO CUT\nKEEP MOVING AND WATCH YOUR HP\nCLEAR THE WAVE CUT TARGET",
            new Vector3(-7.05f,1.90f,7.30f), Quaternion.Euler(0,180,0), .062f, textMaterial);
        StyleText(help, textMaterial, .55f);
        Backing(root, "SamuraiHelpBacking", new Vector3(-7.05f,1.90f,7.20f),
            Quaternion.Euler(0,180,0), new Vector2(6.25f,1.48f), wood, gold);

        // The code checks body entry at (0,1.2,4), halfsize (3,2.1,2).
        // These inlays lie within that existing footprint and carry no colliders.
        Box(root, "EntryLeftBoundary", new Vector3(-2.94f,.016f,4), new Vector3(.08f,.02f,3.88f), green);
        Box(root, "EntryRightBoundary", new Vector3(2.94f,.016f,4), new Vector3(.08f,.02f,3.88f), green);
        Box(root, "EntryNearBoundary", new Vector3(0,.016f,2.06f), new Vector3(5.96f,.02f,.08f), green);
        Box(root, "EntryFarBoundary", new Vector3(0,.016f,5.94f), new Vector3(5.96f,.02f,.08f), green);
        MakeText(root, "SamuraiEntryStencil", "START / RETRY",
            new Vector3(0,.037f,5.22f), Quaternion.Euler(90,0,0), .044f, textMaterial);

        // Permanent backings sit behind the code-owned moving labels at z7.52.
        Box(root, "PowerLabelBacking", new Vector3(-3.7f,1.4f,7.43f), new Vector3(3.06f,.63f,.08f), wood);
        Box(root, "ReachLabelBacking", new Vector3(3.7f,1.4f,7.43f), new Vector3(3.06f,.63f,.08f), wood);
        Box(root, "PowerLabelAccent", new Vector3(-3.7f,1.10f,7.49f), new Vector3(3.06f,.045f,.02f), amber);
        Box(root, "ReachLabelAccent", new Vector3(3.7f,1.10f,7.49f), new Vector3(3.06f,.045f,.02f), cyan);
        foreach (string key in new[] { "Power", "Reach" })
        {
            var label = arena.Find("Samurai" + key + "Label");
            if (label == null) throw new InvalidOperationException("Missing upgrade label " + key);
            StyleText(label.GetComponent<TextMesh>(), textMaterial, .72f);
        }
        AssetDatabase.SaveAssets();
    }

    private static void Board(Transform parent, string name, Vector3 position, float yaw, Vector2 size,
        string text, Material wood, Material trim, Material textMaterial, float scale)
    {
        var rotation = Quaternion.Euler(0,yaw,0);
        Backing(parent,name + "Backing",position,rotation,size,wood,trim);
        MakeText(parent,name,text,position + rotation * new Vector3(0,0,-.076f),
            rotation,scale,textMaterial);
    }

    private static void Backing(Transform parent, string name, Vector3 position, Quaternion rotation,
        Vector2 size, Material wood, Material trim)
    {
        var mount = new GameObject(name).transform;
        mount.SetParent(parent,false);
        mount.SetLocalPositionAndRotation(position,rotation);
        Box(mount,"Wood",Vector3.zero,new Vector3(size.x,size.y,.12f),wood);
        for (int side=-1; side<=1; side+=2)
            Box(mount,"Border",new Vector3(0,side*(size.y*.5f-.045f),-.065f),
                new Vector3(size.x,.055f,.025f),trim);
    }

    private static TextMesh MakeText(Transform parent, string name, string text, Vector3 position,
        Quaternion rotation, float scale, Material material)
    {
        var obj = new GameObject(name,typeof(TextMesh));
        obj.transform.SetParent(parent,false);
        obj.transform.SetLocalPositionAndRotation(position,rotation);
        obj.transform.localScale=Vector3.one*scale;
        var mesh=obj.GetComponent<TextMesh>();
        mesh.text=text;
        mesh.fontSize=48;
        StyleText(mesh,material,1);
        return mesh;
    }

    private static void StyleText(TextMesh text, Material material, float characterSize)
    {
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize=48;
        text.characterSize=characterSize;
        text.anchor=TextAnchor.MiddleCenter;
        text.alignment=TextAlignment.Center;
        text.color=new Color(1,.94f,.80f);
        text.richText=false;
        text.GetComponent<MeshRenderer>().sharedMaterial=material;
    }

    private static void Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name=name;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=position;
        obj.transform.localScale=scale;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        var renderer=obj.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(AssetPath)) AssetDatabase.CreateFolder("Assets/Port","SamuraiArt");
    }

    private static Material Material(string name, Color color)
    {
        string path=AssetPath+"/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null)
        {
            var shader=Shader.Find("GorillaTag/UberShader");
            if(shader==null) throw new InvalidOperationException("Missing SDK UberShader.");
            material=new Material(shader){name="Samurai"+name};
            AssetDatabase.CreateAsset(material,path);
        }
        material.SetColor("_BaseColor",color);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material TextMaterial()
    {
        string path=AssetPath+"/GuidanceText.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if(material==null)
        {
            var shader=Shader.Find("GUI/Depth Text Shader");
            if(shader==null) throw new InvalidOperationException("Missing SDK depth text shader.");
            material=new Material(shader){name="SamuraiGuidanceText"};
            AssetDatabase.CreateAsset(material,path);
        }
        font.RequestCharactersInTexture("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 +-./:|_?",48,FontStyle.Normal);
        material.mainTexture=font.material.mainTexture;
        EditorUtility.SetDirty(material);
        return material;
    }
}
