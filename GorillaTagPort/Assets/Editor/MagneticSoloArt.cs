using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Solo-only presentation. Uses the lab model without changing gameplay markers.</summary>
public static class MagneticSoloArt
{
    public const string Folder = "Assets/Port/MagneticRun/SoloArt";
    public const string RootName = "MagneticSoloGuideArt";
    public const int StatusLines = 3;
    public const int StatusColumns = 36;

    public static void Apply(Transform content)
    {
        MagneticRunArt.Dress(content);
        var previous = content.Find(RootName);
        if (previous)
            UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Models/MagneticSoloMarkers.fbx");
        if (!model)
            throw new InvalidOperationException("Generate Magnetic solo markings before applying art.");
        var root = (GameObject)PrefabUtility.InstantiatePrefab(model,content);
        root.name = RootName;
        var materials = Materials();
        foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
        {
            string name = renderer.name.Substring(renderer.name.LastIndexOf("__",StringComparison.Ordinal)+2);
            renderer.sharedMaterial = materials[name];
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // Existing interaction objects and their transforms belong to the release builder.
        // Style the existing status renderer in place to preserve its runtime binding.
        Style(content.Find("MagneticStatus").GetComponent<TextMesh>(),.90f);
        var entry = content.Find("EntryInstruction").GetComponent<TextMesh>();
        Style(entry,1);
        entry.text = "ENTER GREEN TO START";
        Style(content.Find("MagneticGoal").GetComponent<TextMesh>(),1);

        AddText(root.transform,"MagneticSoloHowTo",
            "AIM EITHER HAND AT METAL\nPULL BACK TO ATTRACT\nPUSH FORWARD TO REPEL",
            new Vector3(-2.55f,1.70f,5.325f),.034f,Color.white);
        AddText(root.transform,"MagneticSoloGoalGuide",
            "L1: ANY 1 / L2: ANY 2\nL3: USE ALL 3 METAL PLATES\nTHEN ENTER THE GREEN EXIT",
            new Vector3(2.55f,1.70f,5.325f),.034f,Color.white);
        AddText(root.transform,"MagneticSoloNextGuide",
            "AFTER CLEAR: SWEEP THE GREEN PANEL",
            new Vector3(0,3.82f,9.125f),.032f,Color.white);
        for(int index=0;index<3;index++)
        {
            float x = index%2==0 ? -2.5f : 2.5f;
            float z = 18+13*index;
            AddText(root.transform,"MagneticSoloPlateNumber_"+index,"METAL "+(index+1),
                new Vector3(x,2.78f,z-2.675f),.055f,Color.white);
        }
        AddText(root.transform,"MagneticSoloExitGuide",
            "GREEN EXIT\nUSE YOUR METAL PLATES FIRST",
            new Vector3(0,2.40f,55.675f),.038f,Color.white);
    }

    private static void AddText(Transform parent,string name,string value,Vector3 location,float scale,Color color)
    {
        var obj = new GameObject(name,typeof(TextMesh));
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition = location;
        obj.transform.localScale = Vector3.one*scale;
        var text = obj.GetComponent<TextMesh>();
        Style(text,1);
        text.text = value;
        text.color = color;
    }

    private static void Style(TextMesh text,float characterSize)
    {
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 48;
        text.characterSize = characterSize;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.lineSpacing = 1.12f;
        text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
    }

    private static Dictionary<string,Material> Materials()
    {
        if (!AssetDatabase.IsValidFolder(Folder+"/Materials"))
            AssetDatabase.CreateFolder(Folder,"Materials");
        var colors = new Dictionary<string,Color> {
            {"Frame",new Color(.15f,.21f,.30f)},{"Board",new Color(.035f,.055f,.085f)},
            {"Blue",new Color(.10f,.65f,.85f)},{"Red",new Color(.90f,.20f,.28f)},
            {"Green",new Color(.15f,.80f,.47f)},{"Amber",new Color(.95f,.65f,.19f)}
        };
        var result = new Dictionary<string,Material>();
        foreach(var swatch in colors)
        {
            string path = Folder+"/Materials/"+swatch.Key+".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("GorillaTag/UberShader"));
                AssetDatabase.CreateAsset(material,path);
            }
            material.SetColor("_BaseColor",swatch.Value);
            material.EnableKeyword("_USE_VERTEX_COLOR");
            material.SetFloat("_UseVertexColor",1);
            EditorUtility.SetDirty(material);
            result.Add(swatch.Key,material);
        }
        return result;
    }
}

internal sealed class MagneticSoloModelImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(MagneticSoloArt.Folder+"/Models/",StringComparison.Ordinal))
            return;
        var importer=(ModelImporter)assetImporter;
        importer.materialImportMode=ModelImporterMaterialImportMode.None;
        importer.importCameras=false;
        importer.importLights=false;
        importer.importAnimation=false;
        importer.addCollider=false;
    }
}
