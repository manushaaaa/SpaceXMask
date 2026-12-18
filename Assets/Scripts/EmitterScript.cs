using UnityEngine;

/// <summary>
/// Эмиттер астероидов: раз в случайный промежуток времени создаёт один из типов
/// астероидов в случайной точке по ширине эмиттера. До старта игры не работает.
/// </summary>
public class EmitterScript : MonoBehaviour
{
    [Tooltip("Три типа астероидов: малый, средний и крупный.")]
    public GameObject[] Asteroids;
    [Tooltip("Минимальная задержка между запусками, сек.")]
    public float minDelay = 0.3f;
    [Tooltip("Максимальная задержка между запусками, сек.")]
    public float maxDelay = 0.9f;

    private float nextLaunchTime;

    private void Update()
    {
        GameControllerScript game = GameControllerScript.Instance;
        if (game == null || !game.isStarted || game.isGameOver)
            return;

        if (Time.time > nextLaunchTime && Asteroids != null && Asteroids.Length > 0)
        {
            float halfWidth = transform.localScale.x / 2f;
            float positionX = Random.Range(-halfWidth, halfWidth);
            GameObject asteroid = Asteroids[Random.Range(0, Asteroids.Length)];

            Instantiate(asteroid,
                new Vector3(positionX, 0f, transform.position.z),
                Quaternion.identity);

            nextLaunchTime = Time.time + Random.Range(minDelay, maxDelay);
        }
    }
}
