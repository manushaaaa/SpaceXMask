using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Центральная логика урока 3: меню и старт, счёт, жизни, щиты, время,
/// появление аптечек и врагов, окончание игры при потере всех жизней.
/// </summary>
public class GameControllerScript : MonoBehaviour
{
    public static GameControllerScript Instance;

    [Header("UI")]
    public Text scoreText;
    public Text timeText;
    public Text livesText;
    public Text shieldsText;
    public Text bonusText;
    public GameObject menu;
    public Button startButton;

    [Header("Игрок")]
    public GameObject ship;
    public GameObject shieldVisual;
    public GameObject shipExplosionPrefab;
    public int startingLives = 3;
    public float shieldBaseScale = 7.6f;
    public float shieldScalePerExtra = 0.45f;

    [Header("Спавн")]
    public GameObject medkitPrefab;
    public GameObject enemyPrefab;
    public float bonusInterval = 10f;
    public float firstEnemyDelay = 6f;
    public float enemySpawnInterval = 7f;
    public float spawnHalfWidth = 22f;

    [HideInInspector] public bool isStarted = false;
    [HideInInspector] public bool isGameOver = false;
    public int lives = 3;
    public int shields = 0;
    private int score = 0;

    private float startTime;
    private float nextBonusTime;
    private float nextEnemySpawnTime;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        isStarted = false;
        isGameOver = false;
        lives = startingLives;
        shields = 0;
        score = 0;

        if (startButton != null)
            startButton.onClick.AddListener(StartGame);

        if (menu != null)
            menu.SetActive(true);
        if (ship != null)
            ship.SetActive(true);

        UpdateAllUI();
    }

    private void Update()
    {
        if (!isStarted || isGameOver)
            return;

        float elapsed = Time.time - startTime;
        if (timeText != null)
            timeText.text = "Время: " + elapsed.ToString("0.0") + " с";

        if (bonusText != null)
        {
            float remaining = Mathf.Max(0f, nextBonusTime - Time.time);
            bonusText.text = "Бонус через: " + Mathf.CeilToInt(remaining) + " с";
        }

        // Аптечка-бонус: первая через 10 секунд после старта, далее каждые 10 секунд.
        int safety = 0;
        while (Time.time >= nextBonusTime && safety < 4)
        {
            SpawnMedkit();
            nextBonusTime += bonusInterval;
            safety++;
        }

        // Враги: не чаще одного раза в enemySpawnInterval и не больше лимита сложности.
        if (Time.time >= nextEnemySpawnTime)
        {
            TrySpawnEnemy();
            nextEnemySpawnTime = Time.time + enemySpawnInterval;
        }
    }

    public void StartGame()
    {
        if (isStarted)
            return;

        isStarted = true;
        isGameOver = false;
        score = 0;
        lives = startingLives;
        shields = 0;

        startTime = Time.time;
        nextBonusTime = startTime + bonusInterval;
        nextEnemySpawnTime = startTime + firstEnemyDelay;

        if (menu != null)
            menu.SetActive(false);
        if (ship != null)
            ship.SetActive(true);

        UpdateAllUI();
    }

    public void IncreaseScore(int increment)
    {
        if (!isStarted || isGameOver)
            return;

        score += increment;
        if (scoreText != null)
            scoreText.text = "Score: " + score;
    }

    public void AddShield()
    {
        if (!isStarted || isGameOver)
            return;

        shields++;
        UpdateShieldsUI();
    }

    /// <summary>
    /// Корабль получил удар. Сначала тратится щит; когда щитов нет — жизнь.
    /// При нуле жизней корабль взрывается и игра заканчивается.
    /// </summary>
    public bool PlayerTookHit()
    {
        if (!isStarted || isGameOver)
            return false;

        if (shields > 0)
        {
            shields--;
            UpdateShieldsUI();
            return true;
        }

        lives--;
        UpdateLivesUI();
        if (lives <= 0)
        {
            lives = 0;
            UpdateLivesUI();
            EndGame();
        }
        return true;
    }

    private void SpawnMedkit()
    {
        if (medkitPrefab == null)
            return;
        float x = Random.Range(-spawnHalfWidth, spawnHalfWidth);
        // Поворот берём из префаба: спрайт развёрнут в плоскость XZ.
        Instantiate(medkitPrefab, new Vector3(x, 0f, 52f), medkitPrefab.transform.rotation);
    }

    private void TrySpawnEnemy()
    {
        if (enemyPrefab == null)
            return;

        int maxEnemies = DifficultyController.Instance != null
            ? DifficultyController.Instance.maxEnemies : 1;
        int aliveEnemies = Object.FindObjectsByType<EnemyShipScript>().Length;
        if (aliveEnemies >= maxEnemies)
            return;

        float x = Random.Range(-spawnHalfWidth, spawnHalfWidth);
        Instantiate(enemyPrefab, new Vector3(x, 0f, 56f), Quaternion.identity);
    }

    private void EndGame()
    {
        if (isGameOver)
            return;

        isGameOver = true;

        if (shipExplosionPrefab != null && ship != null)
            Instantiate(shipExplosionPrefab, ship.transform.position, Quaternion.identity);

        if (shieldVisual != null)
            shieldVisual.SetActive(false);
        if (ship != null)
            ship.SetActive(false);

        // После гибели корабля вверху остаётся итоговая продолжительность игры.
        if (timeText != null)
            timeText.text = "Время: " + (Time.time - startTime).ToString("0.0") + " с";
    }

    private void UpdateLivesUI()
    {
        if (livesText != null)
            livesText.text = "Жизни: " + lives;
    }

    private void UpdateShieldsUI()
    {
        if (shieldsText != null)
            shieldsText.text = "Щиты: " + shields;

        if (shieldVisual != null)
        {
            bool active = shields > 0 && isStarted && !isGameOver;
            shieldVisual.SetActive(active);
            if (active)
            {
                float scale = shieldBaseScale + Mathf.Max(0, shields - 1) * shieldScalePerExtra;
                shieldVisual.transform.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }

    private void UpdateAllUI()
    {
        if (scoreText != null)
            scoreText.text = "Score: " + score;
        if (timeText != null)
            timeText.text = "Время: 0.0 с";
        UpdateLivesUI();
        UpdateShieldsUI();
        if (bonusText != null)
            bonusText.text = "Бонус через: 10 с";
    }
}
