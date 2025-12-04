using UnityEngine;
using System.Collections;

/// <summary>
/// Portal that transitions between dungeon chunks
/// Detects player collision and triggers chunk loading with visual effects
/// </summary>
[RequireComponent(typeof(Collider))]
public class PortalController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The dungeon chunk system to trigger")]
    public DungeonChunkSystem dungeonSystem;

    [Tooltip("Camera to teleport (usually Main Camera)")]
    public Transform playerCamera;

    [Header("Portal Settings")]
    [Tooltip("Tag used to identify the player")]
    public string playerTag = "Player";

    [Tooltip("Auto-find player by MainCamera if not assigned")]
    public bool autoFindPlayer = true;

    [Header("Transition Settings")]
    [Tooltip("Transition effect duration (seconds)")]
    public float transitionDuration = 1.0f;

    [Tooltip("Fade to black during transition")]
    public bool useFadeEffect = true;

    [Tooltip("Pause point cloud playback during transition")]
    public bool pauseDuringTransition = true;

    [Header("Portal Type")]
    [Tooltip("Is this an exit portal (goes to next chunk)?")]
    public bool isExitPortal = true;

    [Tooltip("If not exit portal, specify target chunk index")]
    public int targetChunkIndex = -1;

    [Header("Visual Feedback")]
    [Tooltip("Particle system to play on portal activation")]
    public ParticleSystem portalParticles;

    [Tooltip("Audio clip to play on portal activation")]
    public AudioClip portalSound;

    [Header("Debug")]
    public bool showDebugInfo = true;

    private bool isTransitioning = false;
    private AudioSource audioSource;
    private FrameBasedPointCloudLoader pointCloudLoader;

    void Start()
    {
        // Find DungeonChunkSystem if not assigned
        if (dungeonSystem == null)
        {
            dungeonSystem = FindObjectOfType<DungeonChunkSystem>();
            if (dungeonSystem == null)
            {
                Debug.LogError("PortalController: DungeonChunkSystem not found!");
            }
        }

        // Auto-find player camera
        if (autoFindPlayer && playerCamera == null)
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                playerCamera = mainCam.transform;
                if (showDebugInfo)
                {
                    Debug.Log($"PortalController: Auto-found player camera: {playerCamera.name}");
                }
            }
        }

        // Get PointCloudLoader reference
        if (dungeonSystem != null)
        {
            pointCloudLoader = dungeonSystem.pointCloudLoader;
        }

        // Setup audio source
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null && portalSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        // Make sure collider is trigger
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        if (showDebugInfo)
        {
            Debug.Log($"PortalController: Initialized on {gameObject.name} (Exit={isExitPortal})");
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (isTransitioning)
            return;

        // Check if player entered
        bool isPlayer = false;
        if (!string.IsNullOrEmpty(playerTag) && other.CompareTag(playerTag))
        {
            isPlayer = true;
        }
        else if (autoFindPlayer && playerCamera != null &&
                 (other.transform == playerCamera || other.transform.IsChildOf(playerCamera)))
        {
            isPlayer = true;
        }

        if (isPlayer)
        {
            if (showDebugInfo)
            {
                Debug.Log($"PortalController: Player entered portal on {gameObject.name}");
            }
            StartCoroutine(TransitionToNextChunk());
        }
    }

    /// <summary>
    /// Handle chunk transition with visual effects
    /// </summary>
    IEnumerator TransitionToNextChunk()
    {
        if (dungeonSystem == null)
        {
            Debug.LogError("PortalController: Cannot transition - DungeonChunkSystem not assigned!");
            yield break;
        }

        isTransitioning = true;

        // Play portal effects
        PlayPortalEffects();

        // Pause playback during transition
        bool wasAutoPlaying = false;
        if (pauseDuringTransition && pointCloudLoader != null)
        {
            wasAutoPlaying = pointCloudLoader.autoPlay;
            pointCloudLoader.autoPlay = false;
        }

        // Fade out
        if (useFadeEffect)
        {
            yield return StartCoroutine(FadeScreen(0f, 1f, transitionDuration * 0.4f));
        }
        else
        {
            yield return new WaitForSeconds(transitionDuration * 0.4f);
        }

        // Load next chunk
        if (isExitPortal)
        {
            dungeonSystem.NextChunk();
        }
        else if (targetChunkIndex >= 0)
        {
            dungeonSystem.LoadChunk(targetChunkIndex);
        }

        // Get new chunk entrance position
        DungeonChunk newChunk = dungeonSystem.GetCurrentChunk();
        if (newChunk != null && playerCamera != null)
        {
            // Teleport player to entrance
            playerCamera.position = newChunk.entrancePosition;

            if (showDebugInfo)
            {
                Debug.Log($"PortalController: Teleported to {newChunk.chunkName} at {newChunk.entrancePosition}");
            }
        }

        // Wait at full fade
        yield return new WaitForSeconds(transitionDuration * 0.2f);

        // Fade in
        if (useFadeEffect)
        {
            yield return StartCoroutine(FadeScreen(1f, 0f, transitionDuration * 0.4f));
        }
        else
        {
            yield return new WaitForSeconds(transitionDuration * 0.4f);
        }

        // Resume playback
        if (pauseDuringTransition && pointCloudLoader != null && wasAutoPlaying)
        {
            pointCloudLoader.autoPlay = true;
        }

        isTransitioning = false;

        if (showDebugInfo)
        {
            Debug.Log("PortalController: Transition complete");
        }
    }

    /// <summary>
    /// Play portal activation effects
    /// </summary>
    void PlayPortalEffects()
    {
        // Play particles
        if (portalParticles != null)
        {
            portalParticles.Play();
        }

        // Play sound
        if (audioSource != null && portalSound != null)
        {
            audioSource.PlayOneShot(portalSound);
        }
    }

    /// <summary>
    /// Fade screen effect using ScreenFadeController
    /// </summary>
    IEnumerator FadeScreen(float startAlpha, float endAlpha, float duration)
    {
        if (showDebugInfo)
        {
            Debug.Log($"PortalController: Fading from {startAlpha} to {endAlpha} over {duration}s");
        }

        // Use ScreenFadeController if available
        ScreenFadeController fadeController = ScreenFadeController.Instance;
        if (fadeController != null)
        {
            bool fadeComplete = false;
            fadeController.Fade(startAlpha, endAlpha, duration, () => fadeComplete = true);

            // Wait for fade to complete
            while (!fadeComplete)
            {
                yield return null;
            }
        }
        else
        {
            // Fallback: just wait if no fade controller exists
            if (showDebugInfo)
            {
                Debug.LogWarning("PortalController: ScreenFadeController not found, using simple delay");
            }
            yield return new WaitForSeconds(duration);
        }
    }

    /// <summary>
    /// Draw portal gizmo in editor
    /// </summary>
    void OnDrawGizmos()
    {
        Gizmos.color = isExitPortal ? Color.green : Color.blue;
        Gizmos.DrawWireSphere(transform.position, 1f);

        // Draw arrow indicating portal direction
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, transform.forward * 2f);
    }

    void OnDrawGizmosSelected()
    {
        // Draw more detailed info when selected
        Gizmos.color = isExitPortal ? new Color(0, 1, 0, 0.3f) : new Color(0, 0, 1, 0.3f);

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            if (col is BoxCollider box)
            {
                Gizmos.DrawCube(box.center, box.size);
            }
            else if (col is SphereCollider sphere)
            {
                Gizmos.DrawSphere(sphere.center, sphere.radius);
            }
        }
    }
}
