using UnityEngine;

/// <summary>
/// GPU-accelerated point cloud renderer using compute shaders
/// Renders millions of points efficiently
/// </summary>
[RequireComponent(typeof(PointCloudLoader))]
public class GPUPointCloudRenderer : MonoBehaviour
{
    [Header("Rendering Settings")]
    public ComputeShader pointCloudComputeShader;
    public Material pointCloudMaterial;
    public float pointSize = 0.05f;
    public bool useGPUInstancing = true;

    [Header("LOD Settings")]
    public bool useLOD = true;
    public float[] lodDistances = { 10f, 50f, 100f };
    public float[] lodPointSkip = { 1f, 2f, 4f };

    private ComputeBuffer pointBuffer;
    private ComputeBuffer colorBuffer;
    private PointCloudLoader loader;
    private bool isInitialized = false;

    void Start()
    {
        loader = GetComponent<PointCloudLoader>();
    }

    void Update()
    {
        if (loader.pointCloudData != null && !isInitialized)
        {
            InitializeGPUBuffers();
        }

        if (isInitialized)
        {
            RenderPointCloudGPU();
        }
    }

    /// <summary>
    /// Initialize GPU buffers with point cloud data
    /// </summary>
    void InitializeGPUBuffers()
    {
        if (loader.pointCloudData == null || loader.pointCloudData.pointCount == 0)
            return;

        // Create compute buffers
        pointBuffer = new ComputeBuffer(loader.pointCloudData.pointCount, sizeof(float) * 3);
        colorBuffer = new ComputeBuffer(loader.pointCloudData.pointCount, sizeof(float) * 4);

        // Upload data to GPU
        pointBuffer.SetData(loader.pointCloudData.points);

        // Convert Color to Color (with alpha)
        Vector4[] colorData = new Vector4[loader.pointCloudData.pointCount];
        for (int i = 0; i < loader.pointCloudData.pointCount; i++)
        {
            Color c = loader.pointCloudData.colors[i];
            colorData[i] = new Vector4(c.r, c.g, c.b, 1.0f);
        }
        colorBuffer.SetData(colorData);

        isInitialized = true;
        Debug.Log($"GPU buffers initialized with {loader.pointCloudData.pointCount} points");
    }

    /// <summary>
    /// Render point cloud using GPU instancing
    /// </summary>
    void RenderPointCloudGPU()
    {
        if (!isInitialized || pointCloudMaterial == null)
            return;

        // Set buffers to material
        pointCloudMaterial.SetBuffer("_PointBuffer", pointBuffer);
        pointCloudMaterial.SetBuffer("_ColorBuffer", colorBuffer);
        pointCloudMaterial.SetFloat("_PointSize", pointSize);
        pointCloudMaterial.SetMatrix("_LocalToWorld", transform.localToWorldMatrix);
        pointCloudMaterial.SetMatrix("_WorldToLocal", transform.worldToLocalMatrix);

        // Render using DrawProcedural
        Graphics.DrawProcedural(
            pointCloudMaterial,
            new Bounds(transform.position, Vector3.one * 1000),
            MeshTopology.Points,
            loader.pointCloudData.pointCount,
            1,
            null,
            null,
            UnityEngine.Rendering.ShadowCastingMode.Off,
            false,
            gameObject.layer
        );
    }

    void OnDestroy()
    {
        ReleaseBuffers();
    }

    void OnDisable()
    {
        ReleaseBuffers();
    }

    /// <summary>
    /// Release GPU buffers
    /// </summary>
    void ReleaseBuffers()
    {
        if (pointBuffer != null)
        {
            pointBuffer.Release();
            pointBuffer = null;
        }

        if (colorBuffer != null)
        {
            colorBuffer.Release();
            colorBuffer = null;
        }

        isInitialized = false;
    }
}
