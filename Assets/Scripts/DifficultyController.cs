using UnityEngine;

/// <summary>
/// Контроллер сложности. Уровень растёт со временем и задаёт множители скорости
/// астероидов, вражеских кораблей и их выстрелов, а также лимит врагов на поле.
/// </summary>
public class DifficultyController : MonoBehaviour
{
    public static DifficultyController Instance;

    public int level = 1;
    public int maxLevel = 6;
    public float levelDuration = 20f;

    [Header("Текущие значения сложности")]
    public float asteroidSpeedMultiplier = 1f;
    public float enemySpeedMultiplier = 1f;
    public float enemyShotSpeedMultiplier = 1f;
    public int maxEnemies = 1;

    private float nextLevelTime;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void ResetDifficulty()
    {
        level = 1;
        Apply();
        nextLevelTime = Time.time + levelDuration;
    }

    private void Apply()
    {
        int step = level - 1;
        asteroidSpeedMultiplier = 1f + step * 0.18f;
        enemySpeedMultiplier = 1f + step * 0.12f;
        enemyShotSpeedMultiplier = 1f + step * 0.10f;
        maxEnemies = Mathf.Min(4, 1 + step);
    }

    private void Update()
    {
        GameControllerScript game = GameControllerScript.Instance;
        if (game == null || !game.isStarted || game.isGameOver)
            return;

        if (level < maxLevel && Time.time >= nextLevelTime)
        {
            level++;
            Apply();
            nextLevelTime = Time.time + levelDuration;
        }
    }
}
