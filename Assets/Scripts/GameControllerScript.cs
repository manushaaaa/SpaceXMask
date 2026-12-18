using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Центральная логика игры: меню и старт, счёт, жизни и щиты, время, бонусы,
/// появление врагов, окончание игры и перезапуск сцены.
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
    public Text difficultyText;
    public GameObject menu;
    public Button startButton;
    public GameObject gameOverPanel;
    public Text finalScoreText;
    public Text finalTimeText;
    public Button restartButton;

    [Header("Игрок")]
    public GameObject ship;
    public GameObject shieldVisual;
    public GameObject shipExplosionPrefab;
    public int startingLives = 3;
    public int maxShields = 3;
    public float invulnerabilityAfterHit = 0.9f;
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
    private float finalTime;
    private float invulnerableUntil;
    private float nextBonusTime;
    private float nextEnemySpawnTime;
    private Coroutine flickerCoroutine;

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
        if (restartButton != null)
            restartButton.onClick.AddListener(RestartGame);

        if (menu != null)
            menu.SetActive(true);
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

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

        if (difficultyText != null && DifficultyController.Instance != null)
            difficultyText.text = "Сложность: " + DifficultyController.Instance.level;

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
        invulnerableUntil = 0f;

        startTime = Time.time;
        nextBonusTime = startTime + bonusInterval;
        nextEnemySpawnTime = startTime + firstEnemyDelay;

        if (menu != null)
            menu.SetActive(false);
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
        if (ship != null)
            ship.SetActive(true);

        if (DifficultyController.Instance != null)
            DifficultyController.Instance.ResetDifficulty();

        UpdateAllUI();
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void IncreaseScore(int increment)
    {
        if (!isStarted || isGameOver)
            return;

        score += increment;
        if (scoreText != null)
            scoreText.text = "Score: " + score;
    }

    /// <summary>Вызывается при подборе аптечки. Даёт один щит (не больше maxShields).</summary>
    public void AddShield()
    {
        if (!isStarted || isGameOver)
            return;

        shields = Mathf.Min(shields + 1, maxShields);
        UpdateShieldsUI();
    }

    /// <summary>
    /// Корабль получил удар. Сначала тратится щит; когда щитов нет — жизнь.
    /// При нуле жизней запускается взрыв и экран окончания игры.
    /// </summary>
    public bool PlayerTookHit()
    {
        if (!isStarted || isGameOver || Time.time < invulnerableUntil)
            return false;

        if (shields > 0)
        {
            shields--;
            UpdateShieldsUI();
            invulnerableUntil = Time.time + invulnerabilityAfterHit;
            StartFlicker();
            return true;
        }

        lives--;
        if (lives <= 0)
        {
            lives = 0;
            UpdateLivesUI();
            EndGame();
            return true;
        }

        UpdateLivesUI();
        invulnerableUntil = Time.time + invulnerabilityAfterHit;
        StartFlicker();
        return true;
    }

    private void SpawnMedkit()
    {
        if (medkitPrefab == null)
            return;
        float x = Random.Range(-spawnHalfWidth, spawnHalfWidth);
        // Берём поворот из префаба (спрайт развёрнут в плоскость XZ), иначе
        // Instantiate с Quaternion.identity повернёт его ребром к камере.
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

    private void StartFlicker()
    {
        if (flickerCoroutine != null)
            StopCoroutine(flickerCoroutine);
        flickerCoroutine = StartCoroutine(FlickerShip());
    }

    private IEnumerator FlickerShip()
    {
        if (ship == null)
            yield break;

        Transform model = ship.transform.Find("Prefab5");
        if (model == null)
            yield break;

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        float finishTime = Time.time + invulnerabilityAfterHit;
        bool visible = false;
        while (Time.time < finishTime)
        {
            visible = !visible;
            foreach (Renderer renderer in renderers)
                renderer.enabled = visible;
            yield return new WaitForSeconds(0.07f);
        }

        foreach (Renderer renderer in renderers)
            renderer.enabled = true;
        flickerCoroutine = null;
    }

    private void EndGame()
    {
        if (isGameOver)
            return;

        isGameOver = true;
        finalTime = Time.time - startTime;

        if (flickerCoroutine != null)
        {
            StopCoroutine(flickerCoroutine);
            flickerCoroutine = null;
        }

        if (shipExplosionPrefab != null && ship != null)
            Instantiate(shipExplosionPrefab, ship.transform.position, Quaternion.identity);

        if (shieldVisual != null)
            shieldVisual.SetActive(false);
        if (ship != null)
            ship.SetActive(false);

        if (timeText != null)
            timeText.text = "Время: " + finalTime.ToString("0.0") + " с";
        if (bonusText != null)
            bonusText.text = "Бонус через: —";
        if (finalScoreText != null)
            finalScoreText.text = "Счёт: " + score;
        if (finalTimeText != null)
            finalTimeText.text = "Время: " + finalTime.ToString("0.0") + " с";
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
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
        if (difficultyText != null)
            difficultyText.text = "Сложность: 1";
    }
}
