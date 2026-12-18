using UnityEngine;

/// <summary>
/// Бесконечная прокрутка фона. Два одинаковых полотна лежат рядом (второе — дочерний
/// BackgroundCopy со сдвигом 200 единиц), поэтому возврат к началу не виден игроку.
/// </summary>
public class ScrollerScript : MonoBehaviour
{
    public float speed = 18f;

    private Vector3 startPosition;

    private void Start()
    {
        startPosition = transform.position;
    }

    private void Update()
    {
        float offset = Mathf.Repeat(speed * Time.time, 200f);
        startPosition.z = -offset;
        transform.position = startPosition;
    }
}
