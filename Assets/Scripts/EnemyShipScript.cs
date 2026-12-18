using UnityEngine;

/// <summary>
/// Вражеский корабль: летит к игроку, периодически меняет направление, стреляет
/// несамонаводящимися снарядами в сторону игрока. Уязвим для лазера игрока.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class EnemyShipScript : MonoBehaviour
{
    [Header("Движение")]
    public float speed = 14f;
    public float directionChangeMin = 1.2f;
    public float directionChangeMax = 2.2f;

    [Header("Стрельба")]
    public float shootInterval = 1.7f;
    public float shotSpeed = 30f;
    public GameObject EnemyLaserPrefab;

    [Header("Гибель")]
    public int pointValue = 25;
    public GameObject ExplosionPrefab;

    private Rigidbody body;
    private Transform target;
    private float nextDirectionChangeTime;
    private float nextShotTime;
    private bool hasExploded;

    private void Start()
    {
        body = GetComponent<Rigidbody>();
        GameControllerScript game = GameControllerScript.Instance;
        if (game != null && game.ship != null)
            target = game.ship.transform;
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                target = player.transform;
        }

        nextShotTime = Time.time + Random.Range(0.6f, shootInterval);
        ChooseNewDirection();
    }

    private void Update()
    {
        GameControllerScript game = GameControllerScript.Instance;
        if (game == null || !game.isStarted || game.isGameOver)
            return;

        if (Time.time >= nextDirectionChangeTime)
            ChooseNewDirection();

        if (Time.time >= nextShotTime)
        {
            Shoot();
            nextShotTime = Time.time + shootInterval;
        }
    }

    private void ChooseNewDirection()
    {
        if (body == null)
            return;

        Vector3 direction = Vector3.back;
        if (target != null)
        {
            direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
                direction = Vector3.back;
        }
        direction.Normalize();

        float multiplier = DifficultyController.Instance != null
            ? DifficultyController.Instance.enemySpeedMultiplier : 1f;
        body.linearVelocity = direction * (speed * multiplier);
        transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        nextDirectionChangeTime = Time.time + Random.Range(directionChangeMin, directionChangeMax);
    }

    private void Shoot()
    {
        if (EnemyLaserPrefab == null || target == null)
            return;

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f)
            return;
        direction.Normalize();

        float multiplier = DifficultyController.Instance != null
            ? DifficultyController.Instance.enemyShotSpeedMultiplier : 1f;

        // Снаряд летит в плоскости коллайдера корабля (она ниже корня модели).
        Vector3 firePosition = new Vector3(transform.position.x, -4.0f, transform.position.z)
                               + direction * 3.5f;
        GameObject shot = Instantiate(EnemyLaserPrefab, firePosition,
            Quaternion.LookRotation(direction, Vector3.up));
        EnemyLaserScript laser = shot.GetComponent<EnemyLaserScript>();
        if (laser != null)
            laser.Initialize(direction, shotSpeed * multiplier);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasExploded || other.CompareTag("GameBoundary"))
            return;

        // Столкновение «враг × астероид» обрабатывает AsteroidScript, чтобы не было
        // двойного взрыва. Он же уничтожает этого врага.
        if (other.GetComponent<AsteroidScript>() != null)
            return;

        if (other.CompareTag("Player"))
        {
            if (GameControllerScript.Instance != null)
                GameControllerScript.Instance.PlayerTookHit();
            Explode();
            return;
        }

        if (other.CompareTag("Laser"))
        {
            if (GameControllerScript.Instance != null)
                GameControllerScript.Instance.IncreaseScore(pointValue);
            Destroy(other.gameObject);
            Explode();
            return;
        }

        EnemyShipScript otherEnemy = other.GetComponent<EnemyShipScript>();
        if (otherEnemy != null)
        {
            if (otherEnemy == this || otherEnemy.hasExploded)
                return;
            otherEnemy.Explode();
            Explode();
        }
    }

    public void Explode()
    {
        if (hasExploded)
            return;
        hasExploded = true;

        if (ExplosionPrefab != null)
        {
            GameObject explosion = Instantiate(ExplosionPrefab, transform.position, Quaternion.identity);
            Destroy(explosion, 8f);
        }
        Destroy(gameObject);
    }
}
