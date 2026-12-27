using UnityEngine;

/// <summary>
/// Draait een object (het AR-infokaartje) traag naar de camera, zoals de schildpad in Sea World (workshop 3).
/// </summary>
[DefaultExecutionOrder(1001)]   // na ARInfoCard, die het kaartje eerst verplaatst
public class LookAtCamera : MonoBehaviour
{
    public Transform arCamera;

    [Header("Settings")]
    public float turnSpeed = 6f;
    public bool keepUpright = true;

    void LateUpdate()
    {
        if (arCamera == null && Camera.main != null) arCamera = Camera.main.transform;
        if (arCamera == null) return;

        // Zelfde truc als in de workshop: (object - camera) in plaats van (camera - object),
        // want een world space Canvas is van achteren gezien leesbaar langs zijn +Z-as.
        Vector3 lookDirection = transform.position - arCamera.position;
        if (keepUpright) lookDirection.y = 0;

        if (lookDirection != Vector3.zero)
        {
            // keepUpright: recht volgens de wereld. Anders: recht volgens het scherm.
            Vector3 up = keepUpright ? Vector3.up : arCamera.up;
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection, up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * turnSpeed);
        }
    }
}
