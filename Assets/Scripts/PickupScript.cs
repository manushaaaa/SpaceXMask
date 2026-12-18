using UnityEngine;

/// <summary>
/// Аптечка-бонус: медленно летит вниз. При подборе кораблём добавляет один щит
/// и исчезает. Сама по себе не наносит урона и не сталкивается с препятствиями.
/// </summary>
public class PickupScript : MonoBehaviour
{
    public float fallSpeed = 9f;

    private void Update()
    {
        GameControllerScript game = GameControllerScript.Instance;
        if (game == null || !game.isStarted || game.isGameOver)
            return;

        transform.position += Vector3.back * (fallSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        GameControllerScript game = GameControllerScript.Instance;
        if (game == null || !game.isStarted || game.isGameOver)
            return;

        if (other.CompareTag("Player"))
        {
            game.AddShield();
            Destroy(gameObject);
        }
    }
}
