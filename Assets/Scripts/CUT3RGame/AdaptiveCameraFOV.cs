using UnityEngine;

/// <summary>
/// Automatically adjusts camera FOV based on point cloud bounds
/// Zooms in when point cloud area is small, zooms out when large
/// </summary>
[RequireComponent(typeof(Camera))]
public class AdaptiveCameraFOV : MonoBehaviour
{
    [Header("References")]
    [Tooltip("FrameBasedPointCloudLoader to monitor")]
    public FrameBasedPointCloudLoader pointCloudLoader;

    [Header("FOV Settings")]
    [Tooltip("Minimum FOV (zoomed in)")]
    [Range(10f, 90f)]
    public float minFOV = 30f;

    [Tooltip("Maximum FOV (zoomed out)")]
    [Range(10f, 120f)]
    public float maxFOV = 90f;

    [Tooltip("Default FOV when no adjustment needed")]
    [Range(10f, 120f)]
    public float defaultFOV = 60f;

    [Header("Frame Range")]
    [Tooltip("Start calculating bounds from this frame (-1 = from beginning)")]
    public int startFrame = -1;

    [Tooltip("Stop calculating bounds at this frame (-1 = until current frame)")]
    public int endFrame = -1;

    [Header("Adjustment Settings")]
    [Tooltip("How sensitive the FOV adjustment is to bounds size changes")]
    [Range(0.1f, 5f)]
    public float sensitivity = 1f;

    [Tooltip("Smooth transition speed for FOV changes")]
    [Range(1f, 10f)]
    public float transitionSpeed = 3f;

    [Tooltip("Minimum bounds size to trigger FOV adjustment")]
    public float minBoundsSize = 1f;

    [Tooltip("Maximum bounds size reference")]
    public float maxBoundsSize = 20f;

    [Header("Update Mode")]
    [Tooltip("Update FOV every frame (smooth) or only on frame change (performance)")]
    public bool continuousUpdate = false;

    [Header("Debug")]
    public bool showDebugInfo = false;

    private Camera cam;
    private float targetFOV;
    private int lastFrame = -1;
    private float lastBoundsSize = 0f;
    private bool hasLoggedFrameRange = false;

    void Start()
    {
        cam = GetComponent<Camera>();

        // Auto-find PointCloudLoader if not assigned
        if (pointCloudLoader == null)
        {
            pointCloudLoader = FindObjectOfType<FrameBasedPointCloudLoader>();
        }

        if (pointCloudLoader == null)
        {
            Debug.LogWarning("AdaptiveCameraFOV: No FrameBasedPointCloudLoader found. Disabling.");
            enabled = false;
            return;
        }

        // Initialize with default FOV
        targetFOV = defaultFOV;
        cam.fieldOfView = defaultFOV;

        if (showDebugInfo)
        {
            Debug.Log($"AdaptiveCameraFOV initialized: FOV range [{minFOV}, {maxFOV}]");
        }
    }

    void Update()
    {
        if (pointCloudLoader == null || cam == null)
            return;

        // Check if we should update FOV
        bool shouldUpdate = continuousUpdate || (lastFrame != pointCloudLoader.currentFrame);

        if (shouldUpdate)
        {
            UpdateFOV();
            lastFrame = pointCloudLoader.currentFrame;
        }

        // Smoothly transition to target FOV
        if (Mathf.Abs(cam.fieldOfView - targetFOV) > 0.1f)
        {
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, Time.deltaTime * transitionSpeed);
        }
    }

    /// <summary>
    /// Calculate and update target FOV based on current point cloud bounds
    /// </summary>
    void UpdateFOV()
    {
        if (pointCloudLoader.FrameObjects == null || pointCloudLoader.FrameObjects.Count == 0)
            return;

        // Get current frame's bounds
        Bounds totalBounds = CalculateVisibleBounds();

        if (totalBounds.size.magnitude < 0.01f)
        {
            // No visible objects, use default FOV
            targetFOV = defaultFOV;
            return;
        }

        // Calculate average bounds size (diagonal length)
        float boundsSize = totalBounds.size.magnitude;

        if (showDebugInfo && Mathf.Abs(boundsSize - lastBoundsSize) > 0.5f)
        {
            Debug.Log($"Bounds size: {boundsSize:F2}, Center: {totalBounds.center}, Extents: {totalBounds.extents}");
            lastBoundsSize = boundsSize;
        }

        // Map bounds size to FOV
        // Small bounds → Small FOV (zoom in)
        // Large bounds → Large FOV (zoom out)
        float normalizedSize = Mathf.InverseLerp(minBoundsSize, maxBoundsSize, boundsSize);

        // Apply sensitivity curve
        normalizedSize = Mathf.Pow(normalizedSize, 1f / sensitivity);

        // Calculate target FOV
        targetFOV = Mathf.Lerp(minFOV, maxFOV, normalizedSize);
        targetFOV = Mathf.Clamp(targetFOV, minFOV, maxFOV);

        if (showDebugInfo)
        {
            Debug.Log($"Frame {pointCloudLoader.currentFrame}: Bounds={boundsSize:F2} → FOV={targetFOV:F1}°");
        }
    }

    /// <summary>
    /// Calculate combined bounds of all visible point cloud objects
    /// </summary>
    Bounds CalculateVisibleBounds()
    {
        Bounds combinedBounds = new Bounds();
        bool boundsInitialized = false;

        if (pointCloudLoader.show4D)
        {
            // In 4D mode, only consider current frame
            if (pointCloudLoader.currentFrame >= 0 &&
                pointCloudLoader.currentFrame < pointCloudLoader.FrameObjects.Count)
            {
                GameObject frameObj = pointCloudLoader.FrameObjects[pointCloudLoader.currentFrame];
                if (frameObj != null && frameObj.activeSelf)
                {
                    Bounds frameBounds = CalculateFrameBounds(frameObj);
                    if (frameBounds.size.magnitude > 0.01f)
                    {
                        combinedBounds = frameBounds;
                        boundsInitialized = true;
                    }
                }
            }
        }
        else
        {
            // In 3D mode, consider frames in specified range
            // Determine frame range
            int firstFrame = (startFrame >= 0) ? startFrame : 0;
            int lastFrame = (endFrame >= 0) ? Mathf.Min(endFrame, pointCloudLoader.currentFrame) : pointCloudLoader.currentFrame;

            // Make sure range is valid
            firstFrame = Mathf.Clamp(firstFrame, 0, pointCloudLoader.FrameObjects.Count - 1);
            lastFrame = Mathf.Clamp(lastFrame, firstFrame, pointCloudLoader.FrameObjects.Count - 1);

            if (showDebugInfo && !hasLoggedFrameRange)
            {
                Debug.Log($"Calculating bounds from frame {firstFrame} to {lastFrame} (current: {pointCloudLoader.currentFrame})");
                hasLoggedFrameRange = true;
            }

            // Calculate bounds for frames in range
            for (int i = firstFrame; i <= lastFrame && i < pointCloudLoader.FrameObjects.Count; i++)
            {
                GameObject frameObj = pointCloudLoader.FrameObjects[i];
                if (frameObj != null && frameObj.activeSelf)
                {
                    Bounds frameBounds = CalculateFrameBounds(frameObj);
                    if (frameBounds.size.magnitude > 0.01f)
                    {
                        if (!boundsInitialized)
                        {
                            combinedBounds = frameBounds;
                            boundsInitialized = true;
                        }
                        else
                        {
                            combinedBounds.Encapsulate(frameBounds);
                        }
                    }
                }
            }
        }

        return combinedBounds;
    }

    /// <summary>
    /// Calculate bounds of a single frame object
    /// </summary>
    Bounds CalculateFrameBounds(GameObject frameObj)
    {
        Renderer[] renderers = frameObj.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
            return new Bounds();

        Bounds bounds = renderers[0].bounds;

        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return bounds;
    }

    /// <summary>
    /// Manually set target FOV
    /// </summary>
    public void SetTargetFOV(float fov)
    {
        targetFOV = Mathf.Clamp(fov, minFOV, maxFOV);
    }

    /// <summary>
    /// Reset to default FOV
    /// </summary>
    public void ResetFOV()
    {
        targetFOV = defaultFOV;
    }

    /// <summary>
    /// Enable/disable adaptive FOV
    /// </summary>
    public void SetEnabled(bool enabled)
    {
        this.enabled = enabled;
        if (!enabled)
        {
            targetFOV = defaultFOV;
        }
    }

    void OnDrawGizmos()
    {
        if (!showDebugInfo || pointCloudLoader == null || !Application.isPlaying)
            return;

        // Draw current visible bounds
        Bounds bounds = CalculateVisibleBounds();
        if (bounds.size.magnitude > 0.01f)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
        }
    }
}
