using UnityEngine;

public class FirstPersonCamera : MonoBehaviour
{
    [Header("Camera Settings")]
    [SerializeField] private float mouse_sensitivity = 200f;
    [SerializeField] private float camera_height = 1.6f;

    [Header("Follow Target")]
    [SerializeField] private Transform follow_target;

    private float x_rotation = 0f;
    private bool camera_locked = true;

    void Start()
    {
        // Start with the mouse captured
        LockCamera();
    }

    void Update()
    {
        // Press Escape to release the mouse
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            UnlockCamera();
        }

        // Click to capture the mouse again
        if (!camera_locked && Input.GetMouseButtonDown(0))
        {
            LockCamera();
        }

        // Don't move the camera while the mouse is unlocked
        if (!camera_locked)
            return;

        if (follow_target == null)
            return;

        // Mouse movement
        float mouse_x = Input.GetAxis("Mouse X") * mouse_sensitivity * Time.deltaTime;
        float mouse_y = Input.GetAxis("Mouse Y") * mouse_sensitivity * Time.deltaTime;

        // Look up and down
        x_rotation -= mouse_y;
        x_rotation = Mathf.Clamp(x_rotation, -90f, 90f);

        // Look left and right
        follow_target.Rotate(Vector3.up * mouse_x);

        // Camera follows the target
        transform.position = follow_target.position + Vector3.up * camera_height;

        // Camera rotation
        transform.rotation = Quaternion.Euler(
            x_rotation,
            follow_target.eulerAngles.y,
            0f
        );
    }

    private void LockCamera()
    {
        camera_locked = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void UnlockCamera()
    {
        camera_locked = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}