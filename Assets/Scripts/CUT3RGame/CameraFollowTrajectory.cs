using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>
/// Makes Unity camera follow the actual camera trajectory from CUT3R reconstruction
/// Reproduces the original video camera movement in Unity
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFollowTrajectory : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The FrameBasedPointCloudLoader that contains camera data")]
    public FrameBasedPointCloudLoader pointCloudLoader;

    [Tooltip("SimpleCameraController to disable when following trajectory")]
    public SimpleCameraController simpleCameraController;

    [Header("Playback Settings")]
    [Tooltip("Automatically follow current frame's camera")]
    public bool autoFollow = true;

    [Tooltip("Smoothly interpolate between camera poses")]
    public bool smoothTransition = true;

    [Tooltip("Transition speed (higher = faster)")]
    [Range(1f, 20f)]
    public float transitionSpeed = 10f;

    [Header("Camera Offset")]
    [Tooltip("Offset from the original camera position")]
    public Vector3 positionOffset = Vector3.zero;

    [Tooltip("Additional rotation offset (Euler angles)")]
    public Vector3 rotationOffset = Vector3.zero;

    [Header("Coordinate System Conversion")]
    [Tooltip("Convert from OpenGL (right-handed) to Unity (left-handed)")]
    public bool convertCoordinateSystem = true;

    [Tooltip("Apply Y-axis flip")]
    public bool flipY = false;

    [Header("Manual Control")]
    [Tooltip("Allow manual camera control (disables auto follow temporarily)")]
    public bool allowManualControl = true;

    [Tooltip("Mouse sensitivity for manual control")]
    public float mouseSensitivity = 2f;

    [Tooltip("Movement speed for manual control")]
    public float moveSpeed = 5f;

    [Header("Mouse Look Control (During Playback)")]
    [Tooltip("Enable mouse look control during playback (slight rotation only)")]
    public bool enableMouseLook = false;

    [Tooltip("Mouse look sensitivity (lower = less sensitive)")]
    [Range(0.1f, 5f)]
    public float mouseLookSensitivity = 1f;

    [Tooltip("Maximum rotation angle from original trajectory (degrees)")]
    [Range(1f, 45f)]
    public float maxLookAngle = 10f;

    [Tooltip("Smoothness of mouse look (higher = smoother)")]
    [Range(1f, 20f)]
    public float mouseLookSmooth = 5f;

    [Header("Mobile Touch Settings")]
    [Tooltip("Auto-adjust sensitivity for mobile devices")]
    public bool autoAdjustForMobile = true;

    [Tooltip("Touch sensitivity multiplier (applied on mobile)")]
    [Range(0.1f, 2f)]
    public float touchSensitivityMultiplier = 0.6f;

    [Header("Debug")]
    public bool showDebugInfo = true;
    public int currentCameraFrame = -1;

    private Camera mainCamera;
    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private bool isManualControl = false;
    private float rotationX = 0f;
    private float rotationY = 0f;

    // Mouse look control
    private float mouseLookX = 0f;
    private float mouseLookY = 0f;
    private Quaternion originalRotation;
    private bool wasMouseLookEnabled = false;

    void Start()
    {
        mainCamera = GetComponent<Camera>();

        // Find FrameBasedPointCloudLoader if not assigned
        if (pointCloudLoader == null)
        {
            pointCloudLoader = FindObjectOfType<FrameBasedPointCloudLoader>();
            if (pointCloudLoader == null)
            {
                Debug.LogError("FrameBasedPointCloudLoader not found! Please assign it in the inspector.");
                enabled = false;
                return;
            }
        }

        // Find SimpleCameraController if not assigned
        if (simpleCameraController == null)
        {
            simpleCameraController = GetComponent<SimpleCameraController>();
        }

        // Initialize with first frame's camera
        if (pointCloudLoader.frames.Count > 0)
        {
            UpdateTargetFromFrame(0);
            transform.position = targetPosition;
            transform.rotation = targetRotation;
        }

        // Initialize SimpleCameraController state based on autoFollow
        UpdateSimpleCameraControllerState();
    }

        /// <summary>
        /// [수정됨] OpenCV 좌표계(Y-Down, Right-Handed)를 Unity(Y-Up, Left-Handed)로 변환
        /// 해결책: World Y축을 반전시킴 (Scale 1, -1, 1)
        /// </summary>
        Matrix4x4 ConvertOpenCVToUnity(Matrix4x4 openCVMatrix)
        {
            // X축 유지, Y축 반전, Z축 유지 (Scale 1, -1, 1)
            // 이 변환은 OpenCV의 "Y-Down"을 Unity의 "Y-Up"으로 보정하고,
            // 동시에 Right-Handed -> Left-Handed 변환을 수행합니다.
            Matrix4x4 flipY = Matrix4x4.Scale(new Vector3(1, -1, 1));
            
            // 변환 순서: Flip * Matrix * Flip (좌표축 변경의 정석)
            return flipY * openCVMatrix * flipY;
        }

    void Update()
    {
        if (pointCloudLoader == null || pointCloudLoader.frames.Count == 0)
            return;

        // Check for arrow keys to enable autoFollow
        if (Keyboard.current != null)
        {
            if (Keyboard.current.leftArrowKey.wasPressedThisFrame ||
                Keyboard.current.rightArrowKey.wasPressedThisFrame ||
                Keyboard.current.upArrowKey.wasPressedThisFrame ||
                Keyboard.current.downArrowKey.wasPressedThisFrame)
            {
                // Re-enable auto follow when arrow keys are pressed
                if (!autoFollow)
                {
                    autoFollow = true;
                    UpdateSimpleCameraControllerState();
                    Debug.Log("Camera Follow: ENABLED (Arrow key pressed)");
                }
            }

            // Check for WASDQE keys to disable autoFollow and enable SimpleCameraController
            if (Keyboard.current.wKey.wasPressedThisFrame ||
                Keyboard.current.aKey.wasPressedThisFrame ||
                Keyboard.current.sKey.wasPressedThisFrame ||
                Keyboard.current.dKey.wasPressedThisFrame ||
                Keyboard.current.qKey.wasPressedThisFrame ||
                Keyboard.current.eKey.wasPressedThisFrame)
            {
                // Disable auto follow when WASDQE keys are pressed
                if (autoFollow)
                {
                    autoFollow = false;
                    UpdateSimpleCameraControllerState();
                    Debug.Log("Camera Follow: DISABLED (Manual movement key pressed)");
                }
            }
        }

        // Toggle manual control with right mouse button
        if (allowManualControl && Mouse.current != null)
        {
            if (Mouse.current.rightButton.wasPressedThisFrame)
            {
                isManualControl = !isManualControl;
                if (isManualControl)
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
        }

        if (isManualControl)
        {
            HandleManualControl();
        }
        else if (autoFollow)
        {
            // Follow the current frame's camera
            int frameIndex = pointCloudLoader.currentFrame;
            if (frameIndex != currentCameraFrame && frameIndex >= 0 && frameIndex < pointCloudLoader.frames.Count)
            {
                UpdateTargetFromFrame(frameIndex);
                currentCameraFrame = frameIndex;
            }

            // Smoothly move to target
            if (smoothTransition)
            {
                transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * transitionSpeed);

                // Apply mouse look if enabled
                Quaternion finalRotation = targetRotation;
                if (enableMouseLook)
                {
                    finalRotation = ApplyMouseLook(targetRotation);
                }

                transform.rotation = Quaternion.Slerp(transform.rotation, finalRotation, Time.deltaTime * transitionSpeed);
            }
            else
            {
                transform.position = targetPosition;

                // Apply mouse look if enabled
                if (enableMouseLook)
                {
                    transform.rotation = ApplyMouseLook(targetRotation);
                }
                else
                {
                    transform.rotation = targetRotation;
                }
            }
        }

        // Reset mouse look when disabled
        if (!enableMouseLook && wasMouseLookEnabled)
        {
            mouseLookX = 0f;
            mouseLookY = 0f;
        }
        wasMouseLookEnabled = enableMouseLook;
    }

    /// <summary>
    /// Update target position and rotation from a specific frame
    /// </summary>
    void UpdateTargetFromFrame(int frameIndex)
    {
        if (frameIndex < 0 || frameIndex >= pointCloudLoader.frames.Count)
            return;

        FrameData frame = pointCloudLoader.frames[frameIndex];
        if (frame.pose == null || frame.pose.Length != 16)
        {
            Debug.LogWarning($"Frame {frameIndex} has invalid pose data");
            return;
        }

        // Convert pose array to Matrix4x4
        Matrix4x4 poseMatrix = ArrayToMatrix4x4(frame.pose);

        // Convert coordinate system if needed
        if (convertCoordinateSystem)
        {
            poseMatrix = ConvertOpenCVToUnity(poseMatrix);
        }



        // Apply Y-flip if needed
        if (flipY)
        {
            Matrix4x4 flipMatrix = Matrix4x4.Scale(new Vector3(1, -1, 1));
            poseMatrix = flipMatrix * poseMatrix;
        }

        // Extract position and rotation
        targetPosition = poseMatrix.GetColumn(3);
        targetRotation = poseMatrix.rotation;

        // Apply offsets
        targetPosition += transform.TransformDirection(positionOffset);
        targetRotation *= Quaternion.Euler(rotationOffset);

        if (showDebugInfo)
        {
            Debug.Log($"Camera Frame {frameIndex}: Pos={targetPosition}, Rot={targetRotation.eulerAngles}");
        }
    }

    /// <summary>
    /// Apply mouse/touch look rotation (constrained to max angle)
    /// Supports both mouse and touchscreen input
    /// </summary>
    Quaternion ApplyMouseLook(Quaternion baseRotation)
    {
        Vector2 inputDelta = Vector2.zero;
        bool hasInput = false;

        // Try mouse input first
        if (Mouse.current != null)
        {
            inputDelta = Mouse.current.delta.ReadValue();
            hasInput = true;
        }
        // Fall back to touch input
        else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            inputDelta = Touchscreen.current.primaryTouch.delta.ReadValue();
            hasInput = true;
        }

        if (!hasInput)
            return baseRotation;

        // Apply sensitivity (with mobile adjustment if needed)
        float sensitivity = mouseLookSensitivity;
        if (autoAdjustForMobile && Application.isMobilePlatform && Touchscreen.current != null)
        {
            sensitivity *= touchSensitivityMultiplier;
        }

        // Update mouse look angles
        mouseLookX += inputDelta.x * sensitivity * 0.1f;
        mouseLookY -= inputDelta.y * sensitivity * 0.1f;

        // Clamp to max angle
        mouseLookX = Mathf.Clamp(mouseLookX, -maxLookAngle, maxLookAngle);
        mouseLookY = Mathf.Clamp(mouseLookY, -maxLookAngle, maxLookAngle);

        // Smoothly interpolate current values
        float smoothX = Mathf.Lerp(0f, mouseLookX, Time.deltaTime * mouseLookSmooth);
        float smoothY = Mathf.Lerp(0f, mouseLookY, Time.deltaTime * mouseLookSmooth);

        // Apply rotation offset to base rotation
        Quaternion mouseLookRotation = Quaternion.Euler(smoothY, smoothX, 0f);
        return baseRotation * mouseLookRotation;
    }

    /// <summary>
    /// Handle manual camera control
    /// </summary>
    void HandleManualControl()
    {
        if (Mouse.current == null || Keyboard.current == null)
            return;

        // Mouse look
        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        rotationX += mouseDelta.x * mouseSensitivity * 0.1f;
        rotationY -= mouseDelta.y * mouseSensitivity * 0.1f;
        rotationY = Mathf.Clamp(rotationY, -90f, 90f);

        transform.rotation = Quaternion.Euler(rotationY, rotationX, 0f);

        // Keyboard movement (WASD + QE for up/down)
        Vector3 movement = Vector3.zero;

        if (Keyboard.current.wKey.isPressed)
            movement += transform.forward;
        if (Keyboard.current.sKey.isPressed)
            movement -= transform.forward;
        if (Keyboard.current.aKey.isPressed)
            movement -= transform.right;
        if (Keyboard.current.dKey.isPressed)
            movement += transform.right;
        if (Keyboard.current.qKey.isPressed)
            movement -= transform.up;
        if (Keyboard.current.eKey.isPressed)
            movement += transform.up;

        // Sprint with Shift
        float speed = moveSpeed;
        if (Keyboard.current.leftShiftKey.isPressed)
            speed *= 2f;

        transform.position += movement.normalized * speed * Time.deltaTime;
    }

    /// <summary>
    /// Convert float array to Matrix4x4 (row-major)
    /// </summary>
    Matrix4x4 ArrayToMatrix4x4(float[] array)
    {
        if (array.Length != 16)
        {
            Debug.LogError("Array must have 16 elements for 4x4 matrix");
            return Matrix4x4.identity;
        }

        Matrix4x4 matrix = new Matrix4x4();
        matrix.m00 = array[0]; matrix.m01 = array[1]; matrix.m02 = array[2]; matrix.m03 = array[3];
        matrix.m10 = array[4]; matrix.m11 = array[5]; matrix.m12 = array[6]; matrix.m13 = array[7];
        matrix.m20 = array[8]; matrix.m21 = array[9]; matrix.m22 = array[10]; matrix.m23 = array[11];
        matrix.m30 = array[12]; matrix.m31 = array[13]; matrix.m32 = array[14]; matrix.m33 = array[15];
        return matrix;
    }

    /// <summary>
    /// Convert OpenGL coordinate system (right-handed, Y-up, -Z forward)
    /// to Unity coordinate system (left-handed, Y-up, Z forward)
    /// </summary>
    Matrix4x4 ConvertOpenGLToUnity(Matrix4x4 openGLMatrix)
    {
        // Flip Z-axis to convert from right-handed to left-handed
        Matrix4x4 flipZ = Matrix4x4.Scale(new Vector3(1, 1, -1));
        return flipZ * openGLMatrix * flipZ;
    }

    /// <summary>
    /// Jump to a specific frame's camera
    /// </summary>
    public void JumpToFrame(int frameIndex)
    {
        if (frameIndex < 0 || frameIndex >= pointCloudLoader.frames.Count)
            return;

        UpdateTargetFromFrame(frameIndex);
        transform.position = targetPosition;
        transform.rotation = targetRotation;
        currentCameraFrame = frameIndex;
    }

    /// <summary>
    /// Reset to the current frame's camera (exit manual control)
    /// </summary>
    public void ResetToCurrentFrame()
    {
        isManualControl = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (pointCloudLoader != null)
        {
            UpdateTargetFromFrame(pointCloudLoader.currentFrame);
            transform.position = targetPosition;
            transform.rotation = targetRotation;
        }
    }

    /// <summary>
    /// Get camera intrinsics for current frame
    /// </summary>
    public void ApplyCameraIntrinsics(int frameIndex)
    {
        if (frameIndex < 0 || frameIndex >= pointCloudLoader.frames.Count)
            return;

        FrameData frame = pointCloudLoader.frames[frameIndex];
        if (frame.intrinsics == null || frame.intrinsics.Length < 9)
            return;

        // Extract focal length and principal point
        float fx = frame.intrinsics[0];
        float fy = frame.intrinsics[4];
        float cx = frame.intrinsics[2];
        float cy = frame.intrinsics[5];

        // Convert to Unity camera parameters
        int imageWidth = frame.depthShape != null && frame.depthShape.Length > 1 ? frame.depthShape[1] : 224;
        int imageHeight = frame.depthShape != null && frame.depthShape.Length > 0 ? frame.depthShape[0] : 224;

        // Calculate field of view
        float fovY = 2f * Mathf.Atan(imageHeight / (2f * fy)) * Mathf.Rad2Deg;
        mainCamera.fieldOfView = fovY;

        if (showDebugInfo)
        {
            Debug.Log($"Camera FOV set to {fovY:F2}° (fx={fx}, fy={fy}, image={imageWidth}x{imageHeight})");
        }
    }

    /// <summary>
    /// Update SimpleCameraController enabled state based on autoFollow
    /// </summary>
    void UpdateSimpleCameraControllerState()
    {
        if (simpleCameraController != null)
        {
            // Enable SimpleCameraController when autoFollow is OFF
            // Disable SimpleCameraController when autoFollow is ON
            simpleCameraController.enabled = !autoFollow;
        }
    }

    void OnGUI()
    {
        if (!showDebugInfo)
            return;

        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.alignment = TextAnchor.UpperLeft;
        style.fontSize = 14;
        style.normal.textColor = Color.white;

        string info = $"Camera Follow Info:\n";
        info += $"Current Frame: {currentCameraFrame}\n";
        info += $"Position: {transform.position}\n";
        info += $"Rotation: {transform.rotation.eulerAngles}\n";
        info += $"Auto Follow: {autoFollow}\n";
        info += $"Manual Control: {isManualControl}\n";

        if (isManualControl)
        {
            info += $"\n[Right Click] Exit manual control\n";
            info += $"[WASD] Move | [QE] Up/Down\n";
            info += $"[Shift] Sprint\n";
        }
        else
        {
            info += $"\n[Right Click] Enter manual control\n";
        }

        GUI.Box(new Rect(10, 10, 300, 180), info, style);
    }
}

