#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>빌드에 등록된 모든 게임 씬의 누락된 스크립트와 깨진 오브젝트 참조를 검사한다.</summary>
public static class GameSceneValidator
{
    [MenuItem("Tools/Validation/Validate All Game Scenes")]
    public static void ValidateAll()
    {
        Scene original = SceneManager.GetActiveScene();
        if (original.isDirty)
        {
            Debug.LogError("[SceneValidation] 현재 씬에 저장되지 않은 변경이 있습니다. 저장한 뒤 다시 실행하세요.");
            return;
        }

        string originalPath = original.path;
        var failures = new List<string>();
        int checkedScenes = 0;
        var seen = new HashSet<string>();
        try
        {
            foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
            {
                if (!entry.enabled || !seen.Add(entry.path)) continue;
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(entry.path) == null)
                {
                    failures.Add($"{entry.path}: 씬 파일 없음");
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                checkedScenes++;
                int missingScripts = 0;
                int brokenReferences = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    {
                        missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject);
                        foreach (MonoBehaviour component in child.GetComponents<MonoBehaviour>())
                        {
                            if (component == null) continue;
                            var serialized = new SerializedObject(component);
                            SerializedProperty property = serialized.GetIterator();
                            while (property.NextVisible(true))
                            {
                                if (property.propertyType == SerializedPropertyType.ObjectReference &&
                                    property.objectReferenceValue == null &&
                                    property.objectReferenceInstanceIDValue != 0)
                                    brokenReferences++;
                            }
                        }
                    }
                }
                if (missingScripts > 0 || brokenReferences > 0)
                    failures.Add($"{entry.path}: Missing Script {missingScripts}, 깨진 참조 {brokenReferences}");
                else
                    Debug.Log($"[SceneValidation] OK {entry.path}");
            }
        }
        catch (System.Exception exception)
        {
            failures.Add("검사 중 예외: " + exception);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalPath))
                EditorSceneManager.OpenScene(originalPath, OpenSceneMode.Single);
        }

        if (failures.Count == 0)
            Debug.Log($"[SceneValidation] 완료: {checkedScenes}개 씬에서 누락된 스크립트/참조 없음.");
        else
            Debug.LogError($"[SceneValidation] {checkedScenes}개 검사, 문제 {failures.Count}건:\n" +
                           string.Join("\n", failures));
    }
}
#endif
