using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Rebuilds the Unity project state from lesson 1 of the Skillbox Unity intensive.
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
        shipScript.wrapAround = true;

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

        Debug.Log("Lesson 1 scene built: " + ScenePath);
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

        foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            ps.Simulate(1.5f, true, true, false);
        // Newly-created particle systems are stopped after Simulate in edit mode, whereas prefab
        // instances keep playing. Resume the custom exhaust so it is included in the preview.
        foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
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
