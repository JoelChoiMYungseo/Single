using System;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CoopHoseBuilder
{
    // Parent is placed at map-local (0,0,28) by CoopAdventurePortBuilder.
    public static void Build(Transform parent)
    {
        if (parent == null || parent.name != "CoopHoseContent")
            throw new ArgumentException("Expected the campaign's CoopHoseContent parent.", nameof(parent));
        foreach (string name in new[] { "WashDirt_1", "WashDirt_2", "RescueHandle_1", "RescueHandle_2",
                     "RescueGate", "RescueStatus", "CoopHoseAim" })
        {
            var old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        var dirt = PortBuildCommon.Material("CoopHoseDirt", new Color(.4f, .22f, .1f));
        var yellow = PortBuildCommon.Material("CoopHoseHandle", new Color(.99f, .65f, .23f));
        var cream = PortBuildCommon.Material("CoopHoseGate", new Color(.9f, .87f, .73f));
        var green = PortBuildCommon.Material("CoopHoseAim", new Color(.25f, .95f, .5f));
        for (int side = 1; side <= 2; side++)
        {
            float x = side == 1 ? -1.4f : 1.4f;
            PortBuildCommon.Cube(parent, "WashDirt_" + side, new Vector3(x, 1.35f, 9),
                new Vector3(1.3f, 1.4f, .16f), dirt);
            var handle = PortBuildCommon.Cube(parent, "RescueHandle_" + side,
                new Vector3(x, 1.25f, 8.68f), new Vector3(.45f, .45f, .16f), yellow);
            Object.DestroyImmediate(handle.GetComponent<Collider>());
            handle.GetComponent<Renderer>().enabled = false;
        }
        PortBuildCommon.Cube(parent, "RescueGate", new Vector3(0, 1.35f, 11.2f),
            new Vector3(3.4f, 2.7f, .25f), cream);
        PortBuildCommon.Text(parent, "RescueStatus", "WASH TO REVEAL THE HANDLE\nYOUR PARTNER PULLS IT OPEN",
            new Vector3(0, 2.7f, 6.5f), .075f);
        var aim = PortBuildCommon.Cube(parent, "CoopHoseAim", Vector3.zero, Vector3.one * .1f, green);
        Object.DestroyImmediate(aim.GetComponent<Collider>());
        aim.GetComponent<Renderer>().enabled = false;

        var artType = typeof(CoopHoseBuilder).Assembly.GetType("CoopHoseArt");
        var apply = artType?.GetMethod("Apply", BindingFlags.Public | BindingFlags.Static,
            null, new[] { typeof(Transform) }, null);
        apply?.Invoke(null, new object[] { parent });
    }
}
