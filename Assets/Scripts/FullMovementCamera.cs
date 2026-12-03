using UnityEngine;

public class FullMovementCamera : MonoBehaviour
{
    public Transform lookAt;   // Player target

    [Header("Settings")]
    public float mouseSensitivity = 2.0f;
    public float zoomSensitivity = 1.0f;

    [Header("Clamping")]
    public float minYAngle = -40f; // How far down you can look
    public float maxYAngle = 60f;  // How far up you can look

    [Header("Positioning")]
    [SerializeField] private float heightOffset = 1.5f;     // Height above player's root position
    [SerializeField] private float distance = 4.0f;         // Distance behind player
    [SerializeField] private float minZoom = 2.0f;
    [SerializeField] private float maxZoom = 8.0f;

    private float currentX = 0.0f;
    private float currentY = 0.0f;
    private float currentZoomDistance;

    private void Start()
    {
        // Lock and hide cursor for third-person shooter control
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        currentZoomDistance = distance;
    }

    private void Update()
    {
        // Press Escape if you ever need to unlock your cursor for UI/testing
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Mouse look inputs (Inverted Mouse Y by subtracting instead of adding)
        currentX += Input.GetAxis("Mouse X") * mouseSensitivity;
        currentY -= Input.GetAxis("Mouse Y") * mouseSensitivity;

        // Clamp vertical angle so the camera doesn't flip over
        currentY = Mathf.Clamp(currentY, minYAngle, maxYAngle);
    }

    private void LateUpdate()
    {
        if (lookAt == null) return;

        // Handle zooming smoothly with the mouse scroll wheel
        float scroll = Input.mouseScrollDelta.y;
        if (scroll != 0)
        {
            currentZoomDistance -= scroll * zoomSensitivity;
            currentZoomDistance = Mathf.Clamp(currentZoomDistance, minZoom, maxZoom);
        }

        // 1. Determine the focus point on the player (e.g., chest/head height)
        Vector3 focusPoint = lookAt.position + Vector3.up * heightOffset;

        // 2. Calculate the rotation based on mouse X and Y movement
        Quaternion rotation = Quaternion.Euler(currentY, currentX, 0);

        // 3. Position the camera behind the focus point at the correct zoom distance
        Vector3 negDistance = new Vector3(0.0f, 0.0f, -currentZoomDistance);
        Vector3 finalPosition = rotation * negDistance + focusPoint;

        transform.position = finalPosition;
        transform.rotation = rotation;
    }
}