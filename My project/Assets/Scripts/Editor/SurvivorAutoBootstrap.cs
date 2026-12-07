#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>GAME1 씬이 없는 최초 설치에만 씬을 생성한다.
/// 기존 씬은 사용자가 명시적으로 Build Game을 선택한 경우에만 재구성한다.</summary>
public static class SurvivorAutoBootstrap
{
    private const string DoneKey = "VRGame.Survivor.AutoBootstrapDone.v1";
    private const string ScenePath = "Assets/Scenes/Game1 tang.unity";

    [InitializeOnLoadMethod]
    private static void OnLoad()
    {
        if (EditorPrefs.GetBool(DoneKey, false) || File.Exists(ScenePath))
        {
            return;
        }

        // 도메인 리로드 도중에는 에셋 데이터베이스가 아직 준비되지 않았을 수 있다. 한 틱 미룬다.
        EditorApplication.delayCall += RunOnce;
    }

    private static void RunOnce()
    {
        if (EditorPrefs.GetBool(DoneKey, false) || File.Exists(ScenePath))
        {
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            // 플레이 중이거나 아직 컴파일 중이면 씬을 건드리지 않는다. 다음 로드 때 다시 시도한다.
            return;
        }

        try
        {
            SurvivorSceneBuilder.BuildGame();
            if (!File.Exists(ScenePath))
                throw new System.InvalidOperationException($"씬 생성 후에도 {ScenePath}를 찾을 수 없습니다.");
            EditorPrefs.SetBool(DoneKey, true);
            Debug.Log("[Survivor] 자동 구성 완료 — ▶ Play 를 누르고 WASD 로 이동하세요.");
        }
        catch (System.Exception exception)
        {
            // 도메인 리로드 중 예외가 새어나가면 에디터 초기화가 깨진다. 로그로만 남긴다.
            Debug.LogError($"[Survivor] 자동 구성 실패: {exception}");
        }
    }

    [MenuItem("Tools/Survivor/Reset Auto Bootstrap Flag")]
    private static void ResetFlag()
    {
        EditorPrefs.DeleteKey(DoneKey);
        Debug.Log("[Survivor] 부트스트랩 플래그를 초기화했습니다. GAME1 씬이 없을 때만 다음 스크립트 리로드에서 구성됩니다.");
    }
}
#endif
