using UnityEngine;

/// <summary>
/// Лазерный выстрел летит вперёд по оси Z сразу после создания.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class LaserScript : MonoBehaviour
{
    public float speed = 60f;

    private Rigidbody body;

    private void Start()
    {
        body = GetComponent<Rigidbody>();
        body.linearVelocity = new Vector3(0f, 0f, speed);
    }
}
