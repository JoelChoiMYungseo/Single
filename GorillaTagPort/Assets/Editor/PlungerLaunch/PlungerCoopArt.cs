using System;
using UnityEngine;

/// <summary>Visual contract for the independent two-player Plunger cooperative map.</summary>
public static class PlungerCoopArt
{
    public const string ArtVersion = "2.0.0-coop-qa";
    public const string StatusBackingName = "CoopStatusBacking";
    public static readonly Vector3 StatusBackingSize = new(3.2f, .85f, .07f);

    // Call after the cooperative builder creates its interaction nodes and calls
    // PlungerLaunchArt.Apply. This API never changes their poses or colliders.
    public static void Apply(Transform content)
    {
        if (content == null || content.name != "PlungerPortContent")
            throw new ArgumentException("Expected generated Plunger content.", nameof(content));
        var hold = Required(content, "CoopHoldPad");
        var dock = Required(content, "CoopDock");
        var socketCue = Required(content, "CoopSocketCue");
        var status = Required(content, "PlungerStatus").GetComponent<TextMesh>();
        var ink = PortBuildCommon.Material("PlungerCoopInk", new Color(.045f, .075f, .10f));
        var holdBlue = PortBuildCommon.Material("PlungerCoopHoldBlue", new Color(.22f, .78f, 1));
        var landingGreen = PortBuildCommon.Material("PlungerCoopDockGreen", new Color(.18f, .82f, .46f));
        var launchOrange = PortBuildCommon.Material("PlungerCoopLaunchOrange", new Color(1, .63f, .18f));
        var old = content.Find("PlungerCoopArt");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var art = new GameObject("PlungerCoopArt").transform;
        art.SetParent(content, false);
        var baseArt = Required(content, "PlungerLaunchArt");

        SetBoard(baseArt.Find("RightHandTutorial"), "HOLD ROLE",
            "KEEP RIGHT HAND ON BLUE PAD\nUNTIL PARTNER REACHES GREEN DOCK\nTHEN JOIN YOUR PARTNER", holdBlue.color);
        SetBoard(baseArt.Find("GoalTutorial"), "LAUNCH ROLE",
            "FLICK RIGHT HAND AT LIT SOCKET\nPULL BACK MORE THAN 27 CM\nLAND ON THE GREEN DOCK", launchOrange.color);
        SetBoard(baseArt.Find("RecoveryTutorial"), "PARTNER / RECOVERY",
            "WAIT IF YOUR PARTNER IS MISSING\nRETURN TO THE SHARED CHECKPOINT\nBOTH SWIPE YOUR OWN PANEL", Color.white);
        PlungerLaunchArt.Label(art, "CoopEntrySummary",
            "TWO PLAYERS | SHARED CHECKPOINTS\nHOLD THE PAD WHILE YOUR PARTNER FLIES\nSWAP ROLES AT EACH CHECKPOINT",
            new Vector3(0, 2.98f, 3.915f), .026f, Color.white);

        PlungerLaunchArt.ConfigureLabel(status, .0175f, Color.white);
        status.transform.localPosition = new Vector3(0, 2.25f, 7.5f);
        status.text = "WAITING FOR PARTNER\nTWO PLAYERS TO CONTINUE\nONE TEAM | SHARED PROGRESS";
        PlungerLaunchArt.Box(art, StatusBackingName, status.transform.localPosition + new Vector3(0, 0, .06f),
            StatusBackingSize, ink);
        // A single renderer lets SDK setVisibility/setColor affect the entire
        // hand silhouette. Its existing collider remains the builder's box.
        PortArt.Skin(hold.gameObject, "PlungerCoopHoldHand",
            PortArt.Slab(0, -.12f, -.30f, .56f, .45f, .18f),
            PortArt.Slab(-.22f, .19f, -.30f, .12f, .34f, .18f),
            PortArt.Slab(-.07f, .24f, -.30f, .12f, .44f, .18f),
            PortArt.Slab(.08f, .22f, -.30f, .12f, .40f, .18f),
            PortArt.Slab(.23f, .16f, -.30f, .12f, .28f, .18f),
            PortArt.Slab(-.35f, -.12f, -.30f, .20f, .16f, .18f));
        hold.GetComponent<Renderer>().sharedMaterial = holdBlue;
        dock.GetComponent<Renderer>().sharedMaterial = landingGreen;
        socketCue.GetComponent<Renderer>().sharedMaterial = launchOrange;
        foreach (int slot in new[] { 1, 2 })
        {
            Required(content, "CoopPanel" + slot).GetComponent<Renderer>().sharedMaterial =
                slot == 1 ? holdBlue : launchOrange;
            var label = Required(content, "CoopPanelLabel" + slot).GetComponent<TextMesh>();
            PlungerLaunchArt.ConfigureLabel(label, .019f, new Color(.025f, .045f, .06f));
            label.text = "P" + slot + " SWIPE\nTO RESUME";
        }
        var dormant = PortBuildCommon.Material("PlungerCoopDormantSocket", new Color(.28f, .32f, .37f));
        dormant.SetFloat("_UseVertexColor", 1);
        dormant.EnableKeyword("_USE_VERTEX_COLOR");
        for (int i = 0; i < 5; i++)
        {
            var visual = Required(content, "Anchor_" + i).Find("SocketVisual");
            bool active = i % 2 == 0;
            foreach (var text in visual.GetComponentsInChildren<TextMesh>())
                text.text = active ? "STAGE " + (i / 2 + 1) : "OFFLINE";
            if (!active)
                foreach (var filter in visual.GetComponentsInChildren<MeshFilter>())
                    filter.GetComponent<Renderer>().sharedMaterial = dormant;
        }
        foreach (float checkpoint in new[] { 18f, 34f })
        {
            PlungerLaunchArt.InstructionBoard(art, "CoopHoldReminder" + checkpoint,
                new Vector3(-4.25f, 1.72f, checkpoint + 1.4f), -90, "HOLD ROLE",
                "KEEP RIGHT HAND ON BLUE PAD\nUNTIL YOUR PARTNER LANDS\nTHEN MEET AT THE GREEN DOCK", ink);
            PlungerLaunchArt.InstructionBoard(art, "CoopLaunchReminder" + checkpoint,
                new Vector3(4.25f, 1.72f, checkpoint + 1.4f), 90, "LAUNCH ROLE",
                "FLICK RIGHT HAND AT LIT SOCKET\nPULL BACK MORE THAN 27 CM\nWAIT FOR YOUR PARTNER AT THE DOCK", ink);
            PlungerLaunchArt.Box(art, "CoopCheckpointHeader" + checkpoint,
                new Vector3(0, 3.60f, checkpoint + 2), new Vector3(4.6f, .85f, .08f), ink);
            PlungerLaunchArt.Label(art, "CoopCheckpointLabel" + checkpoint,
                "SHARED CHECKPOINT\nSWAP HOLD AND LAUNCH ROLES",
                new Vector3(0, 3.60f, checkpoint + 1.949f), .039f, Color.white);
        }
    }

    private static Transform Required(Transform content, string name) =>
        content.Find(name) ?? throw new InvalidOperationException("Missing cooperative Plunger node " + name);

    private static void SetBoard(Transform board, string title, string body, Color color)
    {
        if (board == null) throw new InvalidOperationException("Missing base Plunger instruction board.");
        var header = board.Find("Title").GetComponent<TextMesh>();
        header.text = title;
        header.color = color;
        board.Find("Instruction").GetComponent<TextMesh>().text = body;
    }
}
