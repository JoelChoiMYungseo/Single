using UnityEditor;
using UnityEngine;

/// <summary>구현된 맵을 코드에서 일괄 재생성한다. 각 빌더는 독립 Export 씬을 만든다.</summary>
public static class PortSuiteBuilder
{
    [MenuItem("Tools/Port Maps/Build Implemented Maps")]
    public static void BuildImplementedMaps()
    {
        SevenPortBuilders.BuildAll();
        MagneticPortBuilder.Build();
        CartPortBuilder.Build();
        TowerPortBuilder.Build(); // 빌드 후 Tower를 Export 대상으로 선택한다.
        Debug.Log("[PortSuite] 열 개 시험 씬을 재생성했습니다. 플레이 기능 및 Export 검증은 별도입니다.");
    }
}
