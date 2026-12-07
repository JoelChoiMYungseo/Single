using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>GAME4의 자력 이동을 SDK 중력 구역 코스로 재구성한 첫 실행 가능한 단계.</summary>
public static class MagneticPortBuilder
{
    private const string ScenePath = "Assets/Scenes/MagneticPort.unity";

    [MenuItem("Tools/Magnetic Port/Build Map")]
    public static void Build()
    {
        Scene scene = PortBuildCommon.OpenOrCopyScene(ScenePath);
        Transform content = PortBuildCommon.ResetContent("MagneticPortContent");
        Material floor = PortBuildCommon.Material("MagneticFloor", new Color(0.18f, 0.25f, 0.35f));
        Material blue = PortBuildCommon.Material("MagneticBlue", new Color(0.12f, 0.61f, 0.88f));
        Material red = PortBuildCommon.Material("MagneticRed", new Color(0.89f, 0.27f, 0.31f));
        PortBuildCommon.Cube(content, "StartPad", new Vector3(0, -0.25f, 5), new Vector3(8, .5f, 10), floor);
        PortBuildCommon.Cube(content, "Runway", new Vector3(0, -0.25f, 30), new Vector3(8, .5f, 42), floor);
        PortBuildCommon.Cube(content, "GoalPad", new Vector3(0, -0.25f, 55), new Vector3(8, .5f, 10), blue);
        for (int i = 0; i < 3; i++)
        {
            float z = 18 + i * 13;
            PortBuildCommon.Cube(content, "MetalGate_" + i, new Vector3(i % 2 == 0 ? -2.5f : 2.5f, 1.2f, z), new Vector3(1, 2.4f, 5), i % 2 == 0 ? blue : red);
            AddGravityZone(content, "GravityZone_" + i, new Vector3(0, 2, z), i == 1 ? -3f : -6f);
        }
        PortBuildCommon.Text(content, "MagneticStatus", "MAGNETIC RUN", new Vector3(0, 2.3f, 5));
        PortBuildCommon.TrialEntrance(content);
        PortBuildCommon.Text(content, "MagneticGoal", "GOAL", new Vector3(0, 2.2f, 55));
        MagneticRunArt.Dress(content);
        PortBuildCommon.AttachLuau("Assets/Port/MagneticRun.txt", "Assets/Port/MagneticRun.asset", false);
        PortBuildCommon.SaveAndRegister(scene, ScenePath);
        Debug.Log("[MagneticPort] 양손 자력 및 3단계 과제 생성. Quest 조작 검증 필요.");
    }

    private static void AddGravityZone(Transform parent, string name, Vector3 position, float strength)
    {
        Type type = TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(t => t.Name == "BasicGravityZoneSettings");
        if (type == null) throw new InvalidOperationException("SDK BasicGravityZoneSettings를 찾지 못했습니다.");
        var zone = new GameObject(name);
        zone.transform.SetParent(parent, false);
        zone.transform.localPosition = position;
        // Negative strength pulls opposite the zone's up axis. Keep the
        // default up direction to reduce gravity without flipping the player.
        var trigger = zone.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(8, 6, 8);
        var component = zone.AddComponent(type);
        var settings = new SerializedObject(component);
        SerializedProperty gravity = settings.FindProperty("gravityStrength");
        if (gravity == null)
            throw new InvalidOperationException("SDK gravityStrength 필드가 변경됐습니다. 중력 설정을 확인하세요.");
        gravity.floatValue = strength;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }
}
