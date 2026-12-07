// Run from Assets/Editor in an isolated Unity 6000.1.9f1 verification copy.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TowerMultiplayerVerify
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    public static void Run()
    {
        if (Application.unityVersion != "6000.1.9f1" || !Application.isBatchMode)
            throw new InvalidOperationException("Use Unity 6000.1.9f1 batch mode.");
        EditorSceneManager.OpenScene("Assets/Scenes/TowerPort.unity");
        string[] before = Colliders();
        TowerPortBuilder.Build();
        if (!before.SequenceEqual(Colliders()))
            throw new InvalidOperationException("Tower course collision geometry changed.");
        Transform content = GameObject.Find("TowerPortContent").transform;
        Require(content.Cast<Transform>().Count(t => t.name.StartsWith("Step_")) == 20, "L1 steps");
        Require(content.Cast<Transform>().Count(t => t.name.StartsWith("L2_Step_")) == 24, "L2 steps");
        Require(content.Cast<Transform>().Count(t => t.name.StartsWith("L3_Step_")) == 28, "L3 steps");
        Require(content.Find("TowerClimbArt") != null, "Blender art root");
        Require(content.Find("HandPanelLabel_L1").GetComponent<TextMesh>().text == "NEXT TOWER\nAFTER RACE", "Race instruction after art styling");
        TextAsset script = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Port/TowerRun.asset");
        Require(script != null && script.text.Contains("local PortNet") && script.text.Contains("SingleTowerNet"), "Composed network script");
        Require(script.text.Contains("build = \"1.4.0-mp-qa\""), "Multiplayer build version");
        Require(PortBuildCommon.MultiplayerPlayerLimit == 4, "Multiplayer room limit");
        typeof(PortBatchExporter).GetMethod("Configure", Static).Invoke(null, new object[] { "Tower" });
        Type validator = Assembly.Load("GT_CustomMapSupportEditor").GetType("GT_CustomMapSupportEditor.MapValidator", true);
        bool hasErrors = (bool)validator.GetMethod("ValidateMap", Static).Invoke(null, new object[] { false, false, false, false });
        string messages = (string)typeof(PortBatchExporter).GetMethod("ValidationMessages", Static).Invoke(null, new object[] { validator });
        Require(!hasErrors, messages);
        Debug.Log("[Tower Multiplayer] Unity 6000.1.9f1 SDK validation passed. " + messages);
        Debug.Log("[Tower Multiplayer] 20/24/28 steps, collision signature, Blender art and PortNet script passed.");
    }

    private static string[] Colliders() => GameObject.Find("TowerPortContent").GetComponentsInChildren<BoxCollider>(true)
        .Select(box => FormattableString.Invariant($"{box.name}|{box.transform.localPosition:F4}|{box.transform.localRotation:F4}|{box.transform.localScale:F4}|{box.center:F4}|{box.size:F4}|{box.enabled}|{box.isTrigger}|{box.gameObject.layer}"))
        .OrderBy(value => value, StringComparer.Ordinal).ToArray();

    private static void Require(bool passed, string detail)
    {
        if (!passed) throw new InvalidOperationException(detail);
    }
}
