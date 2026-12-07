using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class CartMultiplayerVerify
{
    public static void Run()
    {
        CartPortBuilder.Build();
        Physics.SyncTransforms();
        var starts = Enumerable.Range(1, 4).Select(i => GameObject.Find("CartStart_" + i).transform).ToArray();
        var boards = new[] { "HoverboardDispenser", "HoverboardDispenser_2", "HoverboardDispenser_3", "HoverboardDispenser_4" }
            .Select(name => GameObject.Find(name).transform).ToArray();
        var area = GameObject.Find("HoverboardArea").GetComponent<BoxCollider>();
        Require(area.isTrigger, "Official area must stay a trigger.");
        for (int i = 0; i < starts.Length; i++)
        {
            var ready = GameObject.Find("CartReady_" + (i + 1)).GetComponent<BoxCollider>();
            Require(ready.isTrigger, "Ready panel must allow hands to pass through.");
            Require(area.bounds.Contains(starts[i].position), "Start outside official hoverboard area.");
            Require(area.bounds.Contains(boards[i].position), "Official dispenser outside area.");
            Require(!Physics.CheckSphere(starts[i].position, .35f, ~0, QueryTriggerInteraction.Ignore), "Spawn body overlaps map collider.");
            Require(Physics.Raycast(starts[i].position, Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore), "Spawn has no supporting ground.");
            for (int j = 0; j < i; j++)
            {
                Require(Vector3.Distance(starts[i].position, starts[j].position) >= 1.3f, "Spawn proxies overlap.");
                Require(Mathf.Abs(starts[i].position.z - starts[j].position.z) < .01f, "Unequal race start depth.");
                Require(Vector3.Distance(boards[i].position, boards[j].position) >= 2.7f, "Dispenser anchors overlap.");
            }
        }
        var art = GameObject.Find("CartDownhillScenery");
        Require(art != null && art.GetComponentsInChildren<MeshFilter>().Length == 9, "Blender art changed.");
        Require(art.GetComponentsInChildren<Collider>().Length == 0, "Art unexpectedly changes physics.");
        var script = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Port/CartRun.asset");
        Require(script.text.Contains("local PortNet") && script.text.Contains("SingleCartNet"), "Missing multiplayer composition.");
        Require(!script.text.Contains("local Trial ="), "Cart still has private Trial lifecycle.");
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), "cart-multiplayer-composed.luau"), script.text);
        var sdk = Assembly.Load("GT_CustomMapSupportEditor");
        var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var exporter = typeof(PortBatchExporter);
        exporter.GetMethod("Configure", flags).Invoke(null, new object[] { "Cart" });
        var settingsType = sdk.GetType("GT_CustomMapSupportEditor.MapExportSettings", true);
        var settings = (UnityEngine.Object)settingsType.GetMethod("GetOrCreateSettings", flags).Invoke(null, null);
        var settingsFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        settingsType.GetField("maxPlayers", settingsFlags).SetValue(settings, 4);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        var validator = sdk.GetType("GT_CustomMapSupportEditor.MapValidator", true);
        bool errors = (bool)validator.GetMethod("ValidateMap", flags).Invoke(null, new object[] { false, false, false, false });
        var messages = (string)exporter.GetMethod("ValidationMessages", flags).Invoke(null, new object[] { validator });
        Require(!errors, "SDK validation errors: " + messages);
        var result = "Unity " + Application.unityVersion + "\nFour SDK dispensers and four separated spawn anchors inside official area.\n" +
            "Spawn collision/ground proxies passed. SDK replacement board geometry requires Quest testing.\n" +
            "Nine Blender art meshes preserved. PortNet composed without TrialCommon.\nSDK Validation: " + messages + "\n";
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), "cart-multiplayer-validation.txt"), result);
        Debug.Log("[CartMultiplayer] " + result);
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
