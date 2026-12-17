using UnityEngine;

/// <summary>
/// Астероид случайно вращается и летит к игроку. При столкновении с лазером,
/// кораблём или другим астероидом взрывается и уничтожает оба объекта.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class AsteroidScript : MonoBehaviour
{
    [Header("Движение")]
    public float rotationSpeed = 20f;
    public float minSpeed = 30f;
    public float maxSpeed = 50f;

    [Header("Эффекты")]
    [Tooltip("Префаб взрыва астероида.")]
    public GameObject AsteroidExplosion;
    [Tooltip("Префаб взрыва корабля при столкновении с игроком.")]
    public GameObject ShipExplosion;

    private Rigidbody asteroidBody;
    private float size;
    private bool hasExploded;

    private void Start()
    {
        asteroidBody = GetComponent<Rigidbody>();

        // Урок 2: астероиды бывают случайного размера — от 60% до 150%.
        size = Random.Range(0.6f, 1.5f);
        transform.localScale *= size;

        asteroidBody.angularVelocity = Random.onUnitSphere * rotationSpeed;

        float speed = Random.Range(minSpeed, maxSpeed);
        asteroidBody.linearVelocity = new Vector3(0f, 0f, -speed);
    }

    private void OnTriggerEnter(Collider other)
    {
        // Граница игрового поля — технический объект: сама уничтожит астероид,
        // когда тот выйдет за её пределы. Здесь взрывать и удалять её нельзя.
        if (other.CompareTag("GameBoundary"))
            return;

        if (hasExploded)
            return;

        // Второй астероид из пары уже обработал это же столкновение.
        AsteroidScript otherAsteroid = other.GetComponent<AsteroidScript>();
        if (otherAsteroid != null && otherAsteroid.hasExploded)
            return;

        hasExploded = true;

        if (AsteroidExplosion != null)
        {
            GameObject explosion = Instantiate(AsteroidExplosion, transform.position, Quaternion.identity);
            explosion.transform.localScale *= size;
            Destroy(explosion, 8f);
        }

        if (other.CompareTag("Player") && ShipExplosion != null)
            Instantiate(ShipExplosion, other.transform.position, Quaternion.identity);

        Destroy(other.gameObject);
        Destroy(gameObject);
    }
}
