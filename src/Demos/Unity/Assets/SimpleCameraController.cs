using UnityEngine;
using UnityEngine.InputSystem;

// Scene-view-like runtime camera controller supporting Input System shortcuts.
public sealed class SimpleCameraController : MonoBehaviour
{
    [SerializeField] private float panSpeed = 0.01f;
    [SerializeField] private float orbitSpeed = 0.12f;
    [SerializeField] private float zoomSpeed = 0.004f;
    [SerializeField] private float flyBaseSpeed = 8f;
    [SerializeField] private float shiftMultiplier = 3f;
    [SerializeField] private float altZoomSpeed = 0.015f;
    [SerializeField] private float minPitch = -89f;
    [SerializeField] private float maxPitch = 89f;
    [SerializeField] private float initialPivotDistance = 10f;

    private float yaw;
    private float pitch;
    private float pivotDistance;
    private bool cursorCaptured;

    private void Awake()
    {
        // Initialize angles and orbit pivot distance from the current camera transform.
        var angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x > 180f ? angles.x - 360f : angles.x;
        pivotDistance = Mathf.Max(0.5f, initialPivotDistance);
    }

    private void OnDisable()
    {
        ReleaseCursor();
    }

    private void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }

        var keyboard = Keyboard.current;
        bool shift = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        bool ctrl = keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed);
        bool alt = keyboard != null && (keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed);

        bool rmb = mouse.rightButton.isPressed;
        bool mmb = mouse.middleButton.isPressed;
        bool lmb = mouse.leftButton.isPressed;

        bool wantsCapture = rmb || mmb || (alt && lmb);
        if (wantsCapture != cursorCaptured)
        {
            if (wantsCapture)
            {
                CaptureCursor();
            }
            else
            {
                ReleaseCursor();
            }
        }

        var delta = mouse.delta.ReadValue();
        float speedScale = GetSpeedScale(shift, ctrl);
        float screenScale = Screen.height > 0 ? 1080f / Screen.height : 1f;

        if (alt && lmb)
        {
            // Alt + LMB orbits around the current pivot point.
            OrbitAroundPivot(delta, orbitSpeed * screenScale);
        }
        else if (alt && rmb)
        {
            // Alt + RMB dollies smoothly toward/away from the pivot point.
            ZoomPivot(delta.x - delta.y, altZoomSpeed * speedScale);
        }
        else if (rmb)
        {
            // RMB looks around and optionally flies with WASD/QE.
            LookAround(delta, orbitSpeed * screenScale);
            HandleFlyMovement(keyboard, flyBaseSpeed * speedScale);
        }

        if (mmb || (shift && rmb && !alt))
        {
            // MMB pans parallel to the camera plane.
            Pan(delta, panSpeed * speedScale * screenScale);
        }

        HandleScrollZoom(mouse, speedScale);
    }

    private float GetSpeedScale(bool shift, bool ctrl)
    {
        // Match Scene view modifiers: Shift accelerates, Ctrl slows down.
        float scale = 1f;
        if (shift)
        {
            scale *= shiftMultiplier;
        }
        if (ctrl)
        {
            scale *= 0.25f;
        }
        return scale;
    }

    private void LookAround(Vector2 delta, float sensitivity)
    {
        yaw += delta.x * sensitivity;
        pitch = Mathf.Clamp(pitch - delta.y * sensitivity, minPitch, maxPitch);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void OrbitAroundPivot(Vector2 delta, float sensitivity)
    {
        Vector3 pivot = transform.position + transform.forward * pivotDistance;
        yaw += delta.x * sensitivity;
        pitch = Mathf.Clamp(pitch - delta.y * sensitivity, minPitch, maxPitch);

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        transform.SetPositionAndRotation(pivot - rot * Vector3.forward * pivotDistance, rot);
    }

    private void Pan(Vector2 delta, float scale)
    {
        // Move along camera right/up axes like dragging in the Scene view.
        Vector3 move = (-transform.right * delta.x - transform.up * delta.y) * scale;
        transform.position += move;
    }

    private void HandleFlyMovement(Keyboard keyboard, float speed)
    {
        if (keyboard == null)
        {
            return;
        }

        Vector3 dir = Vector3.zero;
        if (keyboard.wKey.isPressed) dir += transform.forward;
        if (keyboard.sKey.isPressed) dir -= transform.forward;
        if (keyboard.dKey.isPressed) dir += transform.right;
        if (keyboard.aKey.isPressed) dir -= transform.right;
        if (keyboard.eKey.isPressed) dir += Vector3.up;
        if (keyboard.qKey.isPressed) dir -= Vector3.up;

        if (dir.sqrMagnitude > 0.0001f)
        {
            transform.position += dir.normalized * (speed * Time.unscaledDeltaTime);
        }
    }

    private void HandleScrollZoom(Mouse mouse, float speedScale)
    {
        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.0001f)
        {
            ZoomPivot(scroll, zoomSpeed * speedScale);
        }
    }

    private void ZoomPivot(float amount, float scale)
    {
        float deltaDist = amount * scale * Mathf.Max(1f, pivotDistance * 0.25f);
        pivotDistance = Mathf.Clamp(pivotDistance - deltaDist, 0.5f, 500f);
        transform.position += transform.forward * deltaDist;
    }

    private void CaptureCursor()
    {
        cursorCaptured = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void ReleaseCursor()
    {
        cursorCaptured = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}