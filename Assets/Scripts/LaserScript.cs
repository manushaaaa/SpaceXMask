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
        // Летим вдоль локальной оси Z: основной лазер направлен вверх, а боковые
        // пушки разворачиваются на ±45° вокруг Y.
        body.linearVelocity = transform.forward * speed;
    }
}
