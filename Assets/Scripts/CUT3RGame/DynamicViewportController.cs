using UnityEngine;

/// <summary>
/// Dynamically adjust camera viewport size
/// Useful for creating letterbox/pillarbox effects or adaptive UI layouts
/// </summary>
[RequireComponent(typeof(Camera))]
public class DynamicViewportController : MonoBehaviour
{
    [Header("Viewport Settings")]
    [Tooltip("Target viewport rect")]
    public Rect targetViewport = new Rect(0, 0, 1, 1);

    [Header("Transition")]
    [Tooltip("Enable smooth transition to target viewport")]
    public bool smoothTransition = true;

    [Tooltip("Transition speed")]
    [Range(0.1f, 10f)]
    public float transitionSpeed = 5f;

    [Header("Presets")]
    [Tooltip("Apply letterbox effect (cinematic 21:9)")]
    public bool applyLetterbox = false;

    [Tooltip("Letterbox height ratio (0-0.5)")]
    [Range(0f, 0.5f)]
    public float letterboxRatio = 0.1f;

    [Tooltip("Apply split screen (left half)")]
    public bool applySplitScreenLeft = false;

    [Tooltip("Apply split screen (right half)")]
    public bool applySplitScreenRight = false;

    [Header("Debug")]
    public bool showDebugInfo = false;

    private Camera cam;
    private Rect currentViewport;

    void Start()
    {
        cam = GetComponent<Camera>();
        currentViewport = cam.rect;

        if (showDebugInfo)
        {
            Debug.Log($"DynamicViewport: Initial viewport = {currentViewport}");
        }
    }

    void Update()
    {
        // Apply presets
        ApplyPresets();

        // Smooth transition
        if (smoothTransition)
        {
            currentViewport = RectLerp(currentViewport, targetViewport, Time.deltaTime * transitionSpeed);
        }
        else
        {
            currentViewport = targetViewport;
        }

        // Apply to camera
        cam.rect = currentViewport;

        if (showDebugInfo && Input.GetKeyDown(KeyCode.V))
        {
            Debug.Log($"Current viewport: {cam.rect}");
        }
    }

    /// <summary>
    /// Apply viewport presets
    /// </summary>
    void ApplyPresets()
    {
        if (applyLetterbox)
        {
            // Letterbox: black bars on top and bottom
            targetViewport = new Rect(0, letterboxRatio, 1, 1 - letterboxRatio * 2);
            applyLetterbox = false; // Reset
        }
        else if (applySplitScreenLeft)
        {
            // Left half of screen
            targetViewport = new Rect(0, 0, 0.5f, 1);
            applySplitScreenLeft = false;
        }
        else if (applySplitScreenRight)
        {
            // Right half of screen
            targetViewport = new Rect(0.5f, 0, 0.5f, 1);
            applySplitScreenRight = false;
        }
    }

    /// <summary>
    /// Lerp between two Rects
    /// </summary>
    Rect RectLerp(Rect a, Rect b, float t)
    {
        return new Rect(
            Mathf.Lerp(a.x, b.x, t),
            Mathf.Lerp(a.y, b.y, t),
            Mathf.Lerp(a.width, b.width, t),
            Mathf.Lerp(a.height, b.height, t)
        );
    }

    // ===== Public Methods =====

    /// <summary>
    /// Set viewport to fullscreen
    /// </summary>
    public void SetFullscreen()
    {
        targetViewport = new Rect(0, 0, 1, 1);
    }

    /// <summary>
    /// Set letterbox effect with custom ratio
    /// </summary>
    public void SetLetterbox(float ratio)
    {
        ratio = Mathf.Clamp(ratio, 0f, 0.5f);
        targetViewport = new Rect(0, ratio, 1, 1 - ratio * 2);
    }

    /// <summary>
    /// Set pillarbox effect (black bars on sides)
    /// </summary>
    public void SetPillarbox(float ratio)
    {
        ratio = Mathf.Clamp(ratio, 0f, 0.5f);
        targetViewport = new Rect(ratio, 0, 1 - ratio * 2, 1);
    }

    /// <summary>
    /// Set custom viewport
    /// </summary>
    public void SetViewport(float x, float y, float width, float height)
    {
        targetViewport = new Rect(x, y, width, height);
    }

    /// <summary>
    /// Set custom viewport (Rect)
    /// </summary>
    public void SetViewport(Rect rect)
    {
        targetViewport = rect;
    }

    /// <summary>
    /// Center viewport with custom size
    /// </summary>
    public void SetCenteredViewport(float width, float height)
    {
        width = Mathf.Clamp01(width);
        height = Mathf.Clamp01(height);

        float x = (1f - width) * 0.5f;
        float y = (1f - height) * 0.5f;

        targetViewport = new Rect(x, y, width, height);
    }

    /// <summary>
    /// Split screen vertically (left/right)
    /// </summary>
    public void SetSplitScreenVertical(bool leftHalf)
    {
        if (leftHalf)
            targetViewport = new Rect(0, 0, 0.5f, 1);
        else
            targetViewport = new Rect(0.5f, 0, 0.5f, 1);
    }

    /// <summary>
    /// Split screen horizontally (top/bottom)
    /// </summary>
    public void SetSplitScreenHorizontal(bool topHalf)
    {
        if (topHalf)
            targetViewport = new Rect(0, 0.5f, 1, 0.5f);
        else
            targetViewport = new Rect(0, 0, 1, 0.5f);
    }

    /// <summary>
    /// Quad split screen (4 cameras)
    /// </summary>
    public void SetQuadSplit(int quadrant)
    {
        switch (quadrant)
        {
            case 0: // Top-left
                targetViewport = new Rect(0, 0.5f, 0.5f, 0.5f);
                break;
            case 1: // Top-right
                targetViewport = new Rect(0.5f, 0.5f, 0.5f, 0.5f);
                break;
            case 2: // Bottom-left
                targetViewport = new Rect(0, 0, 0.5f, 0.5f);
                break;
            case 3: // Bottom-right
                targetViewport = new Rect(0.5f, 0, 0.5f, 0.5f);
                break;
        }
    }

    /// <summary>
    /// Picture-in-Picture (small inset)
    /// </summary>
    public void SetPictureInPicture(Corner corner, float size = 0.25f)
    {
        size = Mathf.Clamp(size, 0.1f, 0.5f);

        switch (corner)
        {
            case Corner.TopLeft:
                targetViewport = new Rect(0, 1 - size, size, size);
                break;
            case Corner.TopRight:
                targetViewport = new Rect(1 - size, 1 - size, size, size);
                break;
            case Corner.BottomLeft:
                targetViewport = new Rect(0, 0, size, size);
                break;
            case Corner.BottomRight:
                targetViewport = new Rect(1 - size, 0, size, size);
                break;
        }
    }

    void OnDrawGizmos()
    {
        if (!showDebugInfo || cam == null)
            return;

        // Draw viewport bounds in Scene view
        Gizmos.color = Color.yellow;

        // This is a simplified visualization
        // Actual viewport rendering is more complex
    }
}

/// <summary>
/// Screen corner enum for Picture-in-Picture
/// </summary>
public enum Corner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight
}
