using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShipScript : MonoBehaviour
{
    public float speed = 42f;
    public float tilt = 0.5f;
    Rigidbody Ship;
    public float xMin = -28f, xMax = 28f, zMin = -48f, zMax = 30f;

    [Tooltip("Необязательный перенос через край. По умолчанию выключен: у границ корабль останавливается.")]
    public bool wrapAround = false;

    [Header("Стрельба (урок 2)")]
    [Tooltip("Префаб лазерного выстрела.")]
    public GameObject LaserShot;
    [Tooltip("Точка вылета лазера на носу корабля.")]
    public Transform LaserGun;
    [Tooltip("Задержка между выстрелами в секундах.")]
    public float shotDelay = 0.3f;
    private float nextShotTime;

    [Header("Боковые пушки (финальное ДЗ)")]
    [Tooltip("Левая боковая пушка: выстрел влево-вверх под 45°.")]
    public Transform LaserGunLeft;
    [Tooltip("Правая боковая пушка: выстрел вправо-вверх под 45°.")]
    public Transform LaserGunRight;
    [Tooltip("Пауза боковых пушек: в 4 раза меньше основной (0.3 / 4 = 0.075 с).")]
    public float sideShotDelay = 0.075f;
    [Tooltip("Размер бокового выстрела относительно основного.")]
    public float sideShotScale = 0.25f;
    private float nextSideShotTime;

    // Start is called before the first frame update
    void Start()
    {
        Ship = GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        GameControllerScript game = GameControllerScript.Instance;
        if (game == null || !game.isStarted || game.isGameOver)
            return;

        float moveVertical = Input.GetAxis("Vertical");
        float moveHorizontal = Input.GetAxis("Horizontal");

        Ship.linearVelocity = new Vector3(moveHorizontal, 0, moveVertical) * speed;

        float restrictedX = Ship.position.x;
        float restrictedZ = Ship.position.z;

        if (wrapAround)
        {
            if (restrictedX > xMax)
                restrictedX = xMin + (restrictedX - xMax);
            else if (restrictedX < xMin)
                restrictedX = xMax - (xMin - restrictedX);

            if (restrictedZ > zMax)
                restrictedZ = zMin + (restrictedZ - zMax);
            else if (restrictedZ < zMin)
                restrictedZ = zMax - (zMin - restrictedZ);
        }

        restrictedX = Mathf.Clamp(restrictedX, xMin, xMax);
        restrictedZ = Mathf.Clamp(restrictedZ, zMin, zMax);
        Ship.position = new Vector3(restrictedX, 0, restrictedZ);

        Ship.rotation = Quaternion.Euler(Ship.linearVelocity.z * tilt, 0, -Ship.linearVelocity.x * tilt);

        // Fire1 — левая кнопка мыши (стандартная ось Unity); выстрел с паузой shotDelay.
        if (Input.GetButton("Fire1"))
        {
            if (Time.time > nextShotTime && LaserShot != null && LaserGun != null)
            {
                Instantiate(LaserShot, LaserGun.position, Quaternion.identity);
                nextShotTime = Time.time + shotDelay;
            }

            // Боковые пушки: в 4 раза меньше, в 4 раза чаще, под углом ±45°.
            if (Time.time > nextSideShotTime && LaserShot != null)
            {
                FireSideGun(LaserGunLeft, -45f);
                FireSideGun(LaserGunRight, 45f);
                nextSideShotTime = Time.time + sideShotDelay;
            }
        }
    }

    private void FireSideGun(Transform gun, float yaw)
    {
        if (gun == null)
            return;

        GameObject shot = Instantiate(LaserShot, gun.position, Quaternion.Euler(0f, yaw, 0f));
        shot.transform.localScale = Vector3.one * sideShotScale;

        // Боковые пушки стреляют намного чаще, поэтому их звук тише.
        AudioSource shotAudio = shot.GetComponent<AudioSource>();
        if (shotAudio != null)
            shotAudio.volume = 0.12f;
    }
}
