using UnityEngine;

/// <summary>
/// Эмиттер астероидов: раз в случайный промежуток времени создаёт астероид
/// в случайной точке по ширине эмиттера.
/// </summary>
public class EmitterScript : MonoBehaviour
{
    [Tooltip("Префаб астероида.")]
    public GameObject Asteroid;
    [Tooltip("Минимальная задержка между запусками, сек.")]
    public float minDelay = 0.3f;
    [Tooltip("Максимальная задержка между запусками, сек.")]
    public float maxDelay = 0.9f;

    private float nextLaunchTime;

    private void Update()
    {
        if (Time.time > nextLaunchTime && Asteroid != null)
        {
            float halfWidth = transform.localScale.x / 2f;
            float positionX = Random.Range(-halfWidth, halfWidth);

            Instantiate(Asteroid,
                new Vector3(positionX, 0f, transform.position.z),
                Quaternion.identity);

            nextLaunchTime = Time.time + Random.Range(minDelay, maxDelay);
        }
    }
}
