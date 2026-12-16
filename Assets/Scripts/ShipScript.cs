using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShipScript : MonoBehaviour
{
    public float speed = 42f;
    public float tilt = 0.5f;
    Rigidbody Ship;
    public float xMin = -28f, xMax = 28f, zMin = -48f, zMax = 30f;

    [Tooltip("Домашнее задание урока 1: плавный переход корабля через границы игрового поля.")]
    public bool wrapAround = true;

    // Start is called before the first frame update
    void Start()
    {
        Ship = GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        float moveVertical = Input.GetAxis("Vertical");
        float moveHorizontal = Input.GetAxis("Horizontal");

        Ship.velocity = new Vector3(moveHorizontal, 0, moveVertical) * speed;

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

        Ship.rotation = Quaternion.Euler(Ship.velocity.z * tilt, 0, -Ship.velocity.x * tilt);
    }
}
