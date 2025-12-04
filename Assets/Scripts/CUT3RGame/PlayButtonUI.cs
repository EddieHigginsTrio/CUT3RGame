using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Displays a "Start" button after loading completes
/// Triggers gameplay when clicked
/// </summary>
public class PlayButtonUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The FrameBasedPointCloudLoader to monitor")]
    public FrameBasedPointCloudLoader pointCloudLoader;

    [Tooltip("The CameraFollowTrajectory to control")]
    public CameraFollowTrajectory cameraController;

    [Header("UI Elements")]
    [Tooltip("Canvas containing the play button")]
    public Canvas buttonCanvas;

    [Tooltip("The play button")]
    public Button playButton;

    [Tooltip("Button text (e.g., 'Start', 'Play')")]
    public TextMeshProUGUI buttonText;

    [Tooltip("Alternative: Use legacy Text component")]
    public Text legacyButtonText;

    [Header("Settings")]
    [Tooltip("Button text to display")]
    public string buttonLabel = "Start Game";

    [Tooltip("Auto-hide button after clicking")]
    public bool hideAfterClick = true;

    [Tooltip("Start playback immediately when clicked")]
    public bool autoStartPlayback = true;

    [Tooltip("Enable mouse look control after starting")]
    public bool enableMouseLookOnStart = true;

    [Header("Debug")]
    public bool showDebugInfo = false;

    private bool isWaitingForStart = false;
    private bool hasStarted = false;

    void Start()
    {
        // Find FrameBasedPointCloudLoader if not assigned
        if (pointCloudLoader == null)
        {
            pointCloudLoader = FindObjectOfType<FrameBasedPointCloudLoader>();
            if (pointCloudLoader == null)
            {
                Debug.LogError("PlayButtonUI: FrameBasedPointCloudLoader not found!");
            }
            else
            {
                Debug.Log($"PlayButtonUI: Found FrameBasedPointCloudLoader: {pointCloudLoader.name}");
            }
        }

        // Find CameraFollowTrajectory if not assigned
        if (cameraController == null)
        {
            cameraController = FindObjectOfType<CameraFollowTrajectory>();
            if (cameraController == null)
            {
                Debug.LogWarning("PlayButtonUI: CameraFollowTrajectory not found!");
            }
            else
            {
                Debug.Log($"PlayButtonUI: Found CameraFollowTrajectory on: {cameraController.name}");
            }
        }

        // Find Canvas if not assigned
        if (buttonCanvas == null)
        {
            buttonCanvas = GetComponent<Canvas>();
            if (buttonCanvas == null)
            {
                Debug.LogError("PlayButtonUI: Canvas not found!");
            }
            else
            {
                Debug.Log($"PlayButtonUI: Found Canvas: {buttonCanvas.name}");
            }
        }

        // Setup button
        if (playButton != null)
        {
            playButton.onClick.AddListener(OnPlayButtonClicked);
            Debug.Log($"PlayButtonUI: Button listener added to: {playButton.name}");
        }
        else
        {
            Debug.LogError("PlayButtonUI: Play button is not assigned!");
        }

        // Set button text
        UpdateButtonText(buttonLabel);

        // Hide button initially (but keep Canvas active so Update() runs!)
        if (playButton != null)
        {
            playButton.gameObject.SetActive(false);
            Debug.Log("PlayButtonUI: Button hidden initially (Canvas stays active)");
        }

        // Make sure Canvas is active
        if (buttonCanvas != null && !buttonCanvas.gameObject.activeSelf)
        {
            buttonCanvas.gameObject.SetActive(true);
            Debug.Log("PlayButtonUI: Canvas activated to allow Update() to run");
        }

        if (showDebugInfo)
        {
            Debug.Log("PlayButtonUI: Initialization complete");
        }

        // [임시] 5초 후 강제로 버튼 표시 (테스트용)
        // 로딩이 완료되었는데도 버튼이 안 보이는 경우 디버깅용
        // 나중에 삭제해도 됨
        if (showDebugInfo)
        {
            Invoke(nameof(TestShowButton), 5f);
        }
    }

    /// <summary>
    /// 테스트용: 5초 후 강제로 버튼 표시
    /// </summary>
    void TestShowButton()
    {
        if (!hasStarted && !isWaitingForStart)
        {
            Debug.LogWarning("PlayButtonUI: [TEST] Forcing button to show after 5 seconds");
            ShowPlayButton();
        }
    }

    void Update()
    {
        if (pointCloudLoader == null)
        {
            if (showDebugInfo && Time.frameCount % 60 == 0)
            {
                Debug.LogWarning("PlayButtonUI: pointCloudLoader is null!");
            }
            return;
        }

        if (hasStarted)
            return;

        // Debug info
        if (showDebugInfo && Time.frameCount % 60 == 0)
        {
            Debug.Log($"PlayButtonUI: isLoading={pointCloudLoader.isLoading}, progress={pointCloudLoader.loadingProgress:F2}, waiting={isWaitingForStart}");
        }

        // Check if loading is complete and we're not already waiting
        // Use >= 0.99f instead of >= 1f to handle floating point precision
        if (!pointCloudLoader.isLoading && !isWaitingForStart && pointCloudLoader.loadingProgress >= 0.99f)
        {
            ShowPlayButton();
        }
    }

    /// <summary>
    /// Show the play button
    /// </summary>
    void ShowPlayButton()
    {
        Debug.Log("=== PlayButtonUI: ShowPlayButton() called ===");

        isWaitingForStart = true;

        // Show the button (Canvas is already active)
        if (playButton != null)
        {
            playButton.gameObject.SetActive(true);
            Debug.Log($"PlayButtonUI: Button activated! Active={playButton.gameObject.activeSelf}");
        }
        else
        {
            Debug.LogError("PlayButtonUI: Cannot show button - Button is null!");
        }

        // Pause playback until button is clicked
        if (pointCloudLoader != null)
        {
            pointCloudLoader.autoPlay = false;
            Debug.Log($"PlayButtonUI: autoPlay set to false");
        }

        Debug.Log("=== PlayButtonUI: Play button should now be visible ===");
    }

    /// <summary>
    /// Called when play button is clicked
    /// </summary>
    void OnPlayButtonClicked()
    {
        if (hasStarted)
            return;

        hasStarted = true;

        if (showDebugInfo)
        {
            Debug.Log("PlayButtonUI: Play button clicked - Starting game!");
        }

        // Start playback
        if (autoStartPlayback && pointCloudLoader != null)
        {
            pointCloudLoader.autoPlay = true;
            if (showDebugInfo)
            {
                Debug.Log("PlayButtonUI: Started auto playback");
            }
        }

        // Enable mouse look
        if (enableMouseLookOnStart && cameraController != null)
        {
            cameraController.enableMouseLook = true;
            if (showDebugInfo)
            {
                Debug.Log("PlayButtonUI: Enabled mouse look");
            }
        }

        // Hide button
        if (hideAfterClick && buttonCanvas != null)
        {
            buttonCanvas.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Update button text
    /// </summary>
    void UpdateButtonText(string text)
    {
        if (buttonText != null)
        {
            buttonText.text = text;
        }
        else if (legacyButtonText != null)
        {
            legacyButtonText.text = text;
        }
    }

    /// <summary>
    /// Manually show the button
    /// </summary>
    public void Show()
    {
        ShowPlayButton();
    }

    /// <summary>
    /// Manually hide the button
    /// </summary>
    public void Hide()
    {
        if (buttonCanvas != null)
        {
            buttonCanvas.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Reset to initial state
    /// </summary>
    public void Reset()
    {
        hasStarted = false;
        isWaitingForStart = false;
        Hide();
    }
}
