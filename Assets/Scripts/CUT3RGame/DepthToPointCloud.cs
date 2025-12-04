using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Converts depth maps to 3D point clouds using camera intrinsics
/// Based on the CUT3R viser_utils.py implementation
/// </summary>
public static class DepthToPointCloud
{
    /// <summary>
    /// Convert depth map to 3D point cloud
    /// </summary>
    /// <param name="depthMap">Depth values in camera space (H x W)</param>
    /// <param name="colorImage">Color image (H x W x 3) or null</param>
    /// <param name="intrinsics">Camera intrinsics matrix (3x3)</param>
    /// <param name="pose">Camera pose matrix (4x4) - camera to world transform</param>
    /// <param name="confidenceMap">Confidence values (H x W) - optional</param>
    /// <param name="confidenceThreshold">Minimum confidence to include point</param>
    /// <param name="coordinateConversionMode">0=None, 1=FlipZ, 2=FlipYZ, 3=OpenGLToUnity</param>
    /// <returns>PointCloudData with 3D points and colors</returns>
    public static PointCloudData ConvertDepthToPointCloud(
        float[] depthMap,
        int[] depthShape,
        Texture2D colorImage = null,
        float[] intrinsics = null,
        float[] pose = null,
        float[] confidenceMap = null,
        float confidenceThreshold = 1.0f,
        int coordinateConversionMode = 3)
    {
        if (depthShape.Length != 2)
        {
            Debug.LogError("Depth map must be 2D (H x W)");
            return null;
        }

        int height = depthShape[0];
        int width = depthShape[1];

        // Default intrinsics if not provided
        if (intrinsics == null)
        {
            intrinsics = GeneratePseudoIntrinsics(height, width);
        }

        // Default pose (identity) if not provided
        if (pose == null)
        {
            pose = new float[16];
            pose[0] = pose[5] = pose[10] = pose[15] = 1.0f; // Identity matrix
        }

        // Extract intrinsics parameters
        float fx = intrinsics[0];
        float fy = intrinsics[4];
        float cx = intrinsics[2];
        float cy = intrinsics[5];

        List<Vector3> points = new List<Vector3>();
        List<Color> colors = new List<Color>();

        // Convert depth to 3D points
        for (int v = 0; v < height; v++)
        {
            for (int u = 0; u < width; u++)
            {
                int idx = v * width + u;
                float depth = depthMap[idx];

                // Check confidence if available
                if (confidenceMap != null && confidenceMap[idx] < confidenceThreshold)
                {
                    continue;
                }

                // Skip invalid depth values
                if (depth <= 0 || float.IsNaN(depth) || float.IsInfinity(depth))
                {
                    continue;
                }

                // Back-project pixel to 3D camera space
                // OpenCV/NumPy convention: Y points down, need to flip for Unity (Y points up)
                Vector3 pointCameraSpace = new Vector3(
                    (u - cx) * depth / fx,
                    (v - cy) * depth / fy,  // Negate Y to flip
                    depth
                );

                // Transform to world space
                Vector3 pointWorldSpace = TransformPoint(pointCameraSpace, pose);

                // Apply coordinate system conversion
                pointWorldSpace = ApplyCoordinateConversion(pointWorldSpace, coordinateConversionMode);

                points.Add(pointWorldSpace);

                // Get color
                Color color;
                if (colorImage != null)
                {
                    // Unity's GetPixel uses (0,0) at bottom-left, numpy uses top-left
                    // Need to flip vertically
                    int colorV = height - 1 - v;
                    int colorU = u;

                    // Ensure we're within bounds
                    if (colorU >= 0 && colorU < colorImage.width && colorV >= 0 && colorV < colorImage.height)
                    {
                        color = colorImage.GetPixel(colorU, colorV);
                    }
                    else
                    {
                        color = Color.white;
                    }
                }
                else
                {
                    color = Color.white;
                }

                colors.Add(color);
            }
        }

        return new PointCloudData(points.ToArray(), colors.ToArray());
    }

    /// <summary>
    /// Generate pseudo intrinsics matrix (similar to viser_utils.py)
    /// </summary>
    public static float[] GeneratePseudoIntrinsics(int height, int width)
    {
        float focal = Mathf.Sqrt(height * height + width * width);
        return new float[]
        {
            focal, 0, width / 2f,
            0, focal, height / 2f,
            0, 0, 1
        };
    }

    /// <summary>
    /// Transform a point using a 4x4 transformation matrix
    /// </summary>
    private static Vector3 TransformPoint(Vector3 point, float[] matrix)
    {
        // matrix is row-major 4x4
        float x = matrix[0] * point.x + matrix[1] * point.y + matrix[2] * point.z + matrix[3];
        float y = matrix[4] * point.x + matrix[5] * point.y + matrix[6] * point.z + matrix[7];
        float z = matrix[8] * point.x + matrix[9] * point.y + matrix[10] * point.z + matrix[11];
        float w = matrix[12] * point.x + matrix[13] * point.y + matrix[14] * point.z + matrix[15];

        if (w != 0)
        {
            x /= w;
            y /= w;
            z /= w;
        }

        return new Vector3(x, y, z);
    }

    /// <summary>
    /// Convert Matrix4x4 to float array (row-major)
    /// </summary>
    public static float[] Matrix4x4ToArray(Matrix4x4 matrix)
    {
        return new float[]
        {
            matrix.m00, matrix.m01, matrix.m02, matrix.m03,
            matrix.m10, matrix.m11, matrix.m12, matrix.m13,
            matrix.m20, matrix.m21, matrix.m22, matrix.m23,
            matrix.m30, matrix.m31, matrix.m32, matrix.m33
        };
    }

    /// <summary>
    /// Convert float array to Matrix4x4 (row-major)
    /// </summary>
    public static Matrix4x4 ArrayToMatrix4x4(float[] array)
    {
        if (array.Length != 16)
        {
            Debug.LogError("Array must have 16 elements for 4x4 matrix");
            return Matrix4x4.identity;
        }

        Matrix4x4 matrix = new Matrix4x4();
        matrix.m00 = array[0]; matrix.m01 = array[1]; matrix.m02 = array[2]; matrix.m03 = array[3];
        matrix.m10 = array[4]; matrix.m11 = array[5]; matrix.m12 = array[6]; matrix.m13 = array[7];
        matrix.m20 = array[8]; matrix.m21 = array[9]; matrix.m22 = array[10]; matrix.m23 = array[11];
        matrix.m30 = array[12]; matrix.m31 = array[13]; matrix.m32 = array[14]; matrix.m33 = array[15];
        return matrix;
    }

    /// <summary>
    /// Compute ray map for a given camera pose and intrinsics (similar to viser_utils.py get_ray_map)
    /// </summary>
    public static Vector3[] GenerateRayMap(int height, int width, float[] intrinsics, float[] c2w)
    {
        Vector3[] rayMap = new Vector3[height * width * 2]; // [ray_origin, ray_direction] for each pixel

        float fx = intrinsics[0];
        float fy = intrinsics[4];
        float cx = intrinsics[2];
        float cy = intrinsics[5];

        // Camera origin in world space
        Vector3 rayOrigin = new Vector3(c2w[3], c2w[7], c2w[11]);

        for (int v = 0; v < height; v++)
        {
            for (int u = 0; u < width; u++)
            {
                // Pixel to camera space (normalized)
                Vector3 rayDir = new Vector3(
                    (u - cx) / fx,
                    (v - cy) / fy,
                    1.0f
                );

                // Transform ray direction to world space
                rayDir = TransformDirection(rayDir, c2w);
                rayDir.Normalize();

                int idx = (v * width + u) * 2;
                rayMap[idx] = rayOrigin;
                rayMap[idx + 1] = rayDir;
            }
        }

        return rayMap;
    }

    /// <summary>
    /// Transform a direction vector (no translation)
    /// </summary>
    private static Vector3 TransformDirection(Vector3 direction, float[] matrix)
    {
        float x = matrix[0] * direction.x + matrix[1] * direction.y + matrix[2] * direction.z;
        float y = matrix[4] * direction.x + matrix[5] * direction.y + matrix[6] * direction.z;
        float z = matrix[8] * direction.x + matrix[9] * direction.y + matrix[10] * direction.z;

        return new Vector3(x, y, z);
    }

    /// <summary>
    /// Apply coordinate system conversion based on mode
    /// </summary>
    /// <param name="point">Input point in world space</param>
    /// <param name="mode">0=None, 1=FlipY, 2=FlipYZ, 3=OpenGLToUnity(FlipZ), 4=RightHandToLeftHand, 5=CompleteFlip, 6=OpenCVToUnity</param>
    private static Vector3 ApplyCoordinateConversion(Vector3 point, int mode)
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
                // OpenGL: Right-handed, Y-up, -Z forward
                // Unity: Left-handed, Y-up, Z forward
                return new Vector3(point.x, point.y, -point.z);

            case 4: // Right-hand to Left-hand (swap handedness)
                return new Vector3(-point.x, point.y, point.z);

            case 5: // Complete flip
                return new Vector3(-point.x, -point.y, -point.z);

            case 6: // OpenCV(Y-Down) to Unity(Y-Up)
                // Y축을 반전시켜 상하를 맞추고, 동시에 왼손 좌표계로 변환
                return new Vector3(point.x, -point.y, point.z);

            default:
                Debug.LogWarning($"Unknown coordinate conversion mode: {mode}, using default (mode 3)");
                return new Vector3(point.x, point.y, -point.z);
        }
    }

    /// <summary>
    /// Apply coordinate system conversion (e.g., OpenGL to Unity)
    /// Unity uses left-handed Y-up, OpenGL uses right-handed Y-up
    /// </summary>
    public static Vector3 ConvertCoordinateSystem(Vector3 point, bool flipZ = true)
    {
        if (flipZ)
        {
            return new Vector3(point.x, point.y, -point.z);
        }
        return point;
    }

    /// <summary>
    /// Apply coordinate system conversion to pose matrix
    /// </summary>
    public static Matrix4x4 ConvertPoseCoordinateSystem(Matrix4x4 pose)
    {
        // Convert from OpenGL (right-handed, Y-up, -Z forward) to Unity (left-handed, Y-up, Z forward)
        Matrix4x4 flip = Matrix4x4.Scale(new Vector3(1, 1, -1));
        return flip * pose * flip;
    }
}
