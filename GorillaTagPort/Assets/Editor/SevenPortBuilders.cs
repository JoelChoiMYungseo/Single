using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the independent multiplayer maps and reapplies their authored environment art.
/// </summary>
public static class SevenPortBuilders
{
    private static readonly string[] Names =
        { "Survivor", "Samurai", "Echo", "HoseCleaner", "Plunger", "Squishy", "Fighting" };

    [MenuItem("Tools/Port Maps/Build Remaining Seven")]
    public static void BuildAll()
    {
        foreach (string name in Names)
        {
            if (name == "Samurai") BuildSamurai();
            else Build(name);
        }
        Debug.Log("[SevenPort] Seven local trials generated; Quest and multiplayer verification remain separate.");
    }

    public static void BuildSurvivor() => Build("Survivor");
    public static void BuildSamurai() => SamuraiPortBuilder.Build();
    public static void BuildEcho() => Build("Echo");
    public static void BuildHoseCleaner() => Build("HoseCleaner");
    public static void BuildPlunger() => Build("Plunger");
    public static void BuildSquishy() => Build("Squishy");
    public static void BuildFighting() => Build("Fighting");

    private static void Build(string name)
    {
        string path = "Assets/Scenes/" + name + "Port.unity";
        Scene scene = PortBuildCommon.OpenOrCopyScene(path);
        Transform content = PortBuildCommon.ResetContent(name + "PortContent");
        var palette = PortMapArt.Palette(name);
        Material ground = PortBuildCommon.Material(name + "Ground", palette.ground);
        Material accent = PortBuildCommon.Material(name + "Accent", palette.accent);
        Material goal = PortBuildCommon.Material(name + "Goal", new Color(.19f, .75f, .51f));
        PortBuildCommon.Cube(content, "Entry", new Vector3(0, -.25f, 3), new Vector3(6, .5f, 6), ground);
        bool arena = name == "Survivor" || name == "Squishy" || name == "Fighting";
        if (arena)
        {
            PortBuildCommon.Cube(content, "ArenaFloor", new Vector3(0, -.25f, 16), new Vector3(28, .5f, 28), ground);
            for (int i = 0; i < 4; i++)
                PortBuildCommon.Cube(content, "ArenaPost_" + i,
                    new Vector3(i < 2 ? -13 : 13, 2, i % 2 == 0 ? 3 : 29),
                    new Vector3(.6f, 4, .6f), accent);
        }
        else
        {
            PortBuildCommon.Cube(content, "CourseFloor", new Vector3(0, -.25f, 27), new Vector3(8, .5f, 50), ground);
            for (int i = 0; i < 5; i++)
            {
                float side = i % 2 == 0 ? -2.5f : 2.5f;
                float z = 12 + i * 8;
                GameObject target = name switch
                {
                    "Echo" => PortBuildCommon.Cube(content, "SoundCover_" + i, new Vector3(side, 1.1f, z), new Vector3(2, 2.2f, 2), accent),
                    "HoseCleaner" => PortBuildCommon.Cube(content, "DirtTarget_" + i, new Vector3(side, 1, z), new Vector3(2, 2, .4f), accent),
                    "Plunger" => PortBuildCommon.Cube(content, "Anchor_" + i, new Vector3(side, 1.5f, z), new Vector3(1.5f, 3, 1.5f), accent),
                    _ => throw new ArgumentException("Unknown course " + name)
                };
                PortMapArt.Target(target, name);
            }
            PortBuildCommon.Cube(content, "GoalPad", new Vector3(0, -.1f, 51), new Vector3(7, .3f, 6), goal);
        }
        // Explicit visible targets replace the empty grabbable placeholder.
        // These trials use local controller input, not networked Grabbable Entities.
        if (name == "Survivor" || name == "Squishy")
            for (int i = 1; i <= 8; i++)
            {
                GameObject enemy = PortBuildCommon.Cube(content, "Enemy_" + i,
                    new Vector3(i % 2 == 0 ? -10 : 10, 1, 10 + i * 2), Vector3.one, accent);
                UnityEngine.Object.DestroyImmediate(enemy.GetComponent<Collider>());
                PortMapArt.Character(enemy, name);
            }
        if (name == "Squishy")
        {
            GameObject ally = PortBuildCommon.Cube(content, "Ally", new Vector3(0, 1, 7),
                Vector3.one * .5f, goal);
            UnityEngine.Object.DestroyImmediate(ally.GetComponent<Collider>());
            PortMapArt.Character(ally, name, ally: true);
            PortBuildCommon.Cube(content, "Battlefield", new Vector3(0,-.08f,18),new Vector3(18,.1f,18),goal);
        }
        if (name == "Echo" || name == "Fighting")
        {
            GameObject enemy = PortBuildCommon.Cube(content, "Opponent", new Vector3(0,1,14),
                new Vector3(.7f,1.6f,.7f),accent);
            UnityEngine.Object.DestroyImmediate(enemy.GetComponent<Collider>());
            PortMapArt.Character(enemy, name);
        }
        if (name == "HoseCleaner" || name == "Plunger")
        {
            GameObject marker=PortBuildCommon.Cube(content,"AimMarker",Vector3.zero,Vector3.one*.12f,goal);
            UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
            PortArt.Skin(marker, "AimOrb", PortArt.Orb(0,0,0,1,1,1));
        }
        PortBuildCommon.Text(content, name + "Status", name.ToUpperInvariant() + "  |  PROTOTYPE", new Vector3(0, 2.2f, 5));
        PortBuildCommon.TrialEntrance(content);
        PortMapArt.DressCourse(content, name);
        switch (name)
        {
            case "Survivor": SurvivorArenaArt.Apply(content); break;
            case "Echo": EchoEscapeArt.Apply(content); break;
            case "HoseCleaner": HoseCleanerWashBay.Apply(content); break;
            case "Plunger": PlungerLaunchArt.Apply(content); break;
            case "Squishy": SquishySquadArt.Apply(content); break;
            case "Fighting": FightingTrainingArt.Apply(content); break;
        }
        PortBuildCommon.AttachLuau("Assets/Port/" + name + "Run.txt", "Assets/Port/" + name + "Run.asset");
        PortBuildCommon.SaveAndRegister(scene, path);
        Debug.Log("[SevenPort] " + name + " scene generated.");
    }

}
