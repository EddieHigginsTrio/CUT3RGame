using UnityEngine;

/// <summary>
/// Plays back camera trajectory, allowing the player to move along the reconstructed path
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraPathPlayer : MonoBehaviour
{
    [Header("Trajectory Reference")]
    public CameraTrajectory trajectory;

    [Header("Playback Settings")]
    public bool autoPlay = false;
    public float playbackSpeed = 1.0f;
    public bool loop = true;
    public bool manualControl = true;

    [Header("Manual Control Settings")]
    [Tooltip("Use arrow keys or WASD to move along trajectory")]
    public KeyCode forwardKey = KeyCode.W;
    public KeyCode backwardKey = KeyCode.S;
    public float manualSpeed = 2.0f;

    [Header("Current State")]
    [Range(0, 1)]
    public float normalizedPosition = 0f;
    public int currentFrame = 0;
    public bool isPlaying = false;

    private Camera cam;
    private float currentTime = 0f;

    void Start()
    {
        cam = GetComponent<Camera>();

        if (trajectory == null)
        {
            trajectory = FindObjectOfType<CameraTrajectory>();
        }

        if (trajectory == null)
        {
            Debug.LogWarning("No CameraTrajectory found. Please assign one.");
        }

        if (autoPlay)
        {
            Play();
        }
    }

    void Update()
    {
        if (trajectory == null || trajectory.frameCount == 0)
            return;

        // Handle playback controls
        HandleInput();

        // Update camera position
        if (isPlaying)
        {
            AutoPlayback();
        }
        else if (manualControl)
        {
            ManualPlayback();
        }

        UpdateCameraTransform();
    }

    void HandleInput()
    {
        // Space to play/pause
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (isPlaying)
                Pause();
            else
                Play();
        }

        // R to reset
        if (Input.GetKeyDown(KeyCode.R))
        {
            Reset();
        }
    }

    void AutoPlayback()
    {
        currentTime += Time.deltaTime * playbackSpeed;
        float maxTime = trajectory.frameCount - 1;

        if (currentTime > maxTime)
        {
            if (loop)
            {
                currentTime = 0f;
            }
            else
            {
                currentTime = maxTime;
                Pause();
            }
        }

        normalizedPosition = currentTime / maxTime;
        currentFrame = Mathf.FloorToInt(currentTime);
    }

    void ManualPlayback()
    {
        float input = 0f;

        if (Input.GetKey(forwardKey) || Input.GetKey(KeyCode.UpArrow))
        {
            input = 1f;
        }
        else if (Input.GetKey(backwardKey) || Input.GetKey(KeyCode.DownArrow))
        {
            input = -1f;
        }

        if (input != 0f)
        {
            currentTime += input * manualSpeed * Time.deltaTime;
            float maxTime = trajectory.frameCount - 1;
            currentTime = Mathf.Clamp(currentTime, 0f, maxTime);
            normalizedPosition = currentTime / maxTime;
            currentFrame = Mathf.FloorToInt(currentTime);
        }
    }

    void UpdateCameraTransform()
    {
        Vector3 position;
        Quaternion rotation;

        trajectory.GetInterpolatedPose(currentTime, out position, out rotation);

        transform.position = position;
        transform.rotation = rotation;
    }

    public void Play()
    {
        isPlaying = true;
        Debug.Log("Camera playback started");
    }

    public void Pause()
    {
        isPlaying = false;
        Debug.Log("Camera playback paused");
    }

    public void Reset()
    {
        currentTime = 0f;
        normalizedPosition = 0f;
        currentFrame = 0;
        Debug.Log("Camera playback reset");
    }

    public void SetPosition(float normalizedPos)
    {
        normalizedPosition = Mathf.Clamp01(normalizedPos);
        if (trajectory != null && trajectory.frameCount > 0)
        {
            currentTime = normalizedPosition * (trajectory.frameCount - 1);
            currentFrame = Mathf.FloorToInt(currentTime);
        }
    }
}
