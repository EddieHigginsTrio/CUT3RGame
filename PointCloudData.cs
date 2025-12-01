using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Data structure for storing point cloud information
/// </summary>
[System.Serializable]
public class PointCloudData
{
    public Vector3[] points;
    public Color[] colors;
    public int pointCount;

    public PointCloudData(Vector3[] points, Color[] colors)
    {
        this.points = points;
        this.colors = colors;
        this.pointCount = points.Length;
    }
}
