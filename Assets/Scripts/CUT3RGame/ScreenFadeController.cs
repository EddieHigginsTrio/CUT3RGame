using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Handles screen fade transitions for portal effects
/// Uses a UI Image to fade the screen to black/color
/// </summary>
public class ScreenFadeController : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Canvas for the fade overlay")]
    public Canvas fadeCanvas;

    [Tooltip("Image used for fade effect")]
    public Image fadeImage;

    [Header("Fade Settings")]
    [Tooltip("Color to fade to (usually black)")]
    public Color fadeColor = Color.black;

    [Tooltip("Initial fade state (0 = transparent, 1 = opaque)")]
    [Range(0f, 1f)]
    public float initialAlpha = 0f;

    [Header("Debug")]
    public bool showDebugInfo = false;

    private static ScreenFadeController instance;
    public static ScreenFadeController Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<ScreenFadeController>();
            }
            return instance;
        }
    }

    private CanvasGroup canvasGroup;
    private Coroutine currentFade;

    void Awake()
    {
        // Singleton pattern
        if (instance == null)
        {
            instance = this;
        }
        else if (instance != this)
        {
            Debug.LogWarning("ScreenFadeController: Multiple instances detected, destroying duplicate");
            Destroy(gameObject);
            return;
        }

        // Setup canvas
        if (fadeCanvas == null)
        {
            fadeCanvas = GetComponent<Canvas>();
        }

        if (fadeCanvas != null)
        {
            // Make sure canvas renders on top
            fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            fadeCanvas.sortingOrder = 9999;

            // Get or add CanvasGroup for fading
            canvasGroup = fadeCanvas.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = fadeCanvas.gameObject.AddComponent<CanvasGroup>();
            }

            // Disable raycasts (don't block clicks)
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        // Setup fade image
        if (fadeImage == null)
        {
            fadeImage = GetComponentInChildren<Image>();
        }

        if (fadeImage != null)
        {
            fadeImage.color = fadeColor;
        }

        // Set initial alpha
        SetAlpha(initialAlpha);

        if (showDebugInfo)
        {
            Debug.Log($"ScreenFadeController: Initialized with alpha={initialAlpha}");
        }
    }

    /// <summary>
    /// Fade the screen from current alpha to target alpha
    /// </summary>
    public void FadeTo(float targetAlpha, float duration, System.Action onComplete = null)
    {
        if (currentFade != null)
        {
            StopCoroutine(currentFade);
        }

        currentFade = StartCoroutine(FadeCoroutine(
            canvasGroup != null ? canvasGroup.alpha : 0f,
            targetAlpha,
            duration,
            onComplete
        ));
    }

    /// <summary>
    /// Fade from start alpha to end alpha
    /// </summary>
    public void Fade(float startAlpha, float endAlpha, float duration, System.Action onComplete = null)
    {
        if (currentFade != null)
        {
            StopCoroutine(currentFade);
        }

        currentFade = StartCoroutine(FadeCoroutine(startAlpha, endAlpha, duration, onComplete));
    }

    /// <summary>
    /// Fade out (to opaque)
    /// </summary>
    public void FadeOut(float duration, System.Action onComplete = null)
    {
        FadeTo(1f, duration, onComplete);
    }

    /// <summary>
    /// Fade in (to transparent)
    /// </summary>
    public void FadeIn(float duration, System.Action onComplete = null)
    {
        FadeTo(0f, duration, onComplete);
    }

    /// <summary>
    /// Set alpha immediately without transition
    /// </summary>
    public void SetAlpha(float alpha)
    {
        alpha = Mathf.Clamp01(alpha);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = alpha;
        }

        if (fadeImage != null)
        {
            Color c = fadeImage.color;
            c.a = alpha;
            fadeImage.color = c;
        }
    }

    /// <summary>
    /// Coroutine that performs the fade
    /// </summary>
    IEnumerator FadeCoroutine(float startAlpha, float endAlpha, float duration, System.Action onComplete)
    {
        if (showDebugInfo)
        {
            Debug.Log($"ScreenFadeController: Fading from {startAlpha:F2} to {endAlpha:F2} over {duration:F2}s");
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Smooth fade curve
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            float currentAlpha = Mathf.Lerp(startAlpha, endAlpha, smoothT);

            SetAlpha(currentAlpha);

            yield return null;
        }

        // Ensure final alpha is exact
        SetAlpha(endAlpha);

        if (showDebugInfo)
        {
            Debug.Log($"ScreenFadeController: Fade complete (alpha={endAlpha:F2})");
        }

        // Invoke callback
        onComplete?.Invoke();

        currentFade = null;
    }

    /// <summary>
    /// Static helper: Fade out from anywhere
    /// </summary>
    public static void StaticFadeOut(float duration, System.Action onComplete = null)
    {
        if (Instance != null)
        {
            Instance.FadeOut(duration, onComplete);
        }
        else
        {
            Debug.LogWarning("ScreenFadeController: No instance found!");
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// Static helper: Fade in from anywhere
    /// </summary>
    public static void StaticFadeIn(float duration, System.Action onComplete = null)
    {
        if (Instance != null)
        {
            Instance.FadeIn(duration, onComplete);
        }
        else
        {
            Debug.LogWarning("ScreenFadeController: No instance found!");
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// Static helper: Custom fade from anywhere
    /// </summary>
    public static void StaticFade(float startAlpha, float endAlpha, float duration, System.Action onComplete = null)
    {
        if (Instance != null)
        {
            Instance.Fade(startAlpha, endAlpha, duration, onComplete);
        }
        else
        {
            Debug.LogWarning("ScreenFadeController: No instance found!");
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// Check if currently fading
    /// </summary>
    public bool IsFading => currentFade != null;

    /// <summary>
    /// Get current alpha value
    /// </summary>
    public float CurrentAlpha => canvasGroup != null ? canvasGroup.alpha : 0f;
}
