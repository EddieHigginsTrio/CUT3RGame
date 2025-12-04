using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Displays loading progress for FrameBasedPointCloudLoader
/// Shows progress bar and percentage text
/// </summary>
public class LoadingScreenUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The FrameBasedPointCloudLoader to track")]
    public FrameBasedPointCloudLoader pointCloudLoader;

    [Header("UI Elements")]
    [Tooltip("Canvas containing the loading screen")]
    public Canvas loadingCanvas;

    [Tooltip("Progress bar fill image (use Image with Fill Amount)")]
    public Image progressBarFill;

    [Tooltip("Percentage text (e.g., 'Loading... 47%')")]
    public TextMeshProUGUI progressText;

    [Tooltip("Alternative: Use legacy Text component if not using TextMeshPro")]
    public Text legacyProgressText;

    [Header("Settings")]
    [Tooltip("Fade out duration when loading completes (seconds)")]
    public float fadeOutDuration = 0.5f;

    [Tooltip("Auto-hide loading screen when complete")]
    public bool autoHide = true;

    [Tooltip("Destroy canvas after hiding")]
    public bool destroyOnComplete = false;

    [Header("Loading Messages")]
    public string loadingMessage = "Loading Point Cloud";
    public string completedMessage = "Loading Complete!";
    public bool showPercentage = true;

    [Header("Debug")]
    public bool showDebugInfo = false;

    private CanvasGroup canvasGroup;
    private bool isFadingOut = false;
    private float fadeTimer = 0f;

    void Start()
    {
        // Find FrameBasedPointCloudLoader if not assigned
        if (pointCloudLoader == null)
        {
            pointCloudLoader = FindObjectOfType<FrameBasedPointCloudLoader>();
            if (pointCloudLoader == null)
            {
                Debug.LogError("LoadingScreenUI: FrameBasedPointCloudLoader not found!");
                enabled = false;
                return;
            }
        }

        // Find Canvas if not assigned
        if (loadingCanvas == null)
        {
            loadingCanvas = GetComponent<Canvas>();
        }

        // Get or add CanvasGroup for fading
        if (loadingCanvas != null)
        {
            canvasGroup = loadingCanvas.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = loadingCanvas.gameObject.AddComponent<CanvasGroup>();
            }
        }

        // Initialize UI
        UpdateLoadingUI(0f);

        if (showDebugInfo)
        {
            Debug.Log("LoadingScreenUI: Initialized");
        }
    }

    void Update()
    {
        if (pointCloudLoader == null)
            return;

        // Update loading progress
        if (pointCloudLoader.isLoading)
        {
            UpdateLoadingUI(pointCloudLoader.loadingProgress);
        }
        // Handle loading completion
        else if (!isFadingOut && pointCloudLoader.loadingProgress >= 1f)
        {
            if (autoHide)
            {
                StartFadeOut();
            }
            else
            {
                UpdateLoadingUI(1f);
            }
        }

        // Handle fade out animation
        if (isFadingOut)
        {
            fadeTimer += Time.deltaTime;
            float alpha = 1f - (fadeTimer / fadeOutDuration);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.Max(0f, alpha);
            }

            if (fadeTimer >= fadeOutDuration)
            {
                CompleteHiding();
            }
        }
    }

    /// <summary>
    /// Update the loading UI with current progress
    /// </summary>
    void UpdateLoadingUI(float progress)
    {
        progress = Mathf.Clamp01(progress);

        // Update progress bar
        if (progressBarFill != null)
        {
            progressBarFill.fillAmount = progress;
        }

        // Update percentage text
        int percentage = Mathf.RoundToInt(progress * 100f);
        string message = progress >= 1f ? completedMessage : loadingMessage;

        if (showPercentage)
        {
            message += $" {percentage}%";
        }

        if (progressText != null)
        {
            progressText.text = message;
        }
        else if (legacyProgressText != null)
        {
            legacyProgressText.text = message;
        }

        if (showDebugInfo && Time.frameCount % 30 == 0)
        {
            Debug.Log($"Loading progress: {percentage}%");
        }
    }

    /// <summary>
    /// Start fade out animation
    /// </summary>
    void StartFadeOut()
    {
        isFadingOut = true;
        fadeTimer = 0f;

        // Show completion message briefly
        UpdateLoadingUI(1f);

        if (showDebugInfo)
        {
            Debug.Log("LoadingScreenUI: Starting fade out");
        }
    }

    /// <summary>
    /// Complete the hiding process
    /// </summary>
    void CompleteHiding()
    {
        isFadingOut = false;

        if (loadingCanvas != null)
        {
            loadingCanvas.gameObject.SetActive(false);
        }

        if (destroyOnComplete)
        {
            if (loadingCanvas != null)
            {
                Destroy(loadingCanvas.gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        if (showDebugInfo)
        {
            Debug.Log("LoadingScreenUI: Hidden");
        }
    }

    /// <summary>
    /// Manually show the loading screen
    /// </summary>
    public void Show()
    {
        if (loadingCanvas != null)
        {
            loadingCanvas.gameObject.SetActive(true);
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
        }

        isFadingOut = false;
        fadeTimer = 0f;
    }

    /// <summary>
    /// Manually hide the loading screen
    /// </summary>
    public void Hide()
    {
        if (autoHide && fadeOutDuration > 0f)
        {
            StartFadeOut();
        }
        else
        {
            CompleteHiding();
        }
    }
}
