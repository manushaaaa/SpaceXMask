using UnityEngine;

/// <summary>
/// Контроллер сложности из п. 6.7 плана: единый объект с настройками скорости
/// астероидов, вражеских кораблей, их выстрелов и лимита врагов.
/// </summary>
public class DifficultyController : MonoBehaviour
{
    public static DifficultyController Instance;

    [Header("Значения сложности")]
    public float asteroidSpeedMultiplier = 1f;
    public float enemySpeedMultiplier = 1f;
    public float enemyShotSpeedMultiplier = 1f;
    [Min(1)] public int maxEnemies = 1;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
