#if UNITY_EDITOR
using System.IO;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRGame.Fighting;

/// <summary>로컬/LAN 1v1 전투 검증용 씬과 네트워크 플레이어 프리팹을 만든다.</summary>
public static class FightingSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/GAME10 fighter.unity";
    private const string AssetFolder = "Assets/Prefabs/Fighting";
    private const string MaterialFolder = "Assets/Materials/Fighting";
    private const string PlayerPrefabPath = AssetFolder + "/FighterPlayer.prefab";

    [MenuItem("Tools/Fighting/Build Demo Scene")]
    public static void BuildScene()
    {
        MakeAssetsUtil.EnsureFolder(AssetFolder);
        MakeAssetsUtil.EnsureFolder(MaterialFolder);
        if (SceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveOpenScenes();
        Scene scene = File.Exists(ScenePath)
            ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
            : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        MakeAssetsUtil.RemoveDefaultCamera();
        MakeAssetsUtil.ClearPreviousBuild("ArenaFloor", "Directional Light", "FightingNetwork", "HitstopManager");
        GameObject fighterPrefab = BuildFighterPrefab();
        BuildArena();
        BuildNetwork(fighterPrefab);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[Fighting] GAME10 씬 생성 완료. Play → HOST, 두 번째 실행 창에서 CLIENT.");
    }

    [MenuItem("Tools/Fighting/Build Windows Test Client")]
    public static void BuildWindowsClient()
    {
        if (!File.Exists(ScenePath)) BuildScene();
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string output = Path.Combine(projectRoot, "Builds", "Fighting", "FightingClient.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.InvalidOperationException("Fighting client build failed: " + report.summary.result);
        Debug.Log("[Fighting] Windows client: " + output);
    }

    private static void BuildArena()
    {
        Material floorMat = MakeAssetsUtil.MakeMaterial(MaterialFolder, "ArenaFloor", new Color(0.08f, 0.08f, 0.12f));
        Material lineMat = MakeAssetsUtil.MakeMaterial(MaterialFolder, "CenterLine", new Color(1f, 0.42f, 0.15f));
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "ArenaFloor";
        floor.transform.position = new Vector3(0f, -0.15f, 0f);
        floor.transform.localScale = new Vector3(8f, 0.3f, 6f);
        floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

        GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.name = "CenterLine";
        line.transform.SetParent(floor.transform, false);
        line.transform.localPosition = new Vector3(0f, 0.52f, 0f);
        line.transform.localScale = new Vector3(0.02f, 0.01f, 3f);
        line.GetComponent<MeshRenderer>().sharedMaterial = lineMat;
        Object.DestroyImmediate(line.GetComponent<Collider>());

        Light light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.6f;
        light.transform.rotation = Quaternion.Euler(45f, -25f, 0f);
    }

    private static GameObject BuildFighterPrefab()
    {
        Material bodyMat = MakeAssetsUtil.MakeMaterial(MaterialFolder, "FighterBody", new Color(0.12f, 0.62f, 0.87f));
        Material fistMat = MakeAssetsUtil.MakeMaterial(MaterialFolder, "FighterFist", new Color(1f, 0.45f, 0.15f));
        var root = new GameObject("FighterPlayer");
        root.AddComponent<NetworkObject>();
        Rigidbody body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        Transform head = new GameObject("Head").transform;
        head.SetParent(root.transform, false);
        head.localPosition = new Vector3(0f, 1.65f, 0f);
        SphereCollider headBox = head.gameObject.AddComponent<SphereCollider>();
        headBox.radius = 0.18f;
        headBox.isTrigger = true;
        Camera camera = head.gameObject.AddComponent<Camera>();
        camera.tag = "MainCamera";
        AudioListener listener = head.gameObject.AddComponent<AudioListener>();
        Renderer headVisual = AddVisual(head, PrimitiveType.Sphere, Vector3.zero,
            new Vector3(0.35f, 0.35f, 0.35f), bodyMat);

        Transform torso = new GameObject("Torso").transform;
        torso.SetParent(root.transform, false);
        torso.localPosition = new Vector3(0f, 1.05f, 0f);
        CapsuleCollider torsoBox = torso.gameObject.AddComponent<CapsuleCollider>();
        torsoBox.height = 0.85f;
        torsoBox.radius = 0.29f;
        torsoBox.isTrigger = true;
        AddVisual(torso, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.5f, 0.42f, 0.4f), bodyMat);

        BuildHand(root.transform, "LeftHand", -0.32f, fistMat,
            out Transform leftHand, out Collider leftArm, out Collider leftFist);
        BuildHand(root.transform, "RightHand", 0.32f, fistMat,
            out Transform rightHand, out Collider rightArm, out Collider rightFist);

        BlockStunHandler block = root.AddComponent<BlockStunHandler>();
        var fighter = root.AddComponent<FighterHitboxSync>();
        var fighterSo = new SerializedObject(fighter);
        MakeAssetsUtil.SetRef(fighterSo, "head", head);
        MakeAssetsUtil.SetRef(fighterSo, "leftHand", leftHand);
        MakeAssetsUtil.SetRef(fighterSo, "rightHand", rightHand);
        MakeAssetsUtil.SetRef(fighterSo, "headHurtbox", headBox);
        MakeAssetsUtil.SetRef(fighterSo, "torsoHurtbox", torsoBox);
        MakeAssetsUtil.SetRef(fighterSo, "leftArmBlock", leftArm);
        MakeAssetsUtil.SetRef(fighterSo, "rightArmBlock", rightArm);
        MakeAssetsUtil.SetRef(fighterSo, "leftFist", leftFist);
        MakeAssetsUtil.SetRef(fighterSo, "rightFist", rightFist);
        MakeAssetsUtil.SetRef(fighterSo, "blockStun", block);
        MakeAssetsUtil.SetObjectArray(fighterSo, "ownerOnlyTracking", new Object[] { camera, listener });
        MakeAssetsUtil.SetObjectArray(fighterSo, "physicsBodiesToFreeze", new Object[] { body });
        fighterSo.ApplyModifiedPropertiesWithoutUndo();

        var input = root.AddComponent<FighterDemoInput>();
        var inputSo = new SerializedObject(input);
        MakeAssetsUtil.SetRef(inputSo, "head", head);
        MakeAssetsUtil.SetRef(inputSo, "leftHand", leftHand);
        MakeAssetsUtil.SetRef(inputSo, "rightHand", rightHand);
        MakeAssetsUtil.SetRef(inputSo, "ownerCamera", camera);
        MakeAssetsUtil.SetRef(inputSo, "ownerAudioListener", listener);
        MakeAssetsUtil.SetRef(inputSo, "headVisual", headVisual);
        inputSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void BuildHand(Transform root, string name, float x, Material material,
        out Transform hand, out Collider arm, out Collider fist)
    {
        hand = new GameObject(name).transform;
        hand.SetParent(root, false);
        hand.localPosition = new Vector3(x, 1.25f, 0.48f);
        SphereCollider armCollider = hand.gameObject.AddComponent<SphereCollider>();
        armCollider.center = new Vector3(0f, -0.10f, -0.12f);
        armCollider.radius = 0.20f;
        armCollider.isTrigger = true;
        arm = armCollider;

        GameObject fistGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fistGo.name = "Fist";
        fistGo.transform.SetParent(hand, false);
        fistGo.transform.localPosition = new Vector3(0f, 0f, 0.11f);
        fistGo.transform.localScale = Vector3.one * 0.24f;
        fistGo.GetComponent<MeshRenderer>().sharedMaterial = material;
        SphereCollider fistCollider = fistGo.GetComponent<SphereCollider>();
        fistCollider.isTrigger = true;
        fist = fistCollider;
    }

    private static Renderer AddVisual(Transform parent, PrimitiveType primitive, Vector3 position,
        Vector3 scale, Material material)
    {
        GameObject visual = GameObject.CreatePrimitive(primitive);
        visual.name = "Visual";
        visual.transform.SetParent(parent, false);
        visual.transform.localPosition = position;
        visual.transform.localScale = scale;
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        Renderer renderer = visual.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    private static void BuildNetwork(GameObject playerPrefab)
    {
        var networkGo = new GameObject("FightingNetwork");
        UnityTransport transport = networkGo.AddComponent<UnityTransport>();
        NetworkManager manager = networkGo.AddComponent<NetworkManager>();
        manager.NetworkConfig.NetworkTransport = transport;
        manager.NetworkConfig.PlayerPrefab = playerPrefab;
        var launcher = networkGo.AddComponent<FighterDemoLauncher>();
        var so = new SerializedObject(launcher);
        MakeAssetsUtil.SetRef(so, "manager", manager);
        MakeAssetsUtil.SetRef(so, "transport", transport);
        MakeAssetsUtil.SetRef(so, "fighterPrefab", playerPrefab);
        so.ApplyModifiedPropertiesWithoutUndo();

        var hitstopGo = new GameObject("HitstopManager");
        hitstopGo.AddComponent<NetworkObject>();
        hitstopGo.AddComponent<HitstopManager>();
    }
}
#endif
