#if UNITY_EDITOR
using Autohand;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VRGame.GameHub;

/// <summary>모든 프로토타입을 고르는 첫 씬과 빌드 씬 순서를 구성한다.</summary>
public static class GameHubSceneBuilder
{
    private const string MenuPath = "Assets/Scenes/START GameHub.unity";
    private const string MaterialFolder = "Assets/Materials/GameHub";
    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/Game1 tang.unity",
        "Assets/Scenes/Game2 samu.unity",
        "Assets/Scenes/GAME3 tower.unity",
        "Assets/Scenes/GAME4 Mag.unity",
        "Assets/Scenes/GAME5 eho.unity",
        "Assets/Scenes/GAME6 hose.unity",
        "Assets/Scenes/GAME7 plunger.unity",
        "Assets/Scenes/GAME8 cart.unity",
        "Assets/Scenes/GAME9 squishy.unity",
        "Assets/Scenes/GAME10 fighter.unity"
    };
    private static readonly string[] Titles =
    {
        "01   SURVIVOR", "02   SAMURAI", "03   TOWER", "04   MAGNETIC", "05   ECHO",
        "06   HOSE CLEANER", "07   PLUNGER", "08   CART", "09   SQUISHY", "10   FIGHTING"
    };

    [MenuItem("Tools/Game Hub/Build Start Scene")]
    public static void Build()
    {
        MakeAssetsUtil.EnsureFolder(MaterialFolder);
        if (SceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveOpenScenes();
        Scene scene = File.Exists(MenuPath)
            ? EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeAssetsUtil.ClearPreviousBuild("MenuRig", "MenuPointers", "GameMenu", "EventSystem");
        BuildMenu();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, MenuPath);
        AssetDatabase.ImportAsset(MenuPath, ImportAssetOptions.ForceUpdate);
        RegisterBuildScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("[GameHub] START GameHub 씬 생성 완료. 빌드 첫 씬으로 등록했습니다.");
    }

    [MenuItem("Tools/Game Hub/Build Missing Game Scenes And Start")]
    public static void BuildMissingAndStart()
    {
        if (!File.Exists(ScenePaths[5])) HoseCleanerSceneBuilder.BuildGame();
        if (!File.Exists(ScenePaths[6])) PlungerSceneBuilder.BuildGame();
        Build();
    }

    private static void BuildMenu()
    {
        // 사용자가 씬에 추가한 XRPlayer를 그대로 사용한다. 카메라와 손을 새로 만들면
        // XR 추적과 Auto Hand 입력이 두 리그 사이에서 갈라진다.
        GameObject rig = GameObject.Find("XRPlayer");
        if (rig == null)
            rig = AutoHandRigFactory.Spawn("GameHub", "XRPlayer", Vector3.zero,
                disableBuiltinMovement: false, out _, out _);
        AutoHandPlayer player = rig.GetComponentInChildren<AutoHandPlayer>(true);
        if (player == null || player.headCamera == null || player.handLeft == null || player.handRight == null)
            throw new System.InvalidOperationException("[GameHub] XRPlayer의 AutoHandPlayer/카메라/양손을 찾을 수 없습니다.");

        Camera camera = player.headCamera;
        Transform leftHand = player.handLeft.transform;
        Transform rightHand = player.handRight.transform;
        Transform pointers = new GameObject("MenuPointers").transform;
        LineRenderer leftPointer = MakePointer(pointers, "LeftPointer", new Color(0.28f, 0.82f, 1f));
        LineRenderer rightPointer = MakePointer(pointers, "RightPointer", new Color(1f, 0.55f, 0.72f));

        var canvasGo = new GameObject("GameMenu", typeof(RectTransform), typeof(Canvas),
            typeof(GraphicRaycaster));
        RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        canvas.sortingOrder = 10;
        // 월드 캔버스 설정이 끝난 뒤 플레이어의 정면에 배치한다.
        canvasRect.sizeDelta = new Vector2(1600f, 1100f);
        canvasRect.localScale = Vector3.one * 0.001f;
        Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();
        canvasRect.rotation = Quaternion.LookRotation(-forward, Vector3.up);
        canvasRect.position = camera.transform.position + forward * 2f;

        Image background = MakeImage(canvasRect, "Panel", Vector2.zero,
            new Vector2(1600f, 1100f), new Color(0.055f, 0.075f, 0.13f, 0.97f));
        background.raycastTarget = false;
        MakeText(canvasRect, "Title", "SINGLE  /  GAME HUB", new Vector2(0f, 465f),
            new Vector2(1500f, 120f), 84, new Color(0.95f, 0.98f, 1f));
        MakeText(canvasRect, "Subtitle", "CHOOSE A VR PROTOTYPE", new Vector2(0f, 375f),
            new Vector2(1400f, 60f), 39, new Color(0.46f, 0.77f, 0.9f));

        var buttons = new Button[ScenePaths.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            int col = i / 5;
            int row = i % 5;
            Vector2 position = new Vector2(col == 0 ? -365f : 365f, 245f - row * 155f);
            bool available = File.Exists(ScenePaths[i]);
            Image image = MakeImage(canvasRect, "GameButton_" + (i + 1), position,
                new Vector2(700f, 130f), available
                    ? new Color(0.13f, 0.2f, 0.32f) : new Color(0.12f, 0.13f, 0.17f));
            Button button = image.gameObject.AddComponent<Button>();
            button.interactable = available;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.66f, 0.9f, 1f);
            colors.selectedColor = new Color(0.5f, 0.83f, 1f);
            colors.pressedColor = new Color(0.3f, 0.65f, 0.85f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.38f);
            button.colors = colors;
            MakeText(image.rectTransform, "Label", available ? Titles[i] : Titles[i] + "  (SOON)",
                Vector2.zero, new Vector2(660f, 120f), 46,
                available ? Color.white : new Color(0.58f, 0.61f, 0.68f));
            buttons[i] = button;
        }

        Text status = MakeText(canvasRect, "Help",
            "VR: POINT + TRIGGER   |   IN GAME: MENU BUTTON → POINT + TRIGGER",
            new Vector2(0f, -500f), new Vector2(1540f, 50f), 28,
            new Color(0.63f, 0.73f, 0.83f));

        var menu = canvasGo.AddComponent<GameHubMenu>();
        var so = new SerializedObject(menu);
        MakeAssetsUtil.SetObjectArray(so, "gameButtons", buttons);
        SerializedProperty paths = so.FindProperty("scenePaths");
        paths.arraySize = ScenePaths.Length;
        for (int i = 0; i < ScenePaths.Length; i++)
            paths.GetArrayElementAtIndex(i).stringValue = ScenePaths[i];
        MakeAssetsUtil.SetRef(so, "statusText", status);
        MakeAssetsUtil.SetRef(so, "playerCamera", camera);
        so.FindProperty("useTrackedRig").boolValue = true;
        MakeAssetsUtil.SetRef(so, "leftHand", leftHand);
        MakeAssetsUtil.SetRef(so, "rightHand", rightHand);
        MakeAssetsUtil.SetRef(so, "leftPointer", leftPointer);
        MakeAssetsUtil.SetRef(so, "rightPointer", rightPointer);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static LineRenderer MakePointer(Transform parent, string name, Color color)
    {
        Material handMaterial = MakeAssetsUtil.MakeMaterial(MaterialFolder, name + "Mat", color);
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit != null)
        {
            handMaterial.shader = unlit;
            handMaterial.SetColor("_BaseColor", color);
        }
        var pointerGo = new GameObject(name + "Pointer", typeof(LineRenderer));
        pointerGo.transform.SetParent(parent, false);
        LineRenderer pointer = pointerGo.GetComponent<LineRenderer>();
        pointer.positionCount = 2;
        pointer.startWidth = 0.012f;
        pointer.endWidth = 0.006f;
        pointer.useWorldSpace = true;
        pointer.alignment = LineAlignment.View;
        pointer.sharedMaterial = handMaterial;
        pointer.enabled = false;
        return pointer;
    }

    private static Image MakeImage(Transform parent, string name, Vector2 position,
        Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static Text MakeText(Transform parent, string name, string content,
        Vector2 position, Vector2 size, int fontSize, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text label = go.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = content;
        label.fontSize = fontSize;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    private static void RegisterBuildScenes()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        var seen = new HashSet<string>();
        scenes.Add(new EditorBuildSettingsScene(MenuPath, true));
        seen.Add(MenuPath);
        foreach (string path in ScenePaths)
            if (File.Exists(path) && seen.Add(path))
                scenes.Add(new EditorBuildSettingsScene(path, true));
        foreach (EditorBuildSettingsScene previous in EditorBuildSettings.scenes)
            if (seen.Add(previous.path)) scenes.Add(previous);
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
#endif
