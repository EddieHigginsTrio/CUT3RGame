using UnityEngine;

/// <summary>
/// Scene metadata from reconstruction
/// </summary>
[System.Serializable]
public class SceneMetadata
{
    public int num_points;
    public int num_frames;
    public string timestamp;
    public bool has_camera_data;
}
