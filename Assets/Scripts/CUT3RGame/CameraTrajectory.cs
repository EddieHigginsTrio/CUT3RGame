using UnityEngine;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// Stores and manages camera trajectory data from CUT3R reconstruction
/// </summary>
[System.Serializable]
public class CameraFrame
{
    public Matrix4x4 extrinsics; // Camera to world transform
    public Vector3 position;
    public Quaternion rotation;
    public int frameIndex;

    public CameraFrame(Matrix4x4 extrinsics, int frameIndex)
    {
        this.extrinsics = extrinsics;
        this.frameIndex = frameIndex;
        ExtractPositionAndRotation();
    }

    void ExtractPositionAndRotation()
    {
        // Extract position from the last column of the matrix
        position = new Vector3(
            extrinsics.m03,
            extrinsics.m13,
            extrinsics.m23
        );

        // Extract rotation from the 3x3 rotation part
        rotation = extrinsics.rotation;
    }
}

/// <summary>
/// Loads and manages camera trajectory from camera.bin file
/// </summary>
public class CameraTrajectory : MonoBehaviour
{
    [Header("File Settings")]
    public string cameraDataFileName = "camera.bin";

    [Header("Trajectory Data")]
    public List<CameraFrame> cameraFrames = new List<CameraFrame>();
    public int frameCount = 0;

    [Header("Visualization")]
    public bool drawGizmos = true;
    public Color trajectoryColor = Color.cyan;
    public float gizmoSize = 0.1f;

    void Start()
    {
        LoadCameraTrajectory();
    }

    /// <summary>
    /// Load camera trajectory from binary file
    /// </summary>
    public void LoadCameraTrajectory()
    {
        string resourcesPath = Path.Combine(Application.dataPath, "Resources", cameraDataFileName);
        string streamingAssetsPath = Path.Combine(Application.streamingAssetsPath, cameraDataFileName);

        string cameraPath = File.Exists(resourcesPath) ? resourcesPath : streamingAssetsPath;

        if (!File.Exists(cameraPath))
        {
            Debug.LogWarning($"Camera trajectory file not found at: {cameraPath}");
            return;
        }

        Debug.Log($"Loading camera trajectory from: {cameraPath}");

        try
        {
            using (BinaryReader reader = new BinaryReader(File.Open(cameraPath, FileMode.Open)))
            {
                long fileLength = reader.BaseStream.Length;
                int matrixSize = sizeof(float) * 16; // 4x4 matrix = 16 floats
                int numFrames = (int)(fileLength / matrixSize);

                cameraFrames.Clear();

                for (int i = 0; i < numFrames; i++)
                {
                    // Read 4x4 matrix (16 floats)
                    float[] matrixData = new float[16];
                    for (int j = 0; j < 16; j++)
                    {
                        matrixData[j] = reader.ReadSingle();
                    }

                    // Create Matrix4x4 (column-major order)
                    Matrix4x4 matrix = new Matrix4x4(
                        new Vector4(matrixData[0], matrixData[1], matrixData[2], matrixData[3]),
                        new Vector4(matrixData[4], matrixData[5], matrixData[6], matrixData[7]),
                        new Vector4(matrixData[8], matrixData[9], matrixData[10], matrixData[11]),
                        new Vector4(matrixData[12], matrixData[13], matrixData[14], matrixData[15])
                    );

                    CameraFrame frame = new CameraFrame(matrix, i);
                    cameraFrames.Add(frame);
                }

                frameCount = cameraFrames.Count;
                Debug.Log($"Loaded {frameCount} camera frames");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error loading camera trajectory: {e.Message}");
        }
    }

    /// <summary>
    /// Get camera frame at specific index
    /// </summary>
    public CameraFrame GetFrame(int index)
    {
        if (index >= 0 && index < cameraFrames.Count)
        {
            return cameraFrames[index];
        }
        return null;
    }

    /// <summary>
    /// Get interpolated camera pose between two frames
    /// </summary>
    public void GetInterpolatedPose(float t, out Vector3 position, out Quaternion rotation)
    {
        if (cameraFrames.Count == 0)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            return;
        }

        // Clamp t to [0, frameCount-1]
        float clampedT = Mathf.Clamp(t, 0, frameCount - 1);
        int index1 = Mathf.FloorToInt(clampedT);
        int index2 = Mathf.Min(index1 + 1, frameCount - 1);
        float fraction = clampedT - index1;

        CameraFrame frame1 = cameraFrames[index1];
        CameraFrame frame2 = cameraFrames[index2];

        // Interpolate position and rotation
        position = Vector3.Lerp(frame1.position, frame2.position, fraction);
        rotation = Quaternion.Slerp(frame1.rotation, frame2.rotation, fraction);
    }

    void OnDrawGizmos()
    {
        if (!drawGizmos || cameraFrames.Count == 0)
            return;

        Gizmos.color = trajectoryColor;

        // Draw camera positions
        for (int i = 0; i < cameraFrames.Count; i++)
        {
            CameraFrame frame = cameraFrames[i];
            Gizmos.DrawSphere(frame.position, gizmoSize);

            // Draw line to next frame
            if (i < cameraFrames.Count - 1)
            {
                Gizmos.DrawLine(frame.position, cameraFrames[i + 1].position);
            }

            // Draw camera orientation
            Vector3 forward = frame.rotation * Vector3.forward * gizmoSize * 3;
            Gizmos.DrawRay(frame.position, forward);
        }
    }
}
