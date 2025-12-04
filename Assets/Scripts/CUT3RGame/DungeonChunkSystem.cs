using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Manages dungeon chunks using frame ranges from FrameBasedPointCloudLoader
/// Allows procedural dungeon generation by randomly combining frame chunks
/// </summary>
[System.Serializable]
public class DungeonChunk
{
    public string chunkName;
    public int startFrame;
    public int endFrame;
    public Vector3 entrancePosition;  // Portal entrance
    public Vector3 exitPosition;      // Portal exit
    public float difficulty;          // For progression

    [Header("Spawn Points")]
    public List<Vector3> monsterSpawnPoints = new List<Vector3>();
    public List<Vector3> itemSpawnPoints = new List<Vector3>();

    [Header("Combat Settings")]
    public bool hasCombatEncounter = true;  // Does this chunk have combat?
    public int combatFrame = -1;            // Frame where combat occurs (-1 = random)

    public int FrameCount => endFrame - startFrame + 1;
}

public class DungeonChunkSystem : MonoBehaviour
{
    [Header("References")]
    public FrameBasedPointCloudLoader pointCloudLoader;

    [Header("Dungeon Chunks")]
    [Tooltip("Define frame ranges for each dungeon chunk")]
    public List<DungeonChunk> dungeonChunks = new List<DungeonChunk>();

    [Header("Procedural Generation")]
    [Tooltip("Number of chunks in a dungeon run")]
    public int chunksPerRun = 5;

    [Tooltip("Seed for random generation (0 = random)")]
    public int randomSeed = 0;

    [Header("Automatic Progression")]
    [Tooltip("Automatically transition to next chunk when reaching last frame")]
    public bool autoTransitionOnLastFrame = true;

    [Tooltip("Delay before auto-transition (seconds)")]
    public float transitionDelay = 2f;

    [Header("Combat System")]
    [Tooltip("Pause playback when combat encounter is triggered")]
    public bool pauseOnCombat = true;

    [Tooltip("Portal prefab to spawn for auto-transition")]
    public GameObject autoTransitionPortalPrefab;

    [Header("Current State")]
    public int currentChunkIndex = 0;
    public List<DungeonChunk> currentDungeonSequence = new List<DungeonChunk>();
    public bool isInCombat = false;
    public int currentCombatFrame = -1;

    [Header("Debug")]
    public bool showDebugInfo = true;

    private System.Random random;
    private bool hasReachedLastFrame = false;
    private bool hasSpawnedAutoPortal = false;
    private bool hasCombatTriggered = false;

    void Start()
    {
        // Find FrameBasedPointCloudLoader if not assigned
        if (pointCloudLoader == null)
        {
            pointCloudLoader = FindObjectOfType<FrameBasedPointCloudLoader>();
        }

        // Initialize random seed
        if (randomSeed == 0)
        {
            randomSeed = System.DateTime.Now.Millisecond;
        }
        random = new System.Random(randomSeed);

        if (showDebugInfo)
        {
            Debug.Log($"DungeonChunkSystem: Initialized with seed {randomSeed}");
            Debug.Log($"Available chunks: {dungeonChunks.Count}");
        }
    }

    void Update()
    {
        if (pointCloudLoader == null || currentDungeonSequence.Count == 0)
            return;

        DungeonChunk currentChunk = GetCurrentChunk();
        if (currentChunk == null)
            return;

        int currentFrame = pointCloudLoader.currentFrame;

        // Check for combat encounter trigger
        CheckCombatEncounter(currentChunk, currentFrame);

        // Check for last frame auto-transition
        CheckAutoTransition(currentChunk, currentFrame);
    }

    /// <summary>
    /// Check if we should trigger combat at current frame
    /// </summary>
    void CheckCombatEncounter(DungeonChunk chunk, int currentFrame)
    {
        if (!chunk.hasCombatEncounter || hasCombatTriggered || isInCombat)
            return;

        // Determine combat frame if not set
        if (currentCombatFrame == -1)
        {
            // Random frame within chunk range (middle 50% to avoid entrance/exit)
            int frameRange = chunk.FrameCount;
            int minFrame = chunk.startFrame + (int)(frameRange * 0.25f);
            int maxFrame = chunk.endFrame - (int)(frameRange * 0.25f);
            currentCombatFrame = random.Next(minFrame, maxFrame + 1);

            if (showDebugInfo)
            {
                Debug.Log($"Combat frame set to {currentCombatFrame} (chunk range: {chunk.startFrame}-{chunk.endFrame})");
            }
        }

        // Trigger combat when reaching combat frame
        if (currentFrame >= currentCombatFrame && !hasCombatTriggered)
        {
            TriggerCombatEncounter(chunk);
        }
    }

    /// <summary>
    /// Trigger combat encounter
    /// </summary>
    void TriggerCombatEncounter(DungeonChunk chunk)
    {
        hasCombatTriggered = true;
        isInCombat = true;

        if (showDebugInfo)
        {
            Debug.Log($"=== Combat Encounter Triggered at frame {currentCombatFrame} ===");
        }

        // Pause playback
        if (pauseOnCombat && pointCloudLoader != null)
        {
            pointCloudLoader.autoPlay = false;
        }

        // Spawn monsters
        SpawnMonstersForCurrentChunk(null); // Will use prefab if assigned

        // Trigger event for UI/game systems
        OnCombatStarted();
    }

    /// <summary>
    /// Called when combat starts
    /// </summary>
    void OnCombatStarted()
    {
        // Hook this up to your combat UI, enemy AI, etc.
        UnityEngine.Events.UnityEvent onCombatStart = new UnityEngine.Events.UnityEvent();
        onCombatStart?.Invoke();
    }

    /// <summary>
    /// End combat and resume playback
    /// Call this when player wins combat
    /// </summary>
    public void EndCombat()
    {
        if (!isInCombat)
            return;

        isInCombat = false;

        if (showDebugInfo)
        {
            Debug.Log("=== Combat Ended ===");
        }

        // Resume playback
        if (pointCloudLoader != null)
        {
            pointCloudLoader.autoPlay = true;
        }

        // Trigger event
        OnCombatEnded();
    }

    /// <summary>
    /// Called when combat ends
    /// </summary>
    void OnCombatEnded()
    {
        UnityEngine.Events.UnityEvent onCombatEnd = new UnityEngine.Events.UnityEvent();
        onCombatEnd?.Invoke();
    }

    /// <summary>
    /// Check if we should auto-transition to next chunk
    /// </summary>
    void CheckAutoTransition(DungeonChunk chunk, int currentFrame)
    {
        if (!autoTransitionOnLastFrame)
            return;

        // Check if reached last frame of chunk
        bool isAtLastFrame = currentFrame >= chunk.endFrame;

        if (isAtLastFrame && !hasReachedLastFrame)
        {
            hasReachedLastFrame = true;

            if (showDebugInfo)
            {
                Debug.Log($"Reached last frame ({chunk.endFrame}) of chunk {chunk.chunkName}");
            }

            // Spawn auto-transition portal
            if (!hasSpawnedAutoPortal && autoTransitionPortalPrefab != null)
            {
                SpawnAutoTransitionPortal(chunk);
            }
            else
            {
                // Directly transition after delay if no portal prefab
                Invoke(nameof(AutoTransitionToNextChunk), transitionDelay);
            }
        }
        else if (!isAtLastFrame && hasReachedLastFrame)
        {
            // Reset if we moved away from last frame
            hasReachedLastFrame = false;
        }
    }

    /// <summary>
    /// Spawn portal for automatic transition
    /// </summary>
    void SpawnAutoTransitionPortal(DungeonChunk chunk)
    {
        if (hasSpawnedAutoPortal)
            return;

        hasSpawnedAutoPortal = true;

        Vector3 spawnPosition = chunk.exitPosition != Vector3.zero
            ? chunk.exitPosition
            : pointCloudLoader.transform.position + Vector3.forward * 3f;

        GameObject portal = Instantiate(autoTransitionPortalPrefab, spawnPosition, Quaternion.identity);
        portal.name = $"AutoTransition_Portal_{chunk.chunkName}";
        portal.tag = "Portal";

        PortalController portalController = portal.GetComponent<PortalController>();
        if (portalController != null)
        {
            portalController.dungeonSystem = this;
            portalController.isExitPortal = true;
        }

        if (showDebugInfo)
        {
            Debug.Log($"Spawned auto-transition portal at {spawnPosition}");
        }
    }

    /// <summary>
    /// Automatically transition to next chunk (called by Invoke or portal)
    /// </summary>
    void AutoTransitionToNextChunk()
    {
        if (showDebugInfo)
        {
            Debug.Log("Auto-transitioning to next chunk");
        }

        NextChunk();
    }

    /// <summary>
    /// Generate a random dungeon sequence
    /// </summary>
    public void GenerateNewDungeon()
    {
        currentDungeonSequence.Clear();
        currentChunkIndex = 0;

        // Strategy 1: Completely random (easy)
        for (int i = 0; i < chunksPerRun; i++)
        {
            int randomIndex = random.Next(0, dungeonChunks.Count);
            currentDungeonSequence.Add(dungeonChunks[randomIndex]);
        }

        if (showDebugInfo)
        {
            Debug.Log("=== New Dungeon Generated ===");
            for (int i = 0; i < currentDungeonSequence.Count; i++)
            {
                var chunk = currentDungeonSequence[i];
                Debug.Log($"  [{i}] {chunk.chunkName} (Frames {chunk.startFrame}-{chunk.endFrame})");
            }
        }
    }

    /// <summary>
    /// Generate dungeon with difficulty progression
    /// </summary>
    public void GenerateDungeonWithProgression()
    {
        currentDungeonSequence.Clear();
        currentChunkIndex = 0;

        // Sort chunks by difficulty
        var sortedChunks = dungeonChunks.OrderBy(c => c.difficulty).ToList();

        // Select chunks with increasing difficulty
        for (int i = 0; i < chunksPerRun; i++)
        {
            float progression = (float)i / (chunksPerRun - 1); // 0.0 to 1.0
            int index = Mathf.RoundToInt(progression * (sortedChunks.Count - 1));
            currentDungeonSequence.Add(sortedChunks[index]);
        }

        if (showDebugInfo)
        {
            Debug.Log("=== Progressive Dungeon Generated ===");
            for (int i = 0; i < currentDungeonSequence.Count; i++)
            {
                var chunk = currentDungeonSequence[i];
                Debug.Log($"  [{i}] {chunk.chunkName} (Difficulty: {chunk.difficulty:F1})");
            }
        }
    }

    /// <summary>
    /// Load a specific chunk (show its frame range)
    /// </summary>
    public void LoadChunk(int chunkIndex)
    {
        if (chunkIndex < 0 || chunkIndex >= currentDungeonSequence.Count)
        {
            Debug.LogError($"Invalid chunk index: {chunkIndex}");
            return;
        }

        currentChunkIndex = chunkIndex;
        DungeonChunk chunk = currentDungeonSequence[chunkIndex];

        // Reset chunk-specific state
        ResetChunkState();

        if (showDebugInfo)
        {
            Debug.Log($"Loading chunk [{chunkIndex}]: {chunk.chunkName} (Frames {chunk.startFrame}-{chunk.endFrame})");
        }

        // Set frame range in PointCloudLoader
        SetActiveFrameRange(chunk.startFrame, chunk.endFrame);

        // Jump to start frame of chunk
        if (pointCloudLoader != null)
        {
            pointCloudLoader.currentFrame = chunk.startFrame;
        }

        // Move camera to entrance
        // TODO: Implement camera transition
    }

    /// <summary>
    /// Reset state when loading new chunk
    /// </summary>
    void ResetChunkState()
    {
        hasReachedLastFrame = false;
        hasSpawnedAutoPortal = false;
        hasCombatTriggered = false;
        isInCombat = false;
        currentCombatFrame = -1;

        // Cancel any pending auto-transition
        CancelInvoke(nameof(AutoTransitionToNextChunk));
    }

    /// <summary>
    /// Advance to next chunk
    /// </summary>
    public void NextChunk()
    {
        // Clear previous chunk's spawned objects
        ClearSpawnedObjects();

        if (currentChunkIndex < currentDungeonSequence.Count - 1)
        {
            LoadChunk(currentChunkIndex + 1);
        }
        else
        {
            OnDungeonComplete();
        }
    }

    /// <summary>
    /// Called when dungeon run is completed
    /// </summary>
    void OnDungeonComplete()
    {
        if (showDebugInfo)
        {
            Debug.Log("=== Dungeon Complete! ===");
        }

        // Trigger victory events
        // You can hook this up to UI, achievements, rewards, etc.
        UnityEngine.Events.UnityEvent onVictory = new UnityEngine.Events.UnityEvent();
        onVictory?.Invoke();
    }

    /// <summary>
    /// Set active frame range in PointCloudLoader
    /// </summary>
    void SetActiveFrameRange(int startFrame, int endFrame)
    {
        if (pointCloudLoader == null)
            return;

        // Deactivate all frames
        for (int i = 0; i < pointCloudLoader.frames.Count; i++)
        {
            if (i < pointCloudLoader.FrameObjects.Count)
            {
                pointCloudLoader.FrameObjects[i].SetActive(false);
            }
        }

        // Activate frames in range
        for (int i = startFrame; i <= endFrame && i < pointCloudLoader.FrameObjects.Count; i++)
        {
            pointCloudLoader.FrameObjects[i].SetActive(true);
        }

        if (showDebugInfo)
        {
            Debug.Log($"Activated frames {startFrame} to {endFrame}");
        }
    }

    /// <summary>
    /// Get current chunk data
    /// </summary>
    public DungeonChunk GetCurrentChunk()
    {
        if (currentChunkIndex >= 0 && currentChunkIndex < currentDungeonSequence.Count)
        {
            return currentDungeonSequence[currentChunkIndex];
        }
        return null;
    }

    /// <summary>
    /// Quick setup: Create chunks from frame ranges
    /// </summary>
    [ContextMenu("Auto-Generate Chunks (10 frames each)")]
    public void AutoGenerateChunks()
    {
        if (pointCloudLoader == null)
        {
            Debug.LogError("PointCloudLoader not assigned!");
            return;
        }

        dungeonChunks.Clear();

        int totalFrames = pointCloudLoader.totalFrames;
        int framesPerChunk = 10; // Configurable

        for (int i = 0; i < totalFrames; i += framesPerChunk)
        {
            DungeonChunk chunk = new DungeonChunk
            {
                chunkName = $"Chunk_{i / framesPerChunk:D2}",
                startFrame = i,
                endFrame = Mathf.Min(i + framesPerChunk - 1, totalFrames - 1),
                difficulty = (float)i / totalFrames // Difficulty progression
            };

            dungeonChunks.Add(chunk);
        }

        Debug.Log($"Auto-generated {dungeonChunks.Count} chunks ({framesPerChunk} frames each)");
    }

    /// <summary>
    /// Spawn portals for the current chunk
    /// </summary>
    public void SpawnPortalsForCurrentChunk(GameObject portalPrefab)
    {
        if (portalPrefab == null)
        {
            Debug.LogError("Portal prefab is null!");
            return;
        }

        DungeonChunk chunk = GetCurrentChunk();
        if (chunk == null)
        {
            Debug.LogWarning("No current chunk to spawn portals for");
            return;
        }

        // Spawn exit portal at exit position
        if (chunk.exitPosition != Vector3.zero)
        {
            GameObject exitPortal = Instantiate(portalPrefab, chunk.exitPosition, Quaternion.identity);
            exitPortal.name = $"Portal_Exit_{chunk.chunkName}";

            PortalController portalController = exitPortal.GetComponent<PortalController>();
            if (portalController != null)
            {
                portalController.dungeonSystem = this;
                portalController.isExitPortal = true;
            }

            if (showDebugInfo)
            {
                Debug.Log($"Spawned exit portal for {chunk.chunkName} at {chunk.exitPosition}");
            }
        }
    }

    /// <summary>
    /// Spawn monsters at designated spawn points
    /// </summary>
    public void SpawnMonstersForCurrentChunk(GameObject monsterPrefab)
    {
        if (monsterPrefab == null)
        {
            Debug.LogError("Monster prefab is null!");
            return;
        }

        DungeonChunk chunk = GetCurrentChunk();
        if (chunk == null || chunk.monsterSpawnPoints.Count == 0)
        {
            return;
        }

        foreach (Vector3 spawnPoint in chunk.monsterSpawnPoints)
        {
            GameObject monster = Instantiate(monsterPrefab, spawnPoint, Quaternion.identity);
            monster.name = $"Monster_{chunk.chunkName}";

            if (showDebugInfo)
            {
                Debug.Log($"Spawned monster at {spawnPoint}");
            }
        }
    }

    /// <summary>
    /// Spawn items at designated spawn points
    /// </summary>
    public void SpawnItemsForCurrentChunk(GameObject itemPrefab)
    {
        if (itemPrefab == null)
        {
            Debug.LogError("Item prefab is null!");
            return;
        }

        DungeonChunk chunk = GetCurrentChunk();
        if (chunk == null || chunk.itemSpawnPoints.Count == 0)
        {
            return;
        }

        foreach (Vector3 spawnPoint in chunk.itemSpawnPoints)
        {
            GameObject item = Instantiate(itemPrefab, spawnPoint, Quaternion.identity);
            item.name = $"Item_{chunk.chunkName}";

            if (showDebugInfo)
            {
                Debug.Log($"Spawned item at {spawnPoint}");
            }
        }
    }

    /// <summary>
    /// Clear all spawned objects (monsters, items, portals)
    /// Call this before loading a new chunk
    /// </summary>
    public void ClearSpawnedObjects()
    {
        // Find and destroy all spawned objects
        // You can use tags or a parent container for cleaner management

        GameObject[] monsters = GameObject.FindGameObjectsWithTag("Monster");
        foreach (GameObject monster in monsters)
        {
            Destroy(monster);
        }

        GameObject[] items = GameObject.FindGameObjectsWithTag("Item");
        foreach (GameObject item in items)
        {
            Destroy(item);
        }

        GameObject[] portals = GameObject.FindGameObjectsWithTag("Portal");
        foreach (GameObject portal in portals)
        {
            Destroy(portal);
        }

        if (showDebugInfo)
        {
            Debug.Log($"Cleared {monsters.Length} monsters, {items.Length} items, {portals.Length} portals");
        }
    }

    /// <summary>
    /// Get progress through current dungeon run (0 to 1)
    /// </summary>
    public float GetDungeonProgress()
    {
        if (currentDungeonSequence.Count == 0)
            return 0f;

        return (float)(currentChunkIndex + 1) / currentDungeonSequence.Count;
    }

    /// <summary>
    /// Check if this is the last chunk
    /// </summary>
    public bool IsLastChunk()
    {
        return currentChunkIndex >= currentDungeonSequence.Count - 1;
    }

    /// <summary>
    /// Restart the current dungeon run
    /// </summary>
    public void RestartDungeon()
    {
        ClearSpawnedObjects();
        LoadChunk(0);
    }
}
