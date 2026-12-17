using UnityEngine;

/// <summary>
/// Удаляет лазеры и астероиды, которые вылетели за пределы игрового поля.
/// </summary>
public class BoundaryScript : MonoBehaviour
{
    private void OnTriggerExit(Collider other)
    {
        Destroy(other.gameObject);
    }
}
