using UnityEngine;
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Unity.SharpZipLib.Zip;

/// <summary>
/// Utility class for reading NumPy .npy and .npz files in Unity
/// Supports float32, float64, int32, int64, uint8 data types
/// </summary>
public static class NumpyReader
{
    /// <summary>
    /// Read a .npy file and return the data as a flat array
    /// </summary>
    public static float[] ReadNpy(string filePath, out int[] shape)
    {
        if (!File.Exists(filePath))
        {
            Debug.LogError($"File not found: {filePath}");
            shape = null;
            return null;
        }

        using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
        using (BinaryReader reader = new BinaryReader(fs))
        {
            // Read magic string (6 bytes: \x93NUMPY)
            byte[] magic = reader.ReadBytes(6);
            if (magic[0] != 0x93 || magic[1] != 0x4E || magic[2] != 0x55 ||
                magic[3] != 0x4D || magic[4] != 0x50 || magic[5] != 0x59)
            {
                Debug.LogError("Invalid .npy file format");
                shape = null;
                return null;
            }

            // Read version (2 bytes)
            byte majorVersion = reader.ReadByte();
            byte minorVersion = reader.ReadByte();

            // Read header length
            int headerLength;
            if (majorVersion == 1)
            {
                headerLength = reader.ReadUInt16();
            }
            else if (majorVersion == 2)
            {
                headerLength = reader.ReadInt32();
            }
            else
            {
                Debug.LogError($"Unsupported .npy version: {majorVersion}.{minorVersion}");
                shape = null;
                return null;
            }

            // Read header (Python dict as string)
            byte[] headerBytes = reader.ReadBytes(headerLength);
            string header = Encoding.ASCII.GetString(headerBytes).Trim();

            // Parse header
            if (!ParseNumpyHeader(header, out string dtype, out shape, out bool fortranOrder))
            {
                Debug.LogError("Failed to parse .npy header");
                return null;
            }

            // Read data
            return ReadNumpyData(reader, dtype, shape, fortranOrder);
        }
    }

    /// <summary>
    /// Read a .npz file (zip archive of .npy files)
    /// </summary>
    public static Dictionary<string, NumpyArray> ReadNpz(string filePath)
    {
        if (!File.Exists(filePath))
        {
            Debug.LogError($"File not found: {filePath}");
            return null;
        }

        Dictionary<string, NumpyArray> result = new Dictionary<string, NumpyArray>();

        try
        {
            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            using (ZipFile zip = new ZipFile(fs))
            {
                foreach (ZipEntry entry in zip)
                {
                    if (!entry.IsDirectory && entry.Name.EndsWith(".npy"))
                    {
                        using (Stream zipStream = zip.GetInputStream(entry))
                        using (MemoryStream ms = new MemoryStream())
                        {
                            zipStream.CopyTo(ms);
                            ms.Position = 0;

                            using (BinaryReader reader = new BinaryReader(ms))
                            {
                                // Skip magic string and version
                                reader.ReadBytes(6);
                                byte majorVersion = reader.ReadByte();
                                byte minorVersion = reader.ReadByte();

                                // Read header length
                                int headerLength;
                                if (majorVersion == 1)
                                {
                                    headerLength = reader.ReadUInt16();
                                }
                                else
                                {
                                    headerLength = reader.ReadInt32();
                                }

                                // Read and parse header
                                byte[] headerBytes = reader.ReadBytes(headerLength);
                                string header = Encoding.ASCII.GetString(headerBytes).Trim();

                                if (ParseNumpyHeader(header, out string dtype, out int[] shape, out bool fortranOrder))
                                {
                                    float[] data = ReadNumpyData(reader, dtype, shape, fortranOrder);
                                    string arrayName = entry.Name.Replace(".npy", "");
                                    result[arrayName] = new NumpyArray { data = data, shape = shape };
                                }
                            }
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error reading .npz file: {e.Message}");
            return null;
        }

        return result;
    }

    /// <summary>
    /// Parse NumPy header string
    /// </summary>
    private static bool ParseNumpyHeader(string header, out string dtype, out int[] shape, out bool fortranOrder)
    {
        dtype = null;
        shape = null;
        fortranOrder = false;

        try
        {
            // Remove surrounding braces and whitespace
            header = header.Trim().Trim('{', '}').Trim();

            // Parse descr (data type)
            int descrStart = header.IndexOf("'descr':");
            if (descrStart == -1)
            {
                Debug.LogError("Could not find 'descr' in header");
                return false;
            }

            int descrValueStart = header.IndexOf('\'', descrStart + 8) + 1;
            int descrValueEnd = header.IndexOf('\'', descrValueStart);
            dtype = header.Substring(descrValueStart, descrValueEnd - descrValueStart);

            // Parse shape
            int shapeStart = header.IndexOf("'shape':");
            if (shapeStart == -1)
            {
                Debug.LogError("Could not find 'shape' in header");
                return false;
            }

            int shapeListStart = header.IndexOf('(', shapeStart) + 1;
            int shapeListEnd = header.IndexOf(')', shapeListStart);
            string shapeStr = header.Substring(shapeListStart, shapeListEnd - shapeListStart);

            string[] shapeParts = shapeStr.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            shape = new int[shapeParts.Length];
            for (int i = 0; i < shapeParts.Length; i++)
            {
                shape[i] = int.Parse(shapeParts[i].Trim());
            }

            // Parse fortran_order
            int fortranStart = header.IndexOf("'fortran_order':");
            if (fortranStart != -1)
            {
                string fortranValue = header.Substring(fortranStart + 16).Trim().TrimStart(':').Trim();
                fortranOrder = fortranValue.StartsWith("True");
            }

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"Error parsing NumPy header: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Read NumPy data based on dtype
    /// </summary>
    private static float[] ReadNumpyData(BinaryReader reader, string dtype, int[] shape, bool fortranOrder)
    {
        int totalElements = 1;
        foreach (int dim in shape)
        {
            totalElements *= dim;
        }

        float[] data = new float[totalElements];

        // Parse dtype (e.g., '<f4', '>f8', '<i4', '|u1')
        char byteOrder = dtype[0];  // '<' little-endian, '>' big-endian, '|' not applicable
        char typeCode = dtype[1];   // 'f' float, 'i' int, 'u' unsigned int
        int itemSize = int.Parse(dtype.Substring(2));

        for (int i = 0; i < totalElements; i++)
        {
            switch (typeCode)
            {
                case 'f':
                    if (itemSize == 4)
                    {
                        data[i] = reader.ReadSingle();
                    }
                    else if (itemSize == 8)
                    {
                        data[i] = (float)reader.ReadDouble();
                    }
                    break;

                case 'i':
                    if (itemSize == 4)
                    {
                        data[i] = reader.ReadInt32();
                    }
                    else if (itemSize == 8)
                    {
                        data[i] = reader.ReadInt64();
                    }
                    break;

                case 'u':
                    if (itemSize == 1)
                    {
                        data[i] = reader.ReadByte();
                    }
                    break;

                default:
                    Debug.LogWarning($"Unsupported dtype: {dtype}");
                    break;
            }
        }

        // Handle Fortran order (column-major) if needed
        if (fortranOrder && shape.Length > 1)
        {
            data = TransposeData(data, shape);
        }

        return data;
    }

    /// <summary>
    /// Transpose data from Fortran order to C order
    /// </summary>
    private static float[] TransposeData(float[] data, int[] shape)
    {
        // For 2D arrays only (can be extended for higher dimensions)
        if (shape.Length == 2)
        {
            int rows = shape[0];
            int cols = shape[1];
            float[] transposed = new float[data.Length];

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    transposed[i * cols + j] = data[j * rows + i];
                }
            }

            return transposed;
        }

        return data;
    }

    /// <summary>
    /// Get a value from a multi-dimensional array
    /// </summary>
    public static float GetValue(float[] data, int[] shape, params int[] indices)
    {
        if (indices.Length != shape.Length)
        {
            Debug.LogError("Number of indices must match number of dimensions");
            return 0f;
        }

        int flatIndex = 0;
        int multiplier = 1;

        for (int i = shape.Length - 1; i >= 0; i--)
        {
            flatIndex += indices[i] * multiplier;
            multiplier *= shape[i];
        }

        return data[flatIndex];
    }

    /// <summary>
    /// Set a value in a multi-dimensional array
    /// </summary>
    public static void SetValue(float[] data, int[] shape, float value, params int[] indices)
    {
        if (indices.Length != shape.Length)
        {
            Debug.LogError("Number of indices must match number of dimensions");
            return;
        }

        int flatIndex = 0;
        int multiplier = 1;

        for (int i = shape.Length - 1; i >= 0; i--)
        {
            flatIndex += indices[i] * multiplier;
            multiplier *= shape[i];
        }

        data[flatIndex] = value;
    }
}

/// <summary>
/// Container for NumPy array data
/// </summary>
[System.Serializable]
public class NumpyArray
{
    public float[] data;
    public int[] shape;

    public int GetTotalElements()
    {
        int total = 1;
        foreach (int dim in shape)
        {
            total *= dim;
        }
        return total;
    }

    public float GetValue(params int[] indices)
    {
        return NumpyReader.GetValue(data, shape, indices);
    }

    public void SetValue(float value, params int[] indices)
    {
        NumpyReader.SetValue(data, shape, value, indices);
    }
}
