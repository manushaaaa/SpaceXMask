using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Rebuilds the Unity project state from lessons 1 and 2 of the Skillbox Unity intensive.
/// Menu: Tools -> Lesson 1 -> Build scene.
/// Batch: -executeMethod Lesson1Builder.Build
/// </summary>
public static class Lesson1Builder
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";

    // The model is placed at the same depth as the engine effects; in the lesson it sits roughly
    // 4.5 units below the group pivot, and the engines are at Y = -4.99.
    // X/Z offsets keep the visual center of Prefab5 (scale 0.1) on the group's pivot.
    private static readonly Vector3 ShipModelLocalPosition = new Vector3(0.067f, -4.56f, 0.527f);

    [MenuItem("Tools/Lesson 1/Build scene")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Prefabs");
        EnsureTag("Player");
        EnsureTag("Laser");
        EnsureTag("GameBoundary");
        EnsureTag("Enemy");
        EnsureTag("EnemyLaser");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ------------------------------------------------------------ Main Camera
        GameObject cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        Camera camera = cameraGo.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 54.78f;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.backgroundColor = new Color(0.19215687f, 0.3019608f, 0.4745098f, 0f);
        camera.nearClipPlane = 0.3f;
        camera.farClipPlane = 1000f;
        camera.depth = 1f;
        cameraGo.transform.position = new Vector3(0f, 10f, 0f);
        cameraGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cameraGo.AddComponent<AudioListener>();

        // ------------------------------------------------------------ Ship + engines
        GameObject shipRoot = new GameObject("ЗВЕЗДНЫЙ НАГИБАТОР");
        shipRoot.transform.position = Vector3.zero;
        shipRoot.transform.rotation = Quaternion.identity;
        shipRoot.transform.localScale = Vector3.one;

        GameObject shipPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Space/Prefabs/Prefab5.prefab");
        if (shipPrefab == null)
            throw new System.Exception("Prefab5.prefab was not found. Import Space_Assets.unitypackage first.");

        GameObject shipModel = (GameObject)PrefabUtility.InstantiatePrefab(shipPrefab);
        shipModel.name = "Prefab5";
        shipModel.transform.SetParent(shipRoot.transform, false);
        shipModel.transform.localScale = Vector3.one * 0.1f;
        shipModel.transform.localRotation = Quaternion.identity;
        shipModel.transform.localPosition = ShipModelLocalPosition;

        GameObject firePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Procedural fire/Prefabs/Magic fire pro orange.prefab");
        if (firePrefab == null)
            throw new System.Exception("Magic fire pro orange.prefab was not found. Import Space_Assets.unitypackage first.");

        GameObject engine1 = (GameObject)PrefabUtility.InstantiatePrefab(firePrefab);
        engine1.name = "Engine";
        engine1.transform.SetParent(shipRoot.transform, false);
        engine1.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        engine1.transform.localScale = Vector3.one;
        // Final values from the lesson: both engines share Y/Z, X is a symmetric pair of nozzles.
        // The nozzle pair is about 3.1 units apart (measured in the lesson before grouping).
        engine1.transform.localPosition = new Vector3(-1.555f, -4.99f, -4.69f);

        GameObject engine2 = (GameObject)PrefabUtility.InstantiatePrefab(firePrefab);
        engine2.name = "Engine2";
        engine2.transform.SetParent(shipRoot.transform, false);
        engine2.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        engine2.transform.localScale = Vector3.one;
        engine2.transform.localPosition = new Vector3(1.555f, -4.99f, -4.69f);

        // The course's fire prefab is almost completely hidden behind our ship's hull from the
        // top-down camera. Add dedicated bright exhaust plumes from both nozzles so the engines
        // read clearly in the Game view and in the built player.
        Material engineFlameMaterial = CreateOrGetEngineFlameMaterial();
        CreateEngineFlame(shipRoot.transform, "EngineFlameLeft", new Vector3(-1.555f, -4.86f, -4.72f), engineFlameMaterial, false);
        CreateEngineFlame(shipRoot.transform, "EngineFlameRight", new Vector3(1.555f, -4.86f, -4.72f), engineFlameMaterial, false);
        CreateEngineFlame(shipRoot.transform, "EngineCoreLeft", new Vector3(-1.555f, -4.86f, -4.72f), engineFlameMaterial, true);
        CreateEngineFlame(shipRoot.transform, "EngineCoreRight", new Vector3(1.555f, -4.86f, -4.72f), engineFlameMaterial, true);

        // Keep the same child order as in the lesson: Engine, Prefab5, Engine2.
        engine1.transform.SetSiblingIndex(0);
        shipModel.transform.SetSiblingIndex(1);
        engine2.transform.SetSiblingIndex(2);

        Rigidbody rigidbody = shipRoot.AddComponent<Rigidbody>();
        rigidbody.useGravity = false;

        ShipScript shipScript = shipRoot.AddComponent<ShipScript>();
        shipScript.speed = 42f;
        shipScript.tilt = 0.5f;
        shipScript.xMin = -28f;
        shipScript.xMax = 28f;
        shipScript.zMin = -48f;
        shipScript.zMax = 30f;
        shipScript.wrapAround = false;

        // ------------------------------------------------------------ Lesson 2: prefabs
        GameObject laserPrefab = CreateLaserPrefab();
        GameObject asteroidExplosionPrefab = CreateScaledExplosionPrefab(
            "Assets/ExplosionEffects/WarFX/_Effects/Explosions/WFX_Explosion StarSmoke.prefab",
            "Assets/Prefabs/AsteroidExplosion Variant.prefab", 4f,
            "Assets/Sounds/Explosions/Grenade5Short.wav");
        GameObject shipExplosionPrefab = CreateScaledExplosionPrefab(
            "Assets/ExplosionEffects/WarFX/_Effects/Explosions/WFX_ExplosiveSmoke Big Alt.prefab",
            "Assets/Prefabs/ShipExplosion Variant.prefab", 5f,
            "Assets/Sounds/Explosions/Grenade10Short.wav");
        GameObject asteroidSmall = CreateAsteroidPrefab("Assets/Prefabs/AsteroidSmall.prefab",
            "Asteroid_01_S", 2.8f, 42f, 60f, 30f, 10, asteroidExplosionPrefab);
        GameObject asteroidMedium = CreateAsteroidPrefab("Assets/Prefabs/Asteroid.prefab",
            "Asteroid_02_M", 5f, 30f, 50f, 20f, 10, asteroidExplosionPrefab);
        GameObject asteroidLarge = CreateAsteroidPrefab("Assets/Prefabs/AsteroidLarge.prefab",
            "Asteroid_03_L", 6.4f, 22f, 36f, 12f, 10, asteroidExplosionPrefab);

        // ------------------------------------------------------------ LaserGun + shooting
        GameObject laserGun = new GameObject("LaserGun");
        laserGun.transform.SetParent(shipRoot.transform, false);
        // X/Z — нос корабля. По Y выстрел идёт в плоскости центров астероидов (Y=0):
        // так сфера даже самого маленького астероида гарантированно пересекается с
        // капсульным коллайдером лазера. Камера ортографическая сверху, поэтому
        // по картинке высота выстрела не меняется.
        laserGun.transform.localPosition = new Vector3(0f, 0f, 6.0f);
        laserGun.transform.localRotation = Quaternion.identity;
        laserGun.transform.localScale = Vector3.one;
        shipScript.LaserShot = laserPrefab;
        shipScript.LaserGun = laserGun.transform;
        shipScript.shotDelay = 0.3f;

        // Корабль — триггер, чтобы астероид мог его обнаружить. Корпус нашей модели лежит
        // ниже корня, поэтому центр коробки совмещён с визуальным центром корабля.
        shipRoot.tag = "Player";
        BoxCollider shipCollider = shipRoot.AddComponent<BoxCollider>();
        shipCollider.isTrigger = true;
        shipCollider.center = new Vector3(0f, -4.28f, -0.13f);
        shipCollider.size = new Vector3(10f, 5.07f, 9.5f);

        // ------------------------------------------------------------ Star Light
        Light starLight = CreateDirectionalLight(
            "Star Light",
            new Vector3(15.9f, 12.2f, 0f),
            new Vector3(45f, -90f, 0f),
            new Color(1f, 179f / 255f, 0f, 1f),
            2f);

        // ------------------------------------------------------------ Background
        GameObject background = GameObject.CreatePrimitive(PrimitiveType.Plane);
        background.name = "Background";
        background.transform.position = new Vector3(-3.8867f, -11.2f, -0.094f);
        background.transform.rotation = Quaternion.identity;
        background.transform.localScale = new Vector3(20f, 1f, 20f);
        Material nebula = AssetDatabase.LoadAssetAtPath<Material>("Assets/Space/Materials/nebula_tile.mat");
        if (nebula == null)
            throw new System.Exception("nebula_tile.mat was not found. Import Space_Assets.unitypackage first.");
        background.GetComponent<MeshRenderer>().sharedMaterial = nebula;
        Object.DestroyImmediate(background.GetComponent<MeshCollider>());

        // ------------------------------------------------------------ Void Light
        CreateDirectionalLight(
            "Void Light",
            new Vector3(-16.7f, 9.2f, 0f),
            new Vector3(135f, -90f, 0f),
            new Color(0f, 136f / 255f, 1f, 1f),
            1.5f);

        // ------------------------------------------------------------ GlobalLight
        CreateDirectionalLight(
            "GlobalLight",
            new Vector3(-4.2f, 16.4f, -11.4f),
            new Vector3(135f, -180f, 0f),
            Color.white,
            0.5f);

        // ------------------------------------------------------------ Lesson 2: asteroid emitter
        GameObject emitter = GameObject.CreatePrimitive(PrimitiveType.Cube);
        emitter.name = "AsteroidEmitter";
        emitter.transform.position = new Vector3(0f, 0f, 66f);
        emitter.transform.localScale = new Vector3(65.39f, 15f, 15f);
        Object.DestroyImmediate(emitter.GetComponent<BoxCollider>());
        emitter.GetComponent<MeshRenderer>().enabled = false;
        EmitterScript emitterScript = emitter.AddComponent<EmitterScript>();
        emitterScript.Asteroids = new[] { asteroidSmall, asteroidMedium, asteroidLarge };
        emitterScript.minDelay = 0.3f;
        emitterScript.maxDelay = 0.9f;

        // ------------------------------------------------------------ Lesson 2: game boundary
        GameObject boundary = new GameObject("GameBoundary");
        boundary.tag = "GameBoundary";
        boundary.transform.position = Vector3.zero;
        BoxCollider boundaryCollider = boundary.AddComponent<BoxCollider>();
        boundaryCollider.isTrigger = true;
        boundaryCollider.center = Vector3.zero;
        boundaryCollider.size = new Vector3(300f, 100f, 300f);
        boundary.AddComponent<BoundaryScript>();

        // ------------------------------------------------------------ Lesson 3 + финальное ДЗ
        Lesson3Setup.Apply(shipRoot, background, shipScript);

        // ------------------------------------------------------------ Project settings
        PlayerSettings.productName = "Space X Mask";
        PlayerSettings.defaultScreenWidth = 600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultIsNativeResolution = false;
        PlayerSettings.resizableWindow = false;
        PlayerSettings.runInBackground = true;

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Lessons 1, 2, 3 scene built: " + ScenePath);
    }

    private static void EnsureTag(string tagName)
    {
        if (System.Array.IndexOf(UnityEditorInternal.InternalEditorUtility.tags, tagName) >= 0)
            return;

        UnityEditor.SerializedObject tagManager = new UnityEditor.SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == tagName)
                return;

        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tagName;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    private static GameObject SavePrefabAndDestroy(GameObject root, string prefabPath)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        if (prefab == null)
            throw new System.Exception("Prefab was not saved: " + prefabPath);
        return prefab;
    }

    private static GameObject CreateLaserPrefab()
    {
        const string prefabPath = "Assets/Prefabs/Laser.prefab";
        Material laserMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Space/Materials/lazer_yellow.mat");
        if (laserMaterial == null)
            throw new System.Exception("lazer_yellow.mat was not found.");

        GameObject root = new GameObject("Laser");
        root.tag = "Laser";

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.constraints = RigidbodyConstraints.FreezeRotation;

        LaserScript laser = root.AddComponent<LaserScript>();
        laser.speed = 60f;
        AudioSource laserAudio = root.AddComponent<AudioSource>();
        laserAudio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Laser/Laser13.wav");
        if (laserAudio.clip == null)
            throw new System.Exception("Laser13.wav was not found.");
        laserAudio.playOnAwake = true;
        laserAudio.loop = false;

        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.isTrigger = true;
        collider.direction = 2; // Z
        collider.radius = 0.55f;
        collider.height = 3f;
        collider.center = Vector3.zero;

        // В уроке светящийся LaserShot — квадрат с материалом lazer_yellow,
        // повёрнутый по X на 90 градусов и растянутый до масштаба (6, 6, 1).
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Quad);
        visual.name = "LaserShot";
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        visual.transform.localScale = new Vector3(6f, 6f, 1f);
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        MeshRenderer meshRenderer = visual.GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = laserMaterial;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;

        GameObject laserFirePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Procedural fire/Prefabs/Magic fire pro yellow.prefab");
        if (laserFirePrefab == null)
            throw new System.Exception("Magic fire pro yellow.prefab was not found.");
        GameObject laserFire = (GameObject)PrefabUtility.InstantiatePrefab(laserFirePrefab);
        laserFire.name = "Magic fire pro yellow";
        laserFire.transform.SetParent(root.transform, false);
        laserFire.transform.localPosition = Vector3.zero;
        laserFire.transform.localRotation = Quaternion.identity;
        laserFire.transform.localScale = Vector3.one;

        return SavePrefabAndDestroy(root, prefabPath);
    }

    private static GameObject CreateScaledExplosionPrefab(string sourcePath, string prefabPath, float scale, string audioPath)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
        if (source == null)
            throw new System.Exception("Explosion prefab was not found: " + sourcePath);

        // Обёртка с началом координат в (0,0,0): внутрь кладём исходный эффект без его
        // авторского смещения по Y, иначе при масштабе 4–5 эффект ушёл бы за камеру.
        GameObject root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
        GameObject effect = (GameObject)PrefabUtility.InstantiatePrefab(source);
        effect.transform.SetParent(root.transform, false);
        effect.transform.localPosition = Vector3.zero;
        effect.transform.localRotation = Quaternion.identity;
        effect.transform.localScale = Vector3.one * scale;

        AudioSource audio = root.AddComponent<AudioSource>();
        audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPath);
        if (audio.clip == null)
            throw new System.Exception("Explosion audio was not found: " + audioPath);
        audio.playOnAwake = true;
        audio.loop = false;

        return SavePrefabAndDestroy(root, prefabPath);
    }

    private static GameObject CreateAsteroidPrefab(string prefabPath, string modelName, float colliderRadius,
        float minSpeed, float maxSpeed, float rotationSpeed, int pointValue, GameObject asteroidExplosion)
    {
        GameObject asteroidModel = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/AsteroidPack/" + modelName + ".fbx");
        if (asteroidModel == null)
            throw new System.Exception(modelName + ".fbx was not found.");

        GameObject root = new GameObject("Asteroid");

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asteroidModel);
        model.name = modelName;
        model.transform.SetParent(root.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * 13f;

        // FBX подставляет встроенную пустую копию материала без текстур. Назначаем
        // внешний материал из AsteroidPack, чтобы астероиды были каменными, а не белыми.
        Material asteroidMaterial = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/AsteroidPack/Materials/" + modelName + ".mat");
        if (asteroidMaterial == null)
            throw new System.Exception(modelName + ".mat was not found.");
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
                materials[i] = asteroidMaterial;
            renderer.sharedMaterials = materials;
        }

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.angularDamping = 0f;

        SphereCollider collider = root.AddComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.center = Vector3.zero;
        collider.radius = colliderRadius;

        AsteroidScript script = root.AddComponent<AsteroidScript>();
        script.rotationSpeed = rotationSpeed;
        script.minSpeed = minSpeed;
        script.maxSpeed = maxSpeed;
        script.pointValue = pointValue;
        script.AsteroidExplosion = asteroidExplosion;

        return SavePrefabAndDestroy(root, prefabPath);
    }

    private static Light CreateDirectionalLight(string name, Vector3 position, Vector3 euler, Color color, float intensity)
    {
        GameObject go = new GameObject(name);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(euler);
        Light light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = color;
        light.intensity = intensity;
        light.lightmapBakeType = LightmapBakeType.Mixed;
        light.shadows = LightShadows.Soft;
        return light;
    }

    private static Material CreateOrGetEngineFlameMaterial()
    {
        string materialPath = "Assets/Fx/EngineFlame.mat";
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Fx/EngineFlame.shader");
        if (shader == null)
            shader = Shader.Find("SpaceXMask/EngineFlame");
        if (shader == null)
            throw new System.Exception("EngineFlame shader was not found.");

        Texture2D glow = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Procedural fire/Textures/FireSphere1.png");
        if (glow == null)
            throw new System.Exception("FireSphere1.png was not found.");

        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            Directory.CreateDirectory("Assets/Fx");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, materialPath);
        }
        else
        {
            material.shader = shader;
        }

        material.SetTexture("_MainTex", glow);
        material.SetColor("_TintColor", new Color(1f, 0.72f, 0.42f, 1f));
        material.SetFloat("_Intensity", 2.2f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void CreateEngineFlame(Transform parent, string name, Vector3 localPosition, Material material, bool core)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;
        main.duration = 3f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 240;
        main.startLifetime = core
            ? new ParticleSystem.MinMaxCurve(0.28f, 0.42f)
            : new ParticleSystem.MinMaxCurve(0.45f, 0.68f);
        main.startSpeed = core
            ? new ParticleSystem.MinMaxCurve(11.0f, 16.0f)
            : new ParticleSystem.MinMaxCurve(6.0f, 9.5f);
        main.startSize = core
            ? new ParticleSystem.MinMaxCurve(0.55f, 0.95f)
            : new ParticleSystem.MinMaxCurve(1.30f, 2.10f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = core ? 55f : 75f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 6f;
        shape.radius = 0.12f;
        shape.rotation = new Vector3(0f, 180f, 0f);

        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.55f),
            new Keyframe(0.22f, 1f),
            new Keyframe(0.62f, 0.78f),
            new Keyframe(1f, 0.05f)));

        Gradient gradient = new Gradient();
        if (core)
        {
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 1f, 0.82f), 0f),
                    new GradientColorKey(new Color(1f, 0.78f, 0.32f), 0.45f),
                    new GradientColorKey(new Color(1f, 0.36f, 0.08f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.12f),
                    new GradientAlphaKey(0.85f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
        }
        else
        {
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.92f, 0.58f), 0f),
                    new GradientColorKey(new Color(1f, 0.46f, 0.10f), 0.38f),
                    new GradientColorKey(new Color(0.85f, 0.20f, 0.03f), 0.78f),
                    new GradientColorKey(new Color(0.35f, 0.04f, 0.01f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.9f, 0.14f),
                    new GradientAlphaKey(0.68f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
        }

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.alignment = ParticleSystemRenderSpace.View;
    }

    /// <summary>
    /// Builds a standalone Windows player into the Build folder.
    /// </summary>
    [MenuItem("Tools/Lesson 1/Build Windows player")]
    public static void BuildWindowsPlayer()
    {
        Directory.CreateDirectory("Build");
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Build/SpaceXMask.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Windows build failed: " + report.summary.result);
        Debug.Log("Windows build succeeded: Build/SpaceXMask.exe");
    }

    /// <summary>
    /// Renders a 600x900 preview of the final scene (including particle simulation) to preview.png
    /// in the project root. Used for validation and does not save the scene.
    /// </summary>
    [MenuItem("Tools/Lesson 1/Render preview")]
    public static void RenderPreview()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Camera camera = GameObject.Find("Main Camera").GetComponent<Camera>();

        foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>())
            ps.Simulate(1.5f, true, true, false);
        // Newly-created particle systems are stopped after Simulate in edit mode, whereas prefab
        // instances keep playing. Resume the custom exhaust so it is included in the preview.
        foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>())
            if (ps.name.StartsWith("EngineFlame") || ps.name.StartsWith("EngineCore"))
                ps.Play(false);

        const int width = 600;
        const int height = 900;
        RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        RenderTexture previous = RenderTexture.active;
        camera.aspect = (float)width / height;
        camera.targetTexture = rt;
        camera.Render();

        RenderTexture.active = rt;
        Texture2D preview = new Texture2D(width, height, TextureFormat.RGB24, false);
        preview.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        preview.Apply();
        camera.targetTexture = null;
        RenderTexture.active = previous;
        camera.ResetAspect();
        Object.DestroyImmediate(rt);

        string output = Path.Combine(Application.dataPath, "..", "preview.png");
        File.WriteAllBytes(output, preview.EncodeToPNG());
        Object.DestroyImmediate(preview);
        Debug.Log("Preview rendered: " + output);
    }
}
