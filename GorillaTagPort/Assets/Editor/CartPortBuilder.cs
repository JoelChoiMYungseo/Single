using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>GAME8 Cart를 공식 Hoverboard 유즈맵 메커닉으로 재해석한 시험 맵.</summary>
public static class CartPortBuilder
{
    private const string ScenePath = "Assets/Scenes/CartPort.unity";
    private const string AreaPrefab = "Assets/MapPrefabs/HoverboardArea.prefab";
    private const string DispenserPrefab = "Assets/MapPrefabs/HoverboardDispenser.prefab";

    [MenuItem("Tools/Cart Port/Build Map")]
    public static void Build()
    {
        Scene scene = PortBuildCommon.OpenOrCopyScene(ScenePath);
        Transform content = PortBuildCommon.ResetContent("CartPortContent");
        Material track = PortBuildCommon.Material("CartTrack", new Color(0.28f, 0.43f, 0.57f));
        Material rail = PortBuildCommon.Material("CartRail", new Color(0.79f, 0.51f, 0.23f));
        Material finish = PortBuildCommon.Material("CartFinish", new Color(0.14f, 0.75f, 0.54f));

        // 입장 문에서 시작 패드로 올라간 뒤 공식 보드를 가져가 내리막을 달린다.
        PortBuildCommon.Cube(content, "EntryPad", new Vector3(0f, -0.25f, 3f),
            new Vector3(6f, 0.5f, 6f), track);
        GameObject slope = PortBuildCommon.Cube(content, "DownhillTrack",
            new Vector3(0f, 4f, 35f), new Vector3(6f, 0.35f, 61f), track);
        slope.transform.localRotation = Quaternion.Euler(7.5f, 0f, 0f);
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject wall = PortBuildCommon.Cube(content, side < 0 ? "LeftRail" : "RightRail",
                new Vector3(side * 3.1f, 4.6f, 35f), new Vector3(0.35f, 1.1f, 61f), rail);
            wall.transform.localRotation = slope.transform.localRotation;
        }
        PortBuildCommon.Cube(content, "FinishPad", new Vector3(0f, -0.2f, 68f),
            new Vector3(10f, 0.4f, 12f), finish);
        PortBuildCommon.Text(content, "CartStatus", "HOVERBOARD DOWNHILL",
            new Vector3(0f, 2.2f, 5f));
        PortBuildCommon.Text(content, "FinishSign", "FINISH", new Vector3(0f, 1.7f, 67f));
        PortBuildCommon.TrialEntrance(content);

        GameObject areaAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AreaPrefab);
        GameObject dispenserAsset = AssetDatabase.LoadAssetAtPath<GameObject>(DispenserPrefab);
        if (areaAsset == null || dispenserAsset == null)
            throw new InvalidOperationException("공식 Hoverboard Area/Dispenser 프리팹이 없습니다.");
        GameObject area = (GameObject)PrefabUtility.InstantiatePrefab(areaAsset, scene);
        area.transform.SetParent(content, false);
        area.transform.localPosition = new Vector3(0f, 4f, 35f);
        BoxCollider areaCollider = area.GetComponent<BoxCollider>();
        if (areaCollider == null || !areaCollider.isTrigger)
            throw new InvalidOperationException("공식 Hoverboard Area 트리거가 없습니다.");
        areaCollider.size = new Vector3(12f, 18f, 85f);

        for (int slot = 1; slot <= 4; slot++)
        {
            float z = 6f;
            float x = -2.1f + (slot - 1) * 1.4f;
            var start = new GameObject("CartStart_" + slot);
            start.transform.SetParent(content, false);
            start.transform.localPosition = new Vector3(x, 5f - (z - 35f) * .13165f, z);
            PortBuildCommon.Text(content, "CartSlot_" + slot, "SLOT " + slot,
                start.transform.localPosition + new Vector3(0, .8f, .7f), .12f);
            Vector3 readyPosition = start.transform.localPosition + new Vector3(0, .2f, 1f);
            GameObject readyPanel = PortBuildCommon.Cube(content, "CartReady_" + slot,
                readyPosition, new Vector3(.6f, .4f, .1f), finish);
            readyPanel.GetComponent<BoxCollider>().isTrigger = true;
            PortBuildCommon.Text(content, "CartReadyLabel_" + slot, "HIT TO READY",
                readyPosition + new Vector3(0, .35f, -.06f), .09f);
            GameObject dispenser = (GameObject)PrefabUtility.InstantiatePrefab(dispenserAsset, scene);
            dispenser.name = slot == 1 ? "HoverboardDispenser" : "HoverboardDispenser_" + slot;
            dispenser.transform.SetParent(content, false);
            float boardZ = slot <= 2 ? 7.7f : 10.7f;
            float boardX = slot % 2 == 1 ? -1.4f : 1.4f;
            dispenser.transform.localPosition = new Vector3(boardX, 4.9f - (boardZ - 35f) * .13165f, boardZ);
        }

        for (int i=1; i<=3; i++)
        {
            float z=20+(i-1)*20;
            float x=i%2==1 ? -1.4f : 1.4f;
            float y=4-(z-35)*.13165f;
            PortBuildCommon.Text(content,"Checkpoint_"+i,"GATE "+i,
                new Vector3(x,y+2.6f,z));
        }
        PortBuildCommon.Text(content,"CartTopTutorial","TAKE BOARD - HIT READY PANEL - GATES 1 / 2 / 3",
            new Vector3(0,10.5f,8));
        CartDownhillArt.Apply(content);
        PortBuildCommon.AttachLuau("Assets/Port/CartRun.txt", "Assets/Port/CartRun.asset", false);
        PortBuildCommon.SaveAndRegister(scene, ScenePath);
        Debug.Log("[CartPort] 공식 Hoverboard 내리막 씬과 Luau 연결 완료.");
    }
}

