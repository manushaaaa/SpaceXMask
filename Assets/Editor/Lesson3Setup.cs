using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Добавляет в собранную сцену урок 3: движущийся фон, звук, UI, GameController,
/// а также финальные функции ДЗ — три типа астероидов, врагов, бонусы и сложность.
/// Вызывается из Lesson1Builder.Build после создания базовой сцены и префабов.
/// </summary>
public static class Lesson3Setup
{
    private const string ShieldSpritePath = "Assets/Fx/ShieldRing.png";
    private const string MedkitSpritePath = "Assets/Fx/Medkit.png";
    private const string MenuTexturePath = "Assets/Menu/screen.png";

    private static Font uiFont;
    private static Sprite shieldSprite;
    private static Sprite medkitSprite;
    private static Sprite menuSprite;

    public static void Apply(GameObject shipRoot, GameObject background, ShipScript ship)
    {
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null)
            throw new System.Exception("Встроенный шрифт LegacyRuntime.ttf не найден.");

        shieldSprite = EnsureSprite(ShieldSpritePath);
        medkitSprite = EnsureSprite(MedkitSpritePath);
        menuSprite = EnsureSprite(MenuTexturePath);

        ConfigureBackground(background);
        GameObject shieldVisual = CreateShieldVisual(shipRoot);

        GameObject asteroidExplosion = LoadAsset<GameObject>("Assets/Prefabs/AsteroidExplosion Variant.prefab");
        GameObject shipExplosion = LoadAsset<GameObject>("Assets/Prefabs/ShipExplosion Variant.prefab");

        GameObject enemyLaser = CreateEnemyLaserPrefab();
        GameObject enemy = CreateEnemyPrefab(enemyLaser, asteroidExplosion);
        GameObject medkit = CreateMedkitPrefab();

        // Отдельный объект контроллера сложности, как требует п. 6.7 плана.
        GameObject difficultyObject = new GameObject("DifficultyController");
        difficultyObject.AddComponent<DifficultyController>();

        GameObject controllerObject = new GameObject("GameController");
        controllerObject.transform.position = Vector3.zero;
        GameControllerScript game = controllerObject.AddComponent<GameControllerScript>();
        game.ship = shipRoot;
        game.shieldVisual = shieldVisual;
        game.shipExplosionPrefab = shipExplosion;
        game.medkitPrefab = medkit;
        game.enemyPrefab = enemy;
        game.startingLives = 3;
        game.shieldBaseScale = 9f;
        game.shieldScalePerExtra = 0.45f;
        game.bonusInterval = 10f;
        game.firstEnemyDelay = 6f;
        game.enemySpawnInterval = 7f;
        game.spawnHalfWidth = 22f;

        AssignShipVisualizers(shipRoot, ship);
        BuildUi(game);
    }

    // ------------------------------------------------------------------ background
    private static void ConfigureBackground(GameObject background)
    {
        // Создаём копию до добавления Scroller, чтобы скрипт был только на корне.
        GameObject copy = Object.Instantiate(background);
        copy.name = "BackgroundCopy";
        copy.transform.SetParent(background.transform, false);
        copy.transform.localPosition = new Vector3(0f, 0f, 10f);
        copy.transform.localRotation = Quaternion.identity;
        copy.transform.localScale = Vector3.one;

        foreach (Collider colliders in copy.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(colliders);

        // Удалить скрипты, если копия когда-либо получит их от исходника.
        foreach (MonoBehaviour mono in copy.GetComponentsInChildren<MonoBehaviour>(true))
            Object.DestroyImmediate(mono);

        ScrollerScript scroller = background.AddComponent<ScrollerScript>();
        scroller.speed = 18f;

        AudioSource music = background.AddComponent<AudioSource>();
        music.clip = LoadAsset<AudioClip>(
            "Assets/Sounds/BackgroundMusic/FutureWorld_NewsReel_Loop.ogg");
        music.playOnAwake = true;
        music.loop = true;
        music.volume = 0.28f;
        music.spatialBlend = 0f;
    }

    private static GameObject CreateShieldVisual(GameObject shipRoot)
    {
        GameObject shield = new GameObject("Shield");
        shield.transform.SetParent(shipRoot.transform, false);
        shield.transform.localPosition = new Vector3(0f, -4.25f, 0f);
        // Камера смотрит сверху вдоль -Y, поэтому разворачиваем спрайт в плоскость XZ.
        shield.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        shield.transform.localScale = Vector3.one * 9f;

        SpriteRenderer spriteRenderer = shield.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = shieldSprite;
        spriteRenderer.color = new Color(1f, 1f, 1f, 0.95f);
        spriteRenderer.sortingOrder = 20;
        shield.SetActive(false);
        return shield;
    }

    // ------------------------------------------------------------------ prefabs
    private static GameObject CreateEnemyLaserPrefab()
    {
        const string prefabPath = "Assets/Prefabs/EnemyLaser.prefab";
        // По условию ДЗ вражеский лазер должен отличаться от лазера игрока:
        // используем синий материал, а не жёлтый визуал Laser.prefab.
        GameObject root = new GameObject("EnemyLaser");
        root.tag = "EnemyLaser";

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.constraints = RigidbodyConstraints.FreezeRotation;

        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.isTrigger = true;
        collider.direction = 2;
        collider.radius = 0.45f;
        collider.height = 2.4f;
        collider.center = Vector3.zero;

        root.AddComponent<EnemyLaserScript>();

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Quad);
        visual.name = "EnemyLaserShot";
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        visual.transform.localScale = new Vector3(3.4f, 3.4f, 1f);
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = LoadAsset<Material>("Assets/Space/Materials/lazer_blue.mat");
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        return SavePrefabAndDestroy(root, prefabPath);
    }

    private static GameObject CreateEnemyPrefab(GameObject enemyLaser, GameObject explosionPrefab)
    {
        const string prefabPath = "Assets/Prefabs/EnemyShip.prefab";
        GameObject source = LoadAsset<GameObject>("Assets/Space/Prefabs/Prefab3.prefab");

        GameObject root = new GameObject("EnemyShip");
        root.tag = "Enemy";

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source);
        model.name = "EnemyModel";
        model.transform.SetParent(root.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * 0.075f;

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.constraints = RigidbodyConstraints.FreezeRotation;

        SphereCollider collider = root.AddComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.center = Vector3.zero;
        collider.radius = 4.6f;

        EnemyShipScript enemy = root.AddComponent<EnemyShipScript>();
        enemy.speed = 14f;
        enemy.directionChangeMin = 1.2f;
        enemy.directionChangeMax = 2.2f;
        enemy.shootInterval = 1.7f;
        enemy.shotSpeed = 30f;
        enemy.EnemyLaserPrefab = enemyLaser;
        enemy.ExplosionPrefab = explosionPrefab;

        return SavePrefabAndDestroy(root, prefabPath);
    }

    private static GameObject CreateMedkitPrefab()
    {
        const string prefabPath = "Assets/Prefabs/Medkit.prefab";
        GameObject root = new GameObject("Medkit");
        root.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        root.transform.localScale = Vector3.one * 1.6f;

        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = medkitSprite;
        renderer.color = Color.white;
        renderer.sortingOrder = 30;

        SphereCollider collider = root.AddComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.center = Vector3.zero;
        collider.radius = 2.2f;

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = true;

        PickupScript pickup = root.AddComponent<PickupScript>();
        pickup.fallSpeed = 9f;

        return SavePrefabAndDestroy(root, prefabPath);
    }

    private static GameObject SavePrefabAndDestroy(GameObject root, string prefabPath)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        if (prefab == null)
            throw new System.Exception("Prefab was not saved: " + prefabPath);
        return prefab;
    }

    private static void AssignShipVisualizers(GameObject shipRoot, ShipScript ship)
    {
        // Боковые пушки на крыльях. Выстрелы летят под ±45° от вертикали.
        ship.LaserGunLeft = CreateChild(shipRoot.transform, "LaserGunLeft",
            new Vector3(-4.9f, 0f, 3.3f)).transform;
        ship.LaserGunRight = CreateChild(shipRoot.transform, "LaserGunRight",
            new Vector3(4.9f, 0f, 3.3f)).transform;
        ship.sideShotDelay = ship.shotDelay / 4f;
        ship.sideShotScale = 0.25f;
    }

    private static GameObject CreateChild(Transform parent, string name, Vector3 localPosition)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go;
    }

    // ------------------------------------------------------------------ UI
    private static void BuildUi(GameControllerScript game)
    {
        GameObject canvasObject = new GameObject("Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(600f, 900f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<StandaloneInputModule>();

        Color white = Color.white;
        game.scoreText = CreateUiText(canvasObject.transform, "ScoreText", "Score: 0",
            42, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(20f, -15f),
            new Vector2(320f, 60f), white);
        game.timeText = CreateUiText(canvasObject.transform, "TimeText", "Время: 0.0 с",
            26, TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(-20f, -20f),
            new Vector2(230f, 40f), white);
        game.livesText = CreateUiText(canvasObject.transform, "LivesText", "Жизни: 3",
            27, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(20f, -82f),
            new Vector2(250f, 38f), white);
        game.shieldsText = CreateUiText(canvasObject.transform, "ShieldsText", "Щиты: 0",
            27, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(20f, -122f),
            new Vector2(250f, 38f), white);
        game.bonusText = CreateUiText(canvasObject.transform, "BonusText", "Бонус через: 10 с",
            24, TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(-20f, -76f),
            new Vector2(300f, 38f), white);
        // ------------------------------------------------------------ Menu
        GameObject menu = CreateStretchImage(canvasObject.transform, "Menu",
            new Color(1f, 1f, 1f, 1f), menuSprite);
        Image menuImage = menu.GetComponent<Image>();
        menuImage.material = LoadAsset<Material>("Assets/Menu/MenuMaterial.mat");
        menuImage.raycastTarget = true;

        game.startButton = CreateUiButton(menu.transform, "StartButton", "KAVABANGA",
            new Vector2(0f, -240f), new Vector2(300f, 60f), 30,
            new Color(1f, 0.60f, 0.12f, 1f),
            new Color(1f, 0.72f, 0.25f, 1f),
            new Color(0.80f, 0.42f, 0.05f, 1f));
        game.menu = menu;
    }

    private static Text CreateUiText(Transform parent, string name, string content,
        int fontSize, TextAnchor alignment, Vector2 anchor, Vector2 anchoredPosition,
        Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Text text = go.AddComponent<Text>();
        text.font = uiFont;
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        return text;
    }

    private static GameObject CreateStretchImage(Transform parent, string name,
        Color color, Sprite sprite)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = go.AddComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        return go;
    }

    private static Button CreateUiButton(Transform parent, string name, string label,
        Vector2 anchoredPosition, Vector2 size, int fontSize,
        Color normalColor, Color highlightedColor, Color pressedColor)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = go.AddComponent<Image>();
        image.color = Color.white;
        image.raycastTarget = true;

        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = highlightedColor;
        colors.pressedColor = pressedColor;
        colors.selectedColor = normalColor;
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.05f;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        Text text = CreateUiText(go.transform, "Text", label, fontSize, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, size, Color.white);
        text.raycastTarget = false;
        return button;
    }

    // ------------------------------------------------------------------ assets
    private static T LoadAsset<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
            throw new System.Exception("Не найден ассет: " + path);
        return asset;
    }

    private static Sprite EnsureSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            throw new System.Exception("Не найден импортёр текстуры: " + path);

        if (importer.textureType != TextureImporterType.Sprite
            || importer.spriteImportMode != SpriteImportMode.Single
            || !importer.alphaIsTransparency
            || importer.mipmapEnabled)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            throw new System.Exception("Не удалось получить Sprite: " + path);
        return sprite;
    }
}
