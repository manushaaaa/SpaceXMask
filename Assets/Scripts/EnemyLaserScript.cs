using UnityEngine;

/// <summary>
/// Выстрел вражеского корабля. Летит по направлению, заданному в момент выстрела,
/// и не является самонаводящимся. Урон кораблю наносит только тег Player.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class EnemyLaserScript : MonoBehaviour
{
    private Rigidbody body;
    private bool hasHit;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    public void Initialize(Vector3 direction, float speed)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector3.back;
        direction.Normalize();

        transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        body.linearVelocity = direction * speed;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasHit || !other.CompareTag("Player"))
            return;

        hasHit = true;
        if (GameControllerScript.Instance != null)
            GameControllerScript.Instance.PlayerTookHit();
        Destroy(gameObject);
    }
}
