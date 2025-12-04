using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Simple camera controller for free navigation
/// WASD for movement, Mouse for looking around
/// </summary>
public class SimpleCameraController : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Normal movement speed")]
    public float moveSpeed = 5f;

    [Tooltip("Sprint multiplier when holding Shift")]
    public float sprintMultiplier = 2f;

    [Tooltip("Slow movement multiplier when holding Ctrl")]
    public float slowMultiplier = 0.3f;

    [Header("Look Settings")]
    [Tooltip("Mouse sensitivity for looking around")]
    public float mouseSensitivity = 2f;

    [Tooltip("Enable mouse look (hold Right Mouse Button or toggle with Middle Mouse)")]
    public bool enableMouseLook = true;

    [Tooltip("Invert Y axis")]
    public bool invertY = false;

    [Tooltip("Smooth camera rotation")]
    public bool smoothRotation = true;

    [Tooltip("Rotation smoothing factor")]
    [Range(1f, 20f)]
    public float rotationSmoothing = 10f;

    [Header("Vertical Movement")]
    [Tooltip("Key for moving up (default: E)")]
    public bool useQEForVertical = true;

    [Header("Control Mode")]
    [Tooltip("Require right mouse button to be held for mouse look")]
    public bool requireRightMouseHold = true;

    private float rotationX = 0f;
    private float rotationY = 0f;
    private Vector3 targetRotation;
    private bool isMouseLookActive = false;

    void Start()
    {
        // Initialize rotation from current camera rotation
        Vector3 currentRotation = transform.eulerAngles;
        rotationX = currentRotation.y;
        rotationY = currentRotation.x;
        targetRotation = currentRotation;
    }

    void Update()
    {
        HandleMovement();
        HandleMouseLook();
    }

    void HandleMovement()
    {
        if (Keyboard.current == null)
            return;

        Vector3 movement = Vector3.zero;

        // Forward/Backward (W/S)
        if (Keyboard.current.wKey.isPressed)
            movement += transform.forward;
        if (Keyboard.current.sKey.isPressed)
            movement -= transform.forward;

        // Left/Right (A/D)
        if (Keyboard.current.aKey.isPressed)
            movement -= transform.right;
        if (Keyboard.current.dKey.isPressed)
            movement += transform.right;

        // Up/Down (Q/E or Space/Ctrl)
        if (useQEForVertical)
        {
            if (Keyboard.current.eKey.isPressed)
                movement += Vector3.up;
            if (Keyboard.current.qKey.isPressed)
                movement -= Vector3.up;
        }
        else
        {
            if (Keyboard.current.spaceKey.isPressed)
                movement += Vector3.up;
            if (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed)
                movement -= Vector3.up;
        }

        // Calculate speed with modifiers
        float currentSpeed = moveSpeed;

        // Sprint with Shift
        if (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed)
        {
            currentSpeed *= sprintMultiplier;
        }
        // Slow movement with Ctrl (only if not using for vertical movement)
        else if (!useQEForVertical && (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed))
        {
            currentSpeed *= slowMultiplier;
        }
        // Alternative slow key (Alt)
        else if (Keyboard.current.leftAltKey.isPressed || Keyboard.current.rightAltKey.isPressed)
        {
            currentSpeed *= slowMultiplier;
        }

        // Apply movement
        if (movement.magnitude > 0)
        {
            transform.position += movement.normalized * currentSpeed * Time.deltaTime;
        }
    }

    void HandleMouseLook()
    {
        if (!enableMouseLook || Mouse.current == null)
            return;

        // Toggle mouse look with middle mouse button
        if (Mouse.current.middleButton.wasPressedThisFrame)
        {
            isMouseLookActive = !isMouseLookActive;
            UpdateCursorState();
        }

        // Check if right mouse button is held (if required)
        bool rightMouseHeld = Mouse.current.rightButton.isPressed;

        // Determine if mouse look should be active
        bool shouldLook = requireRightMouseHold ? rightMouseHeld : isMouseLookActive;

        if (shouldLook)
        {
            // Lock cursor while looking
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            // Get mouse delta
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();

            // Apply sensitivity
            float mouseX = mouseDelta.x * mouseSensitivity * 0.1f;
            float mouseY = mouseDelta.y * mouseSensitivity * 0.1f;

            // Invert Y if needed
            if (invertY)
                mouseY = -mouseY;

            // Update rotation
            rotationX += mouseX;
            rotationY -= mouseY;

            // Clamp vertical rotation
            rotationY = Mathf.Clamp(rotationY, -90f, 90f);

            // Apply rotation
            if (smoothRotation)
            {
                // Smooth rotation
                targetRotation = new Vector3(rotationY, rotationX, 0f);
                transform.rotation = Quaternion.Lerp(
                    transform.rotation,
                    Quaternion.Euler(targetRotation),
                    Time.deltaTime * rotationSmoothing
                );
            }
            else
            {
                // Instant rotation
                transform.rotation = Quaternion.Euler(rotationY, rotationX, 0f);
            }
        }
        else
        {
            // Release cursor when not looking
            if (Cursor.lockState != CursorLockMode.None && !isMouseLookActive)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        // ESC to release cursor
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            isMouseLookActive = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void UpdateCursorState()
    {
        if (isMouseLookActive)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void OnDisable()
    {
        // Make sure to release cursor when disabled
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnGUI()
    {
        // Show controls hint
        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.alignment = TextAnchor.UpperLeft;
        style.fontSize = 12;
        style.normal.textColor = Color.white;

        string controls = "Camera Controls:\n";
        controls += "WASD - Move\n";
        if (useQEForVertical)
            controls += "Q/E - Down/Up\n";
        else
            controls += "Space/Ctrl - Up/Down\n";
        controls += "Shift - Sprint\n";
        controls += "Alt - Slow\n";

        if (requireRightMouseHold)
            controls += "Hold Right Mouse - Look around\n";
        else
            controls += "Middle Mouse - Toggle look\n";

        controls += "ESC - Release cursor\n";

        GUI.Box(new Rect(Screen.width - 210, 10, 200, 160), controls, style);
    }
}
