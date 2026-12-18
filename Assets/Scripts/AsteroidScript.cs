using UnityEngine;

/// <summary>
/// Астероид случайно вращается и летит к игроку. При столкновении с лазером игрока
/// приносит очки, с кораблём — наносит урон через GameController, а с другим
/// астероидом или вражеским кораблём взрывается и уничтожает оба объекта.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class AsteroidScript : MonoBehaviour
{
    [Header("Движение")]
    public float rotationSpeed = 20f;
    public float minSpeed = 30f;
    public float maxSpeed = 50f;

    [Header("Очки и эффекты")]
    [Tooltip("Сколько очков даёт сбитый лазером астероид.")]
    public int pointValue = 10;
    [Tooltip("Префаб взрыва астероида.")]
    public GameObject AsteroidExplosion;

    private Rigidbody asteroidBody;
    private float size;
    private bool hasExploded;

    private void Start()
    {
        asteroidBody = GetComponent<Rigidbody>();

        // Астероиды бывают случайного размера — от 60% до 150%.
        size = Random.Range(0.6f, 1.5f);
        transform.localScale *= size;

        asteroidBody.angularVelocity = Random.onUnitSphere * rotationSpeed;

        float speed = Random.Range(minSpeed, maxSpeed);
        if (DifficultyController.Instance != null)
            speed *= DifficultyController.Instance.asteroidSpeedMultiplier;
        asteroidBody.linearVelocity = new Vector3(0f, 0f, -speed);
    }

    private void OnTriggerEnter(Collider other)
    {
        // Граница — технический объект: сама уничтожит астероид, когда тот выйдет за
        // её пределы. Здесь взрывать и удалять границу нельзя.
        if (other.CompareTag("GameBoundary"))
            return;

        if (hasExploded)
            return;

        AsteroidScript otherAsteroid = other.GetComponent<AsteroidScript>();
        if (otherAsteroid != null && otherAsteroid.hasExploded)
            return;

        // Реагируем только на игровые объекты. Бонусы, вражеские снаряды и прочая
        // техника не должны случайно взрывать астероид.
        bool isPlayer = other.CompareTag("Player");
        bool isLaser = other.CompareTag("Laser");
        bool isEnemy = other.CompareTag("Enemy");
        bool isAsteroid = otherAsteroid != null;
        if (!isPlayer && !isLaser && !isEnemy && !isAsteroid)
            return;

        hasExploded = true;

        if (AsteroidExplosion != null)
        {
            GameObject explosion = Instantiate(AsteroidExplosion, transform.position, Quaternion.identity);
            explosion.transform.localScale *= size;
            Destroy(explosion, 8f);
        }

        if (isPlayer)
        {
            // Корабль не уничтожаем здесь: урон и смерть обрабатывает GameController
            // (сначала расходуется щит, потом жизнь).
            GameControllerScript game = GameControllerScript.Instance;
            if (game != null)
                game.PlayerTookHit();
        }
        else
        {
            if (isLaser)
            {
                GameControllerScript game = GameControllerScript.Instance;
                if (game != null)
                    game.IncreaseScore(pointValue);
            }
            Destroy(other.gameObject);
        }

        Destroy(gameObject);
    }
}
