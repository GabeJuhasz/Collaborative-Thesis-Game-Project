using UnityEngine;

//Author : peter
//let the player look around with the mouse

public class FreeLook : MonoBehaviour
{
    public float sensitivity = 2f;

    private float yaw;
    private float pitch;

    void Start()
    {
        yaw = transform.localEulerAngles.y;
        pitch = Mathf.DeltaAngle(0f, transform.localEulerAngles.x);
        SetMouseLocked(Application.isFocused && Time.timeScale > 0f);
    }

    void LateUpdate()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Time.timeScale == 0f || !Application.isFocused)
        {
            SetMouseLocked(false);
            return;
        }

        // Click the game view to look around again.
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (Input.GetMouseButtonDown(0))
                SetMouseLocked(true);
            return;
        }

        yaw += Input.GetAxis("Mouse X") * sensitivity;
        pitch -= Input.GetAxis("Mouse Y") * sensitivity;
        transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            SetMouseLocked(false);
    }

    void OnDisable()
    {
        SetMouseLocked(false);
    }

    void SetMouseLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
