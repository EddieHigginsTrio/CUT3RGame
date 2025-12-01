using UnityEngine;
using System.IO;

/// <summary>
/// Automatically loads and sets up the complete 3D reconstruction scene
/// This is the main integration script that ties everything together
/// </summary>
public class AutoLoadPointCloud : MonoBehaviour
{
    [Header("Components")]
    public PointCloudLoader pointCloudLoader;
    public CameraTrajectory cameraTrajectory;
    public CameraPathPlayer cameraPlayer;

    [Header("Auto Setup")]
    public bool autoLoadOnStart = true;
    public bool createCameraIfMissing = true;

    [Header("File Paths")]
    public string resourcesFolderPath = ""; // Leave empty to use default Resources folder

    void Start()
    {
        if (autoLoadOnStart)
        {
            SetupScene();
        }
    }

    /// <summary>
    /// Complete scene setup - load point cloud and camera trajectory
    /// </summary>
    public void SetupScene()
    {
        Debug.Log("=== Starting CUT3R Scene Setup ===");

        // 1. Find or create components
        SetupComponents();

        // 2. Load point cloud
        if (pointCloudLoader != null)
        {
            pointCloudLoader.LoadPointCloud();
        }

        // 3. Load camera trajectory
        if (cameraTrajectory != null)
        {
            cameraTrajectory.LoadCameraTrajectory();
        }

        // 4. Setup camera player
        if (cameraPlayer != null && cameraTrajectory != null)
        {
            cameraPlayer.trajectory = cameraTrajectory;
            Debug.Log("Camera player configured");
        }

        Debug.Log("=== CUT3R Scene Setup Complete ===");
    }

    void SetupComponents()
    {
        // Find or create PointCloudLoader
        if (pointCloudLoader == null)
        {
            pointCloudLoader = FindObjectOfType<PointCloudLoader>();
            if (pointCloudLoader == null)
            {
                GameObject pcObject = new GameObject("PointCloudRenderer");
                pointCloudLoader = pcObject.AddComponent<PointCloudLoader>();
                Debug.Log("Created PointCloudLoader");
            }
        }

        // Find or create CameraTrajectory
        if (cameraTrajectory == null)
        {
            cameraTrajectory = FindObjectOfType<CameraTrajectory>();
            if (cameraTrajectory == null)
            {
                GameObject trajObject = new GameObject("CameraTrajectory");
                cameraTrajectory = trajObject.AddComponent<CameraTrajectory>();
                Debug.Log("Created CameraTrajectory");
            }
        }

        // Find or create Camera with CameraPathPlayer
        if (cameraPlayer == null)
        {
            cameraPlayer = FindObjectOfType<CameraPathPlayer>();
            if (cameraPlayer == null && createCameraIfMissing)
            {
                // Create new camera
                Camera mainCam = Camera.main;
                if (mainCam == null)
                {
                    GameObject camObject = new GameObject("ReconstructionCamera");
                    mainCam = camObject.AddComponent<Camera>();
                    camObject.tag = "MainCamera";
                }

                cameraPlayer = mainCam.gameObject.AddComponent<CameraPathPlayer>();
                Debug.Log("Created CameraPathPlayer on main camera");
            }
        }
    }

    /// <summary>
    /// Reload all reconstruction data
    /// </summary>
    public void ReloadAll()
    {
        if (pointCloudLoader != null)
        {
            pointCloudLoader.ClearPointCloud();
        }

        SetupScene();
    }

    /// <summary>
    /// Check if reconstruction files exist
    /// </summary>
    public bool CheckFilesExist()
    {
        string basePath = string.IsNullOrEmpty(resourcesFolderPath)
            ? Path.Combine(Application.dataPath, "Resources")
            : resourcesFolderPath;

        bool pointCloudExists = File.Exists(Path.Combine(basePath, "pointcloud.npz")) ||
                               File.Exists(Path.Combine(basePath, "pointcloud.bin"));
        bool sceneExists = File.Exists(Path.Combine(basePath, "scene.json"));
        bool cameraExists = File.Exists(Path.Combine(basePath, "camera.bin"));

        Debug.Log($"File check - PointCloud: {pointCloudExists}, Scene: {sceneExists}, Camera: {cameraExists}");

        return pointCloudExists && sceneExists;
    }
}
