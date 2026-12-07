#if UNITY_EDITOR
using System.IO;
using Autohand;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using VRGame.HoseCleaner;
using VRGame.Squishy;

/// <summary>볼 당기기 → 던지기 → 자동 전투를 한 장면에서 시험하는 씬을 생성한다.</summary>
public static class SquishySceneBuilder
{
    private const string ScenePath = "Assets/Scenes/GAME9 squishy.unity";
    private const string MaterialFolder = "Assets/Materials/Squishy";
    private const string MeshPath = "Assets/Materials/Squishy/SquishyFace.asset";
    private const string PopPath = "Assets/Materials/Squishy/CheekPop.asset";

    [MenuItem("Tools/Squishy/Build Demo Scene")]
    public static void BuildScene()
    {
        MakeAssetsUtil.EnsureFolder(MaterialFolder);
        if (SceneManager.GetActiveScene().isDirty)
            EditorSceneManager.SaveOpenScenes();

        Scene scene = File.Exists(ScenePath)
            ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
            : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        MakeAssetsUtil.RemoveDefaultCamera();
        MakeAssetsUtil.ClearPreviousBuild("Floor", "Battlefield", "DisplayStand", "XRPlayer",
            "Squishy", "Enemies", "NavMeshSurface", "Instructions", "Directional Light");

        int battlefieldLayer = MakeAssetsUtil.ResolveLayer("Squishy", "Battlefield");
        Material floorMat = MakeAssetsUtil.MakeMaterial(MaterialFolder, "Floor", new Color(0.14f, 0.18f, 0.25f));
        Material fieldMat = MakeAssetsUtil.MakeMaterial(MaterialFolder, "Battlefield", new Color(0.25f, 0.52f, 0.56f));
        Material pinkMat = MakeAssetsUtil.MakeMaterial(MaterialFolder, "SquishyPink", new Color(1f, 0.52f, 0.72f));
        Material cheekMat = MakeAssetsUtil.MakeMaterial(MaterialFolder, "Cheek", new Color(1f, 0.29f, 0.52f));
        Material eyeMat = MakeAssetsUtil.MakeMaterial(MaterialFolder, "Eyes", new Color(0.09f, 0.06f, 0.18f));
        Material enemyMat = MakeAssetsUtil.MakeMaterial(MaterialFolder, "Enemy", new Color(0.56f, 0.33f, 0.72f));

        CreateCube("Floor", new Vector3(0f, -0.55f, 2f), new Vector3(20f, 1f, 20f), floorMat, 0);
        CreateCube("Battlefield", new Vector3(0f, 0f, 4f), new Vector3(7f, 0.2f, 8f), fieldMat, battlefieldLayer);
        CreateCube("DisplayStand", new Vector3(0f, 0.55f, -2.4f), new Vector3(2f, 0.4f, 1.4f),
            floorMat, 0);

        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.4f;
        light.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

        // 오직 Battlefield 바닥만 NavMesh에 포함한다. 선반에서 떨어진 인형은
        // 전장에 착지해야만 경로 탐색을 시작한다.
        var surface = new GameObject("NavMeshSurface").AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.layerMask = 1 << battlefieldLayer;
        surface.BuildNavMesh();

        AutoHandRigFactory.Spawn("Squishy", "XRPlayer", new Vector3(0f, 0.1f, -4f),
            disableBuiltinMovement: false, out AutoHandPlayer player, out Rigidbody playerBody);
        if (player == null || playerBody == null)
            throw new System.InvalidOperationException("Auto Hand XRPlayer 리그를 만들지 못했습니다.");

        BuildSquishy(pinkMat, cheekMat, eyeMat, battlefieldLayer);
        BuildEnemies(enemyMat);
        BuildInstructions();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[Squishy] GAME9 씬 생성 완료. 볼을 핀치해 당겼다 놓고 몸통을 전장으로 던진 뒤 Play에서 전투를 확인하세요.");
    }

    private static GameObject CreateCube(string name, Vector3 position, Vector3 scale, Material material, int layer)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.layer = layer;
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    private static void BuildSquishy(Material pink, Material cheek, Material eyes, int battlefieldLayer)
    {
        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        root.name = "Squishy";
        root.transform.position = new Vector3(0f, 1.16f, -2.4f);
        root.transform.localScale = Vector3.one;
        root.GetComponent<SphereCollider>().radius = 0.37f;
        root.GetComponent<MeshRenderer>().sharedMaterial = pink;

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.mass = 0.45f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        var grab = root.AddComponent<Grabbable>();
        grab.makeChildrenGrabbable = false;
        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.35f;
        agent.height = 0.8f;
        agent.baseOffset = 0.4f;
        root.AddComponent<SquishyAI>();
        var deploy = root.AddComponent<YeetDeployment>();
        var deploySo = new SerializedObject(deploy);
        MakeAssetsUtil.SetLayerMask(deploySo, "battlefieldLayers", 1 << battlefieldLayer);
        deploySo.ApplyModifiedPropertiesWithoutUndo();

        Transform head = new GameObject("Head").transform;
        head.SetParent(root.transform, false);
        head.localPosition = new Vector3(0f, 0.21f, 0f);

        // Sphere 메시에 좌우 볼용 BlendShape 두 개를 생성한다.
        Mesh faceMesh = GetOrCreateFaceMesh();
        GameObject face = new GameObject("FaceMesh", typeof(SkinnedMeshRenderer));
        face.transform.SetParent(head, false);
        face.transform.localScale = Vector3.one * 0.62f;
        var renderer = face.GetComponent<SkinnedMeshRenderer>();
        renderer.sharedMesh = faceMesh;
        renderer.sharedMaterial = pink;
        renderer.bones = new[] { face.transform };
        renderer.rootBone = face.transform;
        renderer.localBounds = new Bounds(Vector3.zero, Vector3.one * 2f);

        for (int side = 0; side < 2; side++)
        {
            float sign = side == 0 ? -1f : 1f;
            int shapeIndex = side;
            GameObject cheekProxy = new GameObject(side == 0 ? "LeftCheek" : "RightCheek");
            cheekProxy.transform.SetParent(head, false);
            cheekProxy.transform.localPosition = new Vector3(sign * 0.25f, -0.04f, 0.24f);
            var cheekCollider = cheekProxy.AddComponent<SphereCollider>();
            cheekCollider.radius = 0.11f;
            var cheekBody = cheekProxy.AddComponent<Rigidbody>();
            cheekBody.isKinematic = true;
            cheekBody.useGravity = false;
            var cheekGrab = cheekProxy.AddComponent<Grabbable>();
            cheekGrab.grabPoseType = HandGrabPoseType.Pinch;
            cheekGrab.singleHandOnly = true;
            var audio = cheekProxy.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            var pull = cheekProxy.AddComponent<CheekPullInteractor>();
            var so = new SerializedObject(pull);
            MakeAssetsUtil.SetRef(so, "head", head);
            MakeAssetsUtil.SetRef(so, "faceRenderer", renderer);
            MakeAssetsUtil.SetInt(so, "cheekBlendShapeIndex", shapeIndex);
            MakeAssetsUtil.SetRef(so, "squishy", root.GetComponent<SquishyAI>());
            MakeAssetsUtil.SetRef(so, "audioSource", audio);
            MakeAssetsUtil.SetRef(so, "snapClip", GetOrCreatePopClip());
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = "CheekVisual";
            dot.transform.SetParent(cheekProxy.transform, false);
            dot.transform.localScale = Vector3.one * 0.16f;
            dot.GetComponent<MeshRenderer>().sharedMaterial = cheek;
            Object.DestroyImmediate(dot.GetComponent<Collider>());

            GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = "Eye";
            eye.transform.SetParent(head, false);
            eye.transform.localPosition = new Vector3(sign * 0.12f, 0.10f, 0.29f);
            eye.transform.localScale = new Vector3(0.08f, 0.12f, 0.045f);
            eye.GetComponent<MeshRenderer>().sharedMaterial = eyes;
            Object.DestroyImmediate(eye.GetComponent<Collider>());
        }
    }

    private static Mesh GetOrCreateFaceMesh()
    {
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (existing != null) return existing;

        GameObject source = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Mesh mesh = Object.Instantiate(source.GetComponent<MeshFilter>().sharedMesh);
        Object.DestroyImmediate(source);
        mesh.name = "SquishyFace";
        Vector3[] vertices = mesh.vertices;
        var weights = new BoneWeight[vertices.Length];
        for (int i = 0; i < weights.Length; i++) weights[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1f };
        mesh.boneWeights = weights;
        mesh.bindposes = new[] { Matrix4x4.identity };

        for (int side = 0; side < 2; side++)
        {
            float sign = side == 0 ? -1f : 1f;
            var delta = new Vector3[vertices.Length];
            var empty = new Vector3[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                float influence = Mathf.Clamp01((vertices[i].x * sign - 0.05f) * 3f) *
                                  Mathf.Clamp01((vertices[i].z - 0.05f) * 3f);
                delta[i] = new Vector3(sign * 0.28f * influence, 0f, 0.04f * influence);
            }
            mesh.AddBlendShapeFrame(side == 0 ? "LeftCheekPull" : "RightCheekPull", 100f, delta, empty, empty);
        }

        AssetDatabase.CreateAsset(mesh, MeshPath);
        return mesh;
    }

    private static AudioClip GetOrCreatePopClip()
    {
        AudioClip existing = AssetDatabase.LoadAssetAtPath<AudioClip>(PopPath);
        if (existing != null) return existing;
        const int sampleRate = 22050;
        int sampleCount = sampleRate / 8;
        AudioClip clip = AudioClip.Create("CheekPop", sampleCount, 1, sampleRate, false);
        var samples = new float[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float envelope = Mathf.Exp(-35f * t);
            samples[i] = Mathf.Sin(2f * Mathf.PI * (500f - 1600f * t) * t) * envelope * 0.45f;
        }
        clip.SetData(samples, 0);
        AssetDatabase.CreateAsset(clip, PopPath);
        return clip;
    }

    private static void BuildEnemies(Material enemyMaterial)
    {
        Transform group = new GameObject("Enemies").transform;
        Vector3[] positions = { new Vector3(-1.4f, 0.55f, 2.2f), new Vector3(1.4f, 0.55f, 3.4f),
            new Vector3(0f, 0.55f, 5.3f) };
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = $"Enemy_{i + 1}";
            enemy.tag = "Enemy";
            enemy.transform.SetParent(group, false);
            enemy.transform.position = positions[i];
            enemy.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
            enemy.GetComponent<MeshRenderer>().sharedMaterial = enemyMaterial;
            var monster = enemy.AddComponent<DirtMonster>();
            var so = new SerializedObject(monster);
            MakeAssetsUtil.SetFloat(so, "maxDirtiness", 20f);
            so.ApplyModifiedPropertiesWithoutUndo();
            var agent = enemy.GetComponent<NavMeshAgent>();
            agent.radius = 0.25f;
            agent.height = 1f;
        }
    }

    private static void BuildInstructions()
    {
        var label = new GameObject("Instructions", typeof(TextMesh));
        label.transform.position = new Vector3(0f, 1.65f, -1.9f);
        label.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        var text = label.GetComponent<TextMesh>();
        text.text = "PINCH CHEEKS  >  GRAB BODY  >  YEET";
        text.anchor = TextAnchor.MiddleCenter;
        text.fontSize = 42;
        text.characterSize = 0.035f;
        text.color = Color.white;
    }
}
#endif
