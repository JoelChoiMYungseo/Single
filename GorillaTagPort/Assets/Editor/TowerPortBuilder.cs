using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>GAME3 Tower의 등반 코스를 공식 맵 SDK 씬으로 구성한다.</summary>
public static class TowerPortBuilder
{
    private const string ScenePath = "Assets/Scenes/TowerPort.unity";
    private const string ScriptPath = "Assets/Port/TowerRun.txt";
    private const string ScriptAssetPath = "Assets/Port/TowerRun.asset";

    [MenuItem("Tools/Tower Port/Build Map")]
    public static void Build()
    {
        Scene scene = PortBuildCommon.OpenOrCopyScene(ScenePath);
        Transform content = PortBuildCommon.ResetContent("TowerPortContent");
        Material stone = PortBuildCommon.Material("TowerStone", new Color(0.36f, 0.50f, 0.59f));
        Material step = PortBuildCommon.Material("TowerStep", new Color(0.74f, 0.57f, 0.35f));
        Material goal = PortBuildCommon.Material("TowerGoal", new Color(0.18f, 0.82f, 0.62f));

        // 입장 문을 가리지 않도록 코스를 문 앞쪽으로 떨어뜨린다.
        PortBuildCommon.Cube(content, "EntryBridge", new Vector3(0f, -0.25f, 2.5f),
            new Vector3(2.8f, 0.5f, 5f), stone);
        PortBuildCommon.Cube(content, "StartGround", new Vector3(0f, -0.25f, 6f),
            new Vector3(7f, 0.5f, 5f), stone);

        // Quest에 가벼운 20단 코스. 층간 높이 0.65m.
        Vector2[] corners =
        {
            new Vector2(-0.85f, 5.25f), new Vector2(0.85f, 5.25f),
            new Vector2(0.85f, 6.75f), new Vector2(-0.85f, 6.75f)
        };
        for (int i = 0; i < 20; i++)
        {
            Vector2 position = corners[i % corners.Length];
            PortBuildCommon.Cube(content, $"Step_{i + 1:00}",
                new Vector3(position.x, 0.65f * (i + 1) - 0.16f, position.y),
                new Vector3(1.8f, 0.32f, 1.8f), i % 4 == 3 ? stone : step);
        }
        PortBuildCommon.Cube(content, "GoalPlatform", new Vector3(0f, 13.3f, 6f),
            new Vector3(3.5f, 0.4f, 3.5f), goal);
        PortBuildCommon.Text(content, "TowerStatus", "TOWER RACE | 2-4 PLAYERS | ENTER START PAD",
            new Vector3(0f, 2.4f, 4.1f));
        PortBuildCommon.HandPanel(content, new Vector3(0, 14.7f, 6.8f), "_L1", "NEXT TOWER AFTER RACE");

        // Independent courses: 20/24/28 steps.
        for (int level = 2; level <= 3; level++)
        {
            float x = (level - 1) * 12f;
            int count = 20 + (level - 1) * 4;
            float width = level == 2 ? 1.6f : 1.4f;
            PortBuildCommon.Cube(content, "StartGround_L" + level,
                new Vector3(x, -.25f, 6), new Vector3(7, .5f, 8), stone);
            for (int i = 0; i < count; i++)
            {
                Vector2 corner = corners[i % corners.Length];
                PortBuildCommon.Cube(content, "L" + level + "_Step_" + i,
                    new Vector3(x + corner.x, .65f * (i + 1) - .16f, corner.y),
                    new Vector3(width, .32f, width), step);
            }
            float top = .65f * count + .3f;
            PortBuildCommon.Cube(content, "GoalPlatform_L" + level,
                new Vector3(x, top, 6), new Vector3(3.5f, .4f, 3.5f), goal);
            PortBuildCommon.Text(content, "TowerStatus_L" + level,
                "TOWER LEVEL " + level, new Vector3(x, 2.4f, 4.1f));
            if (level == 2)
                PortBuildCommon.HandPanel(content, new Vector3(x, top + 1.4f, 6.8f), "_L2", "NEXT TOWER AFTER RACE");
        }

        TowerClimbArt.Apply(content);
        // Art styles the signs first. Apply the race instructions afterwards.
        for (int level = 1; level <= 3; level++)
        {
            string suffix = level == 1 ? "" : "_L" + level;
            content.Find("TowerStatus" + suffix).GetComponent<TextMesh>().text =
                "TOWER RACE\n2-4 PLAYERS\nENTER START PAD";
            if (level < 3)
                content.Find("HandPanelLabel_L" + level).GetComponent<TextMesh>().text =
                    "NEXT TOWER\nAFTER RACE";
        }
        PortBuildCommon.AttachLuau(ScriptPath, ScriptAssetPath);
        PortBuildCommon.SaveAndRegister(scene, ScenePath);
        Debug.Log("[TowerPort] 공식 SDK 씬과 Luau 연결 완료.");
    }
}
