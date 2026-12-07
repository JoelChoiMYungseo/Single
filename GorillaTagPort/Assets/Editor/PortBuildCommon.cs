using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>공식 SDK 씬 복제, 입장 문 보존, Luau 연결, Build Settings 등록을 공통 처리한다.</summary>
public static class PortBuildCommon
{
    public const string TemplateScene = "Assets/Scenes/MinimalExample.unity";
    public const string MaterialFolder = "Assets/Port/Materials";

    [Serializable]
    private sealed class MultiplayerSources
    {
        public string version;
        public int maxPlayers;
        public MultiplayerMap[] maps;
    }

    [Serializable]
    private sealed class MultiplayerMap
    {
        public string game;
        public string[] scripts;
    }

    private static MultiplayerSources ReadMultiplayerSources() => JsonUtility.FromJson<MultiplayerSources>(
        File.ReadAllText(Path.Combine(Application.dataPath, "Port/MultiplayerSources.json")));

    public static int MultiplayerPlayerLimit => ReadMultiplayerSources().maxPlayers;

    public static Scene OpenOrCopyScene(string scenePath)
    {
        if (Application.unityVersion != "6000.1.9f1")
            throw new InvalidOperationException("맵 빌더는 SDK 기준 Unity 6000.1.9f1에서 실행하세요.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("열린 씬의 변경 사항을 먼저 저장하세요. 빌더가 씬을 전환합니다.");
        EnsureFolder("Assets", "Port");
        EnsureFolder("Assets/Port", "Materials");
        const string doorPath = "Assets/MapPrefabs/AccessDoorPlaceholder.prefab";
        AssetDatabase.ImportAsset(doorPath, ImportAssetOptions.ForceSynchronousImport);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(doorPath) == null)
            throw new InvalidOperationException($"공식 입장 문 프리팹을 읽지 못했습니다: {doorPath}");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null &&
            !AssetDatabase.CopyAsset(TemplateScene, scenePath))
            throw new InvalidOperationException($"공식 템플릿 씬을 복사하지 못했습니다: {scenePath}");
        return EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
    }

    public static Transform ResetContent(string contentName)
    {
        GameObject root = RequireMapRoot();
        bool hasDoor = false;
        if (root != null)
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == "AccessDoorPlaceholder") { hasDoor = true; break; }
        if (!hasDoor)
            throw new InvalidOperationException("공식 MapRoot 또는 AccessDoorPlaceholder가 없습니다.");
        Transform old = root.transform.Find(contentName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var content = new GameObject(contentName);
        content.transform.SetParent(root.transform, false);
        // Export relocates MapRoot to the Virtual Stump door. Luau reads this
        // marker to convert design coordinates to the loaded map's position.
        new GameObject("PortOrigin").transform.SetParent(content.transform, false);
        return content.transform;
    }

    public static void AttachLuau(string sourcePath, string assetPath, bool trial = false)
    {
        TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
        var updated = new TextAsset(ReadLuau(sourcePath, trial));
        if (asset == null)
        {
            AssetDatabase.CreateAsset(updated, assetPath);
            asset = AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
        }
        else
        {
            EditorUtility.CopySerialized(updated, asset);
            EditorUtility.SetDirty(asset);
            UnityEngine.Object.DestroyImmediate(updated);
        }
        if (asset == null) throw new InvalidOperationException($"Luau TextAsset 생성 실패: {assetPath}");

        MonoBehaviour descriptor = null;
        foreach (MonoBehaviour component in RequireMapRoot().GetComponents<MonoBehaviour>())
        {
            if (component != null && component.GetType().Name == "MapDescriptor")
            {
                descriptor = component;
                break;
            }
        }
        if (descriptor == null) throw new InvalidOperationException("공식 MapDescriptor가 없습니다.");
        var serialized = new SerializedObject(descriptor);
        SerializedProperty gamemode = serialized.FindProperty("CustomGamemode");
        if (gamemode == null) throw new InvalidOperationException("CustomGamemode 필드가 없습니다.");
        gamemode.objectReferenceValue = asset;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static string ReadLuau(string sourcePath, bool trial)
    {
        string project = Path.GetDirectoryName(Application.dataPath);
        string handHit = File.ReadAllText(Path.Combine(project, "Assets/Port/HandHit.txt"));
        string game = Path.GetFileNameWithoutExtension(sourcePath);
        if (game.EndsWith("Run", StringComparison.Ordinal)) game = game.Substring(0, game.Length - 3);
        MultiplayerSources sources = ReadMultiplayerSources();
        MultiplayerMap map = Array.Find(sources.maps, item => item.game == game);
        if (map != null)
        {
            var fragments = new List<string>
            {
                handHit,
                "build = \"" + sources.version.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"",
                File.ReadAllText(Path.Combine(Application.dataPath, "Port/MultiplayerCommon.txt"))
            };
            foreach (string script in map.scripts)
                fragments.Add(File.ReadAllText(Path.Combine(Application.dataPath, "Port", script)));
            return string.Join("\n", fragments);
        }
        string code = File.ReadAllText(Path.Combine(project, sourcePath));
        string sharedTrial = trial ? File.ReadAllText(Path.Combine(project, "Assets/Port/TrialCommon.txt")) + "\n" : "";
        return handHit + "\n" + sharedTrial + code + (trial ? "\nreportBoot(Trial.name)\n" : "");
    }


    public static void SaveAndRegister(Scene scene, string scenePath)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, scenePath))
            throw new IOException("맵 씬 저장 실패: " + scenePath);
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool found = false;
        for (int i = 0; i < scenes.Count; i++)
        {
            bool selected = scenes[i].path == scenePath;
            scenes[i] = new EditorBuildSettingsScene(scenes[i].path, selected);
            if (selected) found = true;
        }
        if (!found) scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
    }

    public static Material Material(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material result = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (result == null)
        {
            Shader shader = Shader.Find("GorillaTag/UberShader");
            if (shader == null) throw new InvalidOperationException("공식 UberShader를 찾지 못했습니다.");
            result = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(result, path);
        }
        result.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(result);
        return result;
    }

    public static GameObject Cube(Transform parent, string name, Vector3 position,
        Vector3 scale, Material material)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.localPosition = position;
        block.transform.localScale = scale;
        block.GetComponent<MeshRenderer>().sharedMaterial = material;
        return block;
    }

    public static void Text(Transform parent, string name, string value, Vector3 position, float scale = .2f)
    {
        var obj = new GameObject(name, typeof(TextMesh));
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = Vector3.one * scale;
        TextMesh text = obj.GetComponent<TextMesh>();
        text.text = value;
        text.fontSize = 48;
        text.anchor = TextAnchor.MiddleCenter;
        text.color = Color.white;
    }

    public static void HandPanel(Transform parent, Vector3 position, string suffix = "", string action = "HIT FOR NEXT LEVEL")
    {
        Material green = Material("HandPanel", new Color(.08f, .66f, .45f));
        GameObject panel = Cube(parent, "HandPanel" + suffix, position, new Vector3(.66f, .48f, .14f), green);
        UnityEngine.Object.DestroyImmediate(panel.GetComponent<Collider>());
        Text(parent, "HandPanelLabel" + suffix, action, position + new Vector3(0, 0, -.09f), .08f);
    }

    public static void TrialEntrance(Transform parent)
    {
        var tiles = new List<PortArt.Part>();
        for (int i = 0; i < 3; i++)
        {
            float z = 2.65f + i * .8f;
            tiles.Add(PortArt.Slab(-.29f, .018f, z, .68f, .02f, .16f, 27));
            tiles.Add(PortArt.Slab(.29f, .018f, z, .68f, .02f, .16f, -27));
        }
        PortArt.Scenery(parent, "EntryArrows", Material("HandPanel", new Color(.08f, .66f, .45f)), tiles);
        Text(parent, "EntryInstruction", "MOVE FORWARD TO START", new Vector3(0, 1.66f, 4), .14f);
        HandPanel(parent, new Vector3(0, -20, 4));
    }

    private static void EnsureFolder(string parent, string name)
    {
        string path = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
    }

    // Search only the active scene; additive scenes must not supply another map's root.
    private static GameObject RequireMapRoot()
    {
        GameObject found = null;
        foreach (GameObject candidate in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (candidate.name != "MapRoot") continue;
            if (found != null) throw new InvalidOperationException("활성 씬에 MapRoot가 두 개 이상 있습니다.");
            found = candidate;
        }
        if (found == null) throw new InvalidOperationException("활성 씬에 MapRoot가 없습니다.");
        return found;
    }
}
