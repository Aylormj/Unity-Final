using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;

    [Header("Distance")]
    public float distance = 8f;
    public float minDistance = 3f;
    public float maxDistance = 20f;

    [Header("Rotation")]
    public float mouseSensitivity = 3f;
    public float minPitch = 10f;    // how low you can look
    public float maxPitch = 80f;    // how high you can look

    [Header("Smoothing")]
    public float followSpeed = 10f;

    private float yaw = 0f;     // horizontal angle (left/right)
    private float pitch = 30f;  // vertical angle (up/down)

    void Start()
    {
        // Initialize angles from current camera rotation so there's no snap on start
        yaw   = transform.eulerAngles.y;
        pitch = transform.eulerAngles.x;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Read mouse delta
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // Scroll wheel zooms
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        distance = Mathf.Clamp(distance - scroll * 5f, minDistance, maxDistance);

        // Update angles
        yaw   += mouseX;
        pitch -= mouseY;                          // subtract so moving up tilts up
        pitch  = Mathf.Clamp(pitch, minPitch, maxPitch);

        // Calculate camera position
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desiredPosition = target.position - (rotation * Vector3.forward * distance);

        // Smooth follow
        transform.position = Vector3.Lerp(transform.position, desiredPosition, followSpeed * Time.deltaTime);
        transform.LookAt(target.position);
    }
}