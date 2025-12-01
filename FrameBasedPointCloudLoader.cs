using UnityEngine;
using UnityEngine.InputSystem;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Collections;

/// <summary>
/// Loads and renders point cloud frames from StreamingAssets
/// Based on CUT3R viser_utils.py PointCloudViewer
/// </summary>
public class FrameBasedPointCloudLoader : MonoBehaviour
{
    [Header("Dataset Selection")]
    [Tooltip("List of available datasets in StreamingAssets")]
    public string[] availableDatasets;

    [Tooltip("Currently selected dataset index")]
    public int selectedDatasetIndex = 0;

    [Tooltip("Root folder in StreamingAssets containing depth/, color/, camera/, conf/ folders")]
    public string dataFolder = "";

    [Header("Rendering Settings")]
    public Material pointCloudMaterial;
    public float pointSize = 0.01f;
    public float confidenceThreshold = 1.0f;

    [Header("Camera Settings")]
    public bool showCameras = true;
    public float cameraSize = 0.1f;
    public GameObject cameraFrustumPrefab;

    [Header("Playback Settings")]
    public bool autoPlay = false;
    public float playbackSpeed = 1.0f;
    public int currentFrame = 0;

    [Header("Visualization Mode")]
    [Tooltip("Show all frames (3D) or only current frame (4D)")]
    public bool show4D = false;

    [Header("Performance")]
    [Tooltip("Pre-render all frames at start (faster playback but uses more memory)")]
    public bool preRenderAllFrames = true;

    [Header("Coordinate System")]
    [Tooltip("Coordinate conversion mode: 0=None, 1=FlipY, 2=FlipYZ, 3=OpenGLToUnity(FlipZ), 4=RightHandToLeftHand, 5=CompleteFlip, 6=OpenCVToUnity")]
    [Range(0, 6)]
    public int coordinateConversionMode = 3;

    [Header("Runtime Data")]
    public int totalFrames = 0;
    public List<FrameData> frames = new List<FrameData>();

    private List<GameObject> frameObjects = new List<GameObject>(); // One per frame
    private List<GameObject> cameraObjects = new List<GameObject>();
    private bool isPlaying = false;
    private bool isPreRendered = false;
    private int previousCoordinateMode = -1; // Track mode changes

    // Arrow key hold detection
    private float arrowKeyHoldTime = 0f;
    private const float holdThreshold = 0.5f; // 0.5초 후부터 연속 재생
    private const float repeatInterval = 0.1f; // 0.1초마다 프레임 넘김
    private float lastRepeatTime = 0f;

    void Start()
    {
        previousCoordinateMode = coordinateConversionMode; // Initialize tracking

        // Scan for available datasets
        ScanAvailableDatasets();

        // Load selected dataset
        LoadAllFrames();
    }

    void Update()
    {
        // Detect coordinate mode change during runtime
        if (previousCoordinateMode != -1 && previousCoordinateMode != coordinateConversionMode)
        {
            Debug.Log($"Coordinate mode changed from {previousCoordinateMode} to {coordinateConversionMode} - Reloading frames...");
            ReloadFramesWithNewCoordinateMode();
        }
        previousCoordinateMode = coordinateConversionMode;

        if (autoPlay && !isPlaying && frames.Count > 0)
        {
            StartCoroutine(PlayFrames());
        }

        // Keyboard controls using new Input System
        if (Keyboard.current != null)
        {
            // Arrow key hold detection for continuous frame advance
            bool rightArrowPressed = Keyboard.current.rightArrowKey.isPressed;
            bool leftArrowPressed = Keyboard.current.leftArrowKey.isPressed;

            if (rightArrowPressed || leftArrowPressed)
            {
                arrowKeyHoldTime += Time.deltaTime;

                // Initial press
                if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
                {
                    NextFrame();
                    arrowKeyHoldTime = 0f;
                    lastRepeatTime = 0f;
                }
                else if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
                {
                    PreviousFrame();
                    arrowKeyHoldTime = 0f;
                    lastRepeatTime = 0f;
                }
                // Continuous advance after holding
                else if (arrowKeyHoldTime > holdThreshold)
                {
                    if (Time.time - lastRepeatTime > repeatInterval)
                    {
                        if (rightArrowPressed)
                        {
                            NextFrame();
                        }
                        else if (leftArrowPressed)
                        {
                            PreviousFrame();
                        }
                        lastRepeatTime = Time.time;
                    }
                }
            }
            else
            {
                // Reset hold time when keys are released
                arrowKeyHoldTime = 0f;
                lastRepeatTime = 0f;
            }

            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                autoPlay = !autoPlay;
            }
            else if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.tKey.wasPressedThisFrame)
            {
                // Toggle 4D mode with '4' or 'T' key
                Toggle4DMode();
                Debug.Log($"4D Mode: {show4D} (Accumulate frames: {!show4D})");
            }
            else if (Keyboard.current.cKey.wasPressedThisFrame)
            {
                // Cycle through coordinate modes with 'C' key
                CycleCoordinateMode();
            }
            else if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.digit2Key.wasPressedThisFrame ||
                     Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.digit4Key.wasPressedThisFrame ||
                     Keyboard.current.digit5Key.wasPressedThisFrame || Keyboard.current.digit6Key.wasPressedThisFrame ||
                     Keyboard.current.digit7Key.wasPressedThisFrame || Keyboard.current.digit8Key.wasPressedThisFrame ||
                     Keyboard.current.digit9Key.wasPressedThisFrame)
            {
                // Switch dataset with number keys 1-9
                int keyNumber = 0;
                if (Keyboard.current.digit1Key.wasPressedThisFrame) keyNumber = 1;
                else if (Keyboard.current.digit2Key.wasPressedThisFrame) keyNumber = 2;
                else if (Keyboard.current.digit3Key.wasPressedThisFrame) keyNumber = 3;
                else if (Keyboard.current.digit4Key.wasPressedThisFrame) keyNumber = 4;
                else if (Keyboard.current.digit5Key.wasPressedThisFrame) keyNumber = 5;
                else if (Keyboard.current.digit6Key.wasPressedThisFrame) keyNumber = 6;
                else if (Keyboard.current.digit7Key.wasPressedThisFrame) keyNumber = 7;
                else if (Keyboard.current.digit8Key.wasPressedThisFrame) keyNumber = 8;
                else if (Keyboard.current.digit9Key.wasPressedThisFrame) keyNumber = 9;

                int datasetIndex = keyNumber - 1; // 1 키 = index 0
                if (availableDatasets != null && datasetIndex >= 0 && datasetIndex < availableDatasets.Length)
                {
                    SwitchDataset(datasetIndex);
                }
            }
            else if (Keyboard.current.nKey.wasPressedThisFrame)
            {
                // Next dataset with 'N' key
                if (availableDatasets != null && availableDatasets.Length > 0)
                {
                    int nextIndex = (selectedDatasetIndex + 1) % availableDatasets.Length;
                    SwitchDataset(nextIndex);
                }
            }
            else if (Keyboard.current.pKey.wasPressedThisFrame)
            {
                // Previous dataset with 'P' key
                if (availableDatasets != null && availableDatasets.Length > 0)
                {
                    int prevIndex = (selectedDatasetIndex - 1 + availableDatasets.Length) % availableDatasets.Length;
                    SwitchDataset(prevIndex);
                }
            }
        }
    }

    /// <summary>
    /// Scan StreamingAssets for available datasets
    /// </summary>
    void ScanAvailableDatasets()
    {
        string streamingAssetsPath = Application.streamingAssetsPath;

        // If dataFolder is specified, use it directly
        if (!string.IsNullOrEmpty(dataFolder))
        {
            availableDatasets = new string[] { dataFolder };
            selectedDatasetIndex = 0;
            Debug.Log($"Using specified dataset: {dataFolder}");
            return;
        }

        // Otherwise, scan for all folders containing depth/ subfolder
        List<string> datasets = new List<string>();

        try
        {
            // Check root folder first (legacy support)
            if (Directory.Exists(Path.Combine(streamingAssetsPath, "depth")))
            {
                datasets.Add(""); // Empty string = root
            }

            // Scan all subdirectories
            string[] subdirectories = Directory.GetDirectories(streamingAssetsPath);
            foreach (string dir in subdirectories)
            {
                string folderName = Path.GetFileName(dir);
                string depthPath = Path.Combine(dir, "depth");

                if (Directory.Exists(depthPath))
                {
                    datasets.Add(folderName);
                }
            }

            availableDatasets = datasets.ToArray();

            if (availableDatasets.Length == 0)
            {
                Debug.LogWarning("No datasets found in StreamingAssets. Please create a folder with depth/, color/, camera/, conf/ subfolders.");
            }
            else
            {
                Debug.Log($"Found {availableDatasets.Length} dataset(s):");
                for (int i = 0; i < availableDatasets.Length; i++)
                {
                    string displayName = string.IsNullOrEmpty(availableDatasets[i]) ? "[Root]" : availableDatasets[i];
                    Debug.Log($"  [{i + 1}] {displayName}");
                }

                // Select first dataset by default
                if (selectedDatasetIndex >= availableDatasets.Length)
                    selectedDatasetIndex = 0;

                dataFolder = availableDatasets[selectedDatasetIndex];
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error scanning datasets: {e.Message}");
            availableDatasets = new string[] { "" };
            selectedDatasetIndex = 0;
        }
    }

    /// <summary>
    /// Switch to a different dataset
    /// </summary>
    void SwitchDataset(int datasetIndex)
    {
        if (availableDatasets == null || datasetIndex < 0 || datasetIndex >= availableDatasets.Length)
            return;

        if (datasetIndex == selectedDatasetIndex)
            return; // Already selected

        selectedDatasetIndex = datasetIndex;
        dataFolder = availableDatasets[selectedDatasetIndex];

        string displayName = string.IsNullOrEmpty(dataFolder) ? "[Root]" : dataFolder;
        Debug.Log($"Switching to dataset [{selectedDatasetIndex + 1}]: {displayName}");

        // Clear current data
        frames.Clear();
        ClearVisualization();
        isPreRendered = false;
        currentFrame = 0;

        // Load new dataset
        LoadAllFrames();
    }

    /// <summary>
    /// Load all frames from StreamingAssets
    /// </summary>
    public void LoadAllFrames()
    {
        string basePath = Path.Combine(Application.streamingAssetsPath, dataFolder);

        string depthFolder = Path.Combine(basePath, "depth");
        string colorFolder = Path.Combine(basePath, "color");
        string cameraFolder = Path.Combine(basePath, "camera");
        string confFolder = Path.Combine(basePath, "conf");

        if (!Directory.Exists(depthFolder))
        {
            Debug.LogError($"Depth folder not found: {depthFolder}");
            return;
        }

        // Get all depth files
        string[] depthFiles = Directory.GetFiles(depthFolder, "*.npy")
            .OrderBy(f => f)
            .ToArray();

        totalFrames = depthFiles.Length;
        Debug.Log($"Found {totalFrames} frames");

        // Load each frame
        for (int i = 0; i < depthFiles.Length; i++)
        {
            string frameNumber = Path.GetFileNameWithoutExtension(depthFiles[i]);

            string depthPath = depthFiles[i];
            string colorPath = Path.Combine(colorFolder, frameNumber + ".png");
            string cameraPath = Path.Combine(cameraFolder, frameNumber + ".npz");
            string confPath = Path.Combine(confFolder, frameNumber + ".npy");

            FrameData frame = LoadFrame(i, depthPath, colorPath, cameraPath, confPath);
            if (frame != null)
            {
                frames.Add(frame);
            }
        }

        Debug.Log($"Loaded {frames.Count} frames successfully");

        // Pre-render all frames if enabled
        if (preRenderAllFrames && frames.Count > 0)
        {
            PreRenderAllFrames();
        }

        // Update visualization for initial frame
        if (frames.Count > 0)
        {
            UpdateVisualization();
        }
    }

    /// <summary>
    /// Load a single frame
    /// </summary>
    FrameData LoadFrame(int frameIndex, string depthPath, string colorPath, string cameraPath, string confPath)
    {
        try
        {
            FrameData frame = new FrameData { frameIndex = frameIndex };

            // Load depth map
            frame.depthMap = NumpyReader.ReadNpy(depthPath, out frame.depthShape);
            if (frame.depthMap == null)
            {
                Debug.LogError($"Failed to load depth: {depthPath}");
                return null;
            }

            // Load color image
            if (File.Exists(colorPath))
            {
                byte[] colorBytes = File.ReadAllBytes(colorPath);
                frame.colorImage = new Texture2D(2, 2);
                frame.colorImage.LoadImage(colorBytes);
            }

            // Load camera data
            if (File.Exists(cameraPath))
            {
                var cameraData = NumpyReader.ReadNpz(cameraPath);
                if (cameraData != null)
                {
                    if (cameraData.ContainsKey("pose"))
                    {
                        frame.pose = cameraData["pose"].data;
                    }
                    if (cameraData.ContainsKey("intrinsics"))
                    {
                        frame.intrinsics = cameraData["intrinsics"].data;
                    }
                }
            }

            // Load confidence map
            if (File.Exists(confPath))
            {
                frame.confidenceMap = NumpyReader.ReadNpy(confPath, out int[] confShape);
            }

            // Convert depth to point cloud
            frame.pointCloud = DepthToPointCloud.ConvertDepthToPointCloud(
                frame.depthMap,
                frame.depthShape,
                frame.colorImage,
                frame.intrinsics,
                frame.pose,
                frame.confidenceMap,
                confidenceThreshold,
                coordinateConversionMode
            );

            if (frame.pointCloud == null || frame.pointCloud.pointCount == 0)
            {
                Debug.LogWarning($"Frame {frameIndex} has no valid points");
                return null;
            }

            Debug.Log($"Frame {frameIndex}: {frame.pointCloud.pointCount} points");
            return frame;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error loading frame {frameIndex}: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// Pre-render all frames and keep them in memory
    /// </summary>
    void PreRenderAllFrames()
    {
        Debug.Log("Pre-rendering all frames...");

        for (int i = 0; i < frames.Count; i++)
        {
            GameObject frameObj = RenderFrameToGameObject(frames[i], i);
            frameObj.SetActive(false); // Start hidden
            frameObjects.Add(frameObj);
        }

        isPreRendered = true;
        Debug.Log($"Pre-rendered {frameObjects.Count} frames");
    }

    /// <summary>
    /// Update visualization based on current mode
    /// </summary>
    public void UpdateVisualization()
    {
        if (isPreRendered)
        {
            // Use pre-rendered frames (just toggle visibility)
            UpdateVisualizationFast();
        }
        else
        {
            // Re-render each time (slower but uses less memory)
            UpdateVisualizationDynamic();
        }
    }

    /// <summary>
    /// Fast visualization update using pre-rendered frames
    /// </summary>
    void UpdateVisualizationFast()
    {
        if (show4D)
        {
            // Show only current frame
            for (int i = 0; i < frameObjects.Count; i++)
            {
                frameObjects[i].SetActive(i == currentFrame);
            }
        }
        else
        {
            // Show all frames up to current
            for (int i = 0; i < frameObjects.Count; i++)
            {
                frameObjects[i].SetActive(i <= currentFrame);
            }
        }
    }

    /// <summary>
    /// Dynamic visualization update (re-render each time)
    /// </summary>
    void UpdateVisualizationDynamic()
    {
        ClearVisualization();

        if (show4D)
        {
            // Show only current frame
            if (currentFrame >= 0 && currentFrame < frames.Count)
            {
                GameObject frameObj = RenderFrameToGameObject(frames[currentFrame], currentFrame);
                frameObjects.Add(frameObj);
            }
        }
        else
        {
            // Show all frames up to current
            for (int i = 0; i <= currentFrame && i < frames.Count; i++)
            {
                GameObject frameObj = RenderFrameToGameObject(frames[i], i);
                frameObjects.Add(frameObj);
            }
        }
    }

    /// <summary>
    /// Render a single frame and return the GameObject
    /// </summary>
    GameObject RenderFrameToGameObject(FrameData frame, int frameIndex)
    {
        if (frame.pointCloud == null || frame.pointCloud.pointCount == 0)
        {
            return null;
        }

        // Create parent object for this frame
        GameObject frameObject = new GameObject($"Frame_{frameIndex:D6}");
        frameObject.transform.SetParent(transform);

        // Render point cloud
        GameObject pcObject = RenderPointCloud(frame.pointCloud, frameObject.transform);

        // Render camera frustum
        if (showCameras && frame.pose != null)
        {
            GameObject camObject = RenderCameraFrustum(frame, frameObject.transform);
        }

        return frameObject;
    }

    /// <summary>
    /// Render point cloud as mesh
    /// </summary>
    GameObject RenderPointCloud(PointCloudData pointCloud, Transform parent)
    {
        GameObject pcObject = new GameObject("PointCloud");
        pcObject.transform.SetParent(parent);

        int maxVerticesPerMesh = 650000;
        int numMeshes = Mathf.CeilToInt((float)pointCloud.pointCount / maxVerticesPerMesh);

        for (int meshIndex = 0; meshIndex < numMeshes; meshIndex++)
        {
            int startIdx = meshIndex * maxVerticesPerMesh;
            int endIdx = Mathf.Min(startIdx + maxVerticesPerMesh, pointCloud.pointCount);
            int vertexCount = endIdx - startIdx;

            Mesh mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

            Vector3[] vertices = new Vector3[vertexCount];
            Color[] colors = new Color[vertexCount];
            int[] indices = new int[vertexCount];

            for (int i = 0; i < vertexCount; i++)
            {
                vertices[i] = pointCloud.points[startIdx + i];
                colors[i] = pointCloud.colors[startIdx + i];
                indices[i] = i;
            }

            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.SetIndices(indices, MeshTopology.Points, 0);
            mesh.RecalculateBounds();

            GameObject meshObject = new GameObject($"Mesh_{meshIndex}");
            meshObject.transform.SetParent(pcObject.transform);

            MeshFilter meshFilter = meshObject.AddComponent<MeshFilter>();
            meshFilter.mesh = mesh;

            MeshRenderer meshRenderer = meshObject.AddComponent<MeshRenderer>();

            // Create or use appropriate material
            Material material;
            if (pointCloudMaterial != null)
            {
                material = new Material(pointCloudMaterial);
                // If the assigned material doesn't support point cloud rendering, use our custom shader
                if (!material.shader.name.Contains("PointCloud"))
                {
                    Shader pointShader = Shader.Find("Custom/PointCloudURP");
                    if (pointShader == null)
                        pointShader = Shader.Find("Custom/PointCloud");

                    if (pointShader != null)
                    {
                        material.shader = pointShader;
                    }
                }
            }
            else
            {
                material = CreateDefaultMaterial();
            }

            // Set shader properties
            material.SetFloat("_PointSize", pointSize);
            meshRenderer.material = material;
        }

        return pcObject;
    }

    /// <summary>
    /// Render camera frustum
    /// </summary>
    GameObject RenderCameraFrustum(FrameData frame, Transform parent)
    {
        if (frame.pose == null || frame.intrinsics == null)
        {
            return null;
        }

        GameObject camObject = new GameObject("Camera");
        camObject.transform.SetParent(parent);

        // Extract camera position and rotation from pose matrix
        Matrix4x4 poseMatrix = DepthToPointCloud.ArrayToMatrix4x4(frame.pose);

        // Apply the SAME coordinate conversion as point cloud
        Vector3 position = poseMatrix.GetColumn(3);
        position = ApplyCoordinateConversionToPoint(position, coordinateConversionMode);

        // Extract forward and up vectors and convert them too
        Vector3 forward = poseMatrix.GetColumn(2);
        Vector3 up = poseMatrix.GetColumn(1);
        forward = ApplyCoordinateConversionToDirection(forward, coordinateConversionMode);
        up = ApplyCoordinateConversionToDirection(up, coordinateConversionMode);

        Quaternion rotation = Quaternion.LookRotation(forward, up);

        camObject.transform.position = position;
        camObject.transform.rotation = rotation;
        camObject.transform.localScale = Vector3.one * cameraSize;

        // Use prefab if available, otherwise create simple visualization
        if (cameraFrustumPrefab != null)
        {
            GameObject frustum = Instantiate(cameraFrustumPrefab, camObject.transform);
        }
        else
        {
            // Create simple camera visualization
            CreateSimpleCameraVisualization(camObject);
        }

        return camObject;
    }

    /// <summary>
    /// Create simple camera visualization using lines
    /// </summary>
    void CreateSimpleCameraVisualization(GameObject camObject)
    {
        LineRenderer lineRenderer = camObject.AddComponent<LineRenderer>();
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        lineRenderer.startColor = Color.green;
        lineRenderer.endColor = Color.green;
        lineRenderer.startWidth = 0.01f;
        lineRenderer.endWidth = 0.01f;
        lineRenderer.positionCount = 5;

        // Simple pyramid shape for camera frustum
        Vector3[] positions = new Vector3[]
        {
            Vector3.zero,
            new Vector3(-0.5f, -0.5f, 1f),
            new Vector3(0.5f, -0.5f, 1f),
            new Vector3(0.5f, 0.5f, 1f),
            new Vector3(-0.5f, 0.5f, 1f)
        };

        lineRenderer.SetPositions(positions);
        lineRenderer.loop = true;
    }

    /// <summary>
    /// Clear all visualization
    /// </summary>
    void ClearVisualization()
    {
        foreach (var obj in frameObjects)
        {
            if (obj != null)
            {
                Destroy(obj);
            }
        }
        frameObjects.Clear();

        foreach (var obj in cameraObjects)
        {
            if (obj != null)
            {
                Destroy(obj);
            }
        }
        cameraObjects.Clear();
    }

    /// <summary>
    /// Create default point cloud material
    /// </summary>
    Material CreateDefaultMaterial()
    {
        // Use PSIZE point shaders (compatible with all GPUs)
        Shader shader = Shader.Find("Custom/PointCloudURP");

        // Fall back to built-in shader
        if (shader == null)
        {
            shader = Shader.Find("Custom/PointCloud");
        }

        // Last resort fallback
        if (shader == null)
        {
            Debug.LogWarning("Custom PointCloud shaders not found, using fallback");
            shader = Shader.Find("Unlit/Color");
        }

        Material mat = new Material(shader);
        mat.SetFloat("_PointSize", pointSize);
        mat.enableInstancing = true;

        Debug.Log($"Using {shader.name} shader for point cloud rendering");
        return mat;
    }

    /// <summary>
    /// Playback coroutine
    /// </summary>
    IEnumerator PlayFrames()
    {
        isPlaying = true;

        while (autoPlay && frames.Count > 0)
        {
            currentFrame = (currentFrame + 1) % frames.Count;
            UpdateVisualization();

            yield return new WaitForSeconds(1.0f / playbackSpeed);
        }

        isPlaying = false;
    }

    /// <summary>
    /// Go to next frame
    /// </summary>
    public void NextFrame()
    {
        if (frames.Count > 0)
        {
            currentFrame = (currentFrame + 1) % frames.Count;
            UpdateVisualization();
        }
    }

    /// <summary>
    /// Go to previous frame
    /// </summary>
    public void PreviousFrame()
    {
        if (frames.Count > 0)
        {
            currentFrame = (currentFrame - 1 + frames.Count) % frames.Count;
            UpdateVisualization();
        }
    }

    /// <summary>
    /// Jump to specific frame
    /// </summary>
    public void GoToFrame(int frameIndex)
    {
        if (frameIndex >= 0 && frameIndex < frames.Count)
        {
            currentFrame = frameIndex;
            UpdateVisualization();
        }
    }

    /// <summary>
    /// Toggle playback
    /// </summary>
    public void TogglePlayback()
    {
        autoPlay = !autoPlay;
        if (autoPlay && !isPlaying)
        {
            StartCoroutine(PlayFrames());
        }
    }

    /// <summary>
    /// Toggle visualization mode
    /// </summary>
    public void Toggle4DMode()
    {
        show4D = !show4D;
        UpdateVisualization();
    }

    /// <summary>
    /// Cycle through coordinate conversion modes with 'C' key
    /// </summary>
    void CycleCoordinateMode()
    {
        coordinateConversionMode = (coordinateConversionMode + 1) % 7; // 0-6
        string[] modeNames = { "None", "FlipY", "FlipYZ", "OpenGL→Unity(FlipZ)", "RightHand→LeftHand", "CompleteFlip", "OpenCV→Unity" };
        Debug.Log($"Coordinate Mode: {coordinateConversionMode} ({modeNames[coordinateConversionMode]})");
    }

    /// <summary>
    /// Reload all frames with new coordinate conversion mode
    /// </summary>
    void ReloadFramesWithNewCoordinateMode()
    {
        // Save current frame index
        int savedFrame = currentFrame;

        // Clear existing visualizations
        ClearVisualization();

        // Mark as not pre-rendered so we rebuild
        isPreRendered = false;

        // Re-convert all point clouds with new coordinate mode
        for (int i = 0; i < frames.Count; i++)
        {
            FrameData frame = frames[i];

            // Re-convert depth to point cloud with new coordinate mode
            frame.pointCloud = DepthToPointCloud.ConvertDepthToPointCloud(
                frame.depthMap,
                frame.depthShape,
                frame.colorImage,
                frame.intrinsics,
                frame.pose,
                frame.confidenceMap,
                confidenceThreshold,
                coordinateConversionMode
            );

            if (frame.pointCloud != null)
            {
                Debug.Log($"Reloaded Frame {i}: {frame.pointCloud.pointCount} points");
            }
        }

        // Pre-render all frames again if enabled
        if (preRenderAllFrames && frames.Count > 0)
        {
            PreRenderAllFrames();
        }

        // Restore frame index and update visualization
        currentFrame = savedFrame;
        UpdateVisualization();

        Debug.Log($"Coordinate mode switch complete! Now using mode {coordinateConversionMode}");
    }

    /// <summary>
    /// Apply coordinate conversion to a point (position)
    /// </summary>
    Vector3 ApplyCoordinateConversionToPoint(Vector3 point, int mode)
    {
        switch (mode)
        {
            case 0: // None
                return point;
            case 1: // Flip Y only
                return new Vector3(point.x, -point.y, point.z);
            case 2: // Flip Y and Z
                return new Vector3(point.x, -point.y, -point.z);
            case 3: // OpenGL to Unity (default)
                return new Vector3(point.x, point.y, -point.z);
            case 4: // Right-hand to Left-hand
                return new Vector3(-point.x, point.y, point.z);
            case 5: // Complete flip
                return new Vector3(-point.x, -point.y, -point.z);
            
            // [추가됨] Case 6: OpenCV(Y-Down) -> Unity(Y-Up) 변환
            // Y축을 반전시켜 상하를 맞추고, 동시에 왼손 좌표계로 변환
            case 6: 
                return new Vector3(point.x, -point.y, point.z); 
                
            default:
                return new Vector3(point.x, point.y, -point.z);
        }
    }

    /// <summary>
    /// Apply coordinate conversion to a direction vector
    /// </summary>
    Vector3 ApplyCoordinateConversionToDirection(Vector3 direction, int mode)
    {
        // Same transformation as point, but direction vectors
        switch (mode)
        {
            case 0: // None
                return direction;
            case 1: // Flip Y only
                return new Vector3(direction.x, -direction.y, direction.z);
            case 2: // Flip Y and Z
                return new Vector3(direction.x, -direction.y, -direction.z);
            case 3: // OpenGL to Unity (default)
                return new Vector3(direction.x, direction.y, -direction.z);
            case 4: // Right-hand to Left-hand
                return new Vector3(-direction.x, direction.y, direction.z);
            case 5: // Complete flip
                return new Vector3(-direction.x, -direction.y, -direction.z);
// [추가됨] Case 6: OpenCV(Y-Down) -> Unity(Y-Up) 변환
            // Y축을 반전시켜 상하를 맞추고, 동시에 왼손 좌표계로 변환
            case 6: 
                return new Vector3(direction.x, -direction.y, direction.z); 
                
            default:
                return new Vector3(direction.x, direction.y, -direction.z);
        }
    }
}

/// <summary>
/// Data structure for a single frame
/// </summary>
[System.Serializable]
public class FrameData
{
    public int frameIndex;
    public float[] depthMap;
    public int[] depthShape;
    public Texture2D colorImage;
    public float[] pose;        // 4x4 camera-to-world matrix
    public float[] intrinsics;  // 3x3 intrinsics matrix
    public float[] confidenceMap;
    public PointCloudData pointCloud;
}
