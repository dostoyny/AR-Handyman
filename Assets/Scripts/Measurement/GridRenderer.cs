using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Generates a procedural mesh that visualizes a tile grid
/// on any detected surface. Used for floor/wall tiling layout.
/// Single draw call regardless of tile count for Quest 3 performance.
/// </summary>
public class GridRenderer : MonoBehaviour
{
    [Header("Tile Dimensions")]
    [SerializeField, Tooltip("Individual tile width in meters")]
    private float tileWidth = 0.30f;

    [SerializeField, Tooltip("Individual tile height in meters")]
    private float tileHeight = 0.30f;

    [SerializeField, Range(0.001f, 0.01f), Tooltip("Grout gap width in meters")]
    private float groutWidth = 0.003f;

    [Header("Visual")]
    [SerializeField] private Material gridMaterial;
    [SerializeField] private Material groutMaterial;
    [SerializeField, Tooltip("Color of the tile fill")]
    private Color tileColor = new Color(0.85f, 0.9f, 0.95f, 0.4f);
    [SerializeField, Tooltip("Color of grout lines")]
    private Color groutColor = new Color(0.2f, 0.2f, 0.2f, 0.6f);

    private MeshFilter _meshFilter;
    private MeshRenderer _meshRenderer;
    private readonly List<Vector3> _vertices = new();
    private readonly List<int> _triangles = new();
    private readonly List<Color> _colors = new();
    private bool _isActive;
    private int _currentCountX;
    private int _currentCountZ;

    public bool IsActive => _isActive;
    public int TileCountX => _currentCountX;
    public int TileCountZ => _currentCountZ;
    public int TotalTiles => _currentCountX * _currentCountZ;

    #region Unity Lifecycle

    private void Awake()
    {
        CreateGridMeshObject();
    }

    #endregion

    #region Public API

    /// <summary>
    /// Generates a tile grid on the specified surface plane.
    /// </summary>
    /// <param name="origin">World-space origin corner of the grid</param>
    /// <param name="normal">Surface normal (grid will lie on this plane)</param>
    /// <param name="right">Direction of the X axis on the surface</param>
    /// <param name="countX">Number of tiles along X</param>
    /// <param name="countZ">Number of tiles along Z</param>
    public void GenerateGrid(Vector3 origin, Vector3 normal, Vector3 right,
        int countX, int countZ)
    {
        _vertices.Clear();
        _triangles.Clear();
        _colors.Clear();

        Vector3 forward = Vector3.Cross(right, normal).normalized;
        float cellW = tileWidth + groutWidth;
        float cellH = tileHeight + groutWidth;

        for (int z = 0; z < countZ; z++)
        {
            for (int x = 0; x < countX; x++)
            {
                Vector3 corner = origin
                    + right * (x * cellW)
                    + forward * (z * cellH);

                BuildTileQuad(corner, right * tileWidth, forward * tileHeight);
            }
        }

        // Build the mesh
        var mesh = new Mesh
        {
            vertices = _vertices.ToArray(),
            triangles = _triangles.ToArray(),
            colors = _colors.ToArray()
        };
        mesh.RecalculateNormals();

        _meshFilter.mesh = mesh;
        _currentCountX = countX;
        _currentCountZ = countZ;
        _isActive = true;

        Debug.Log($"[GridRenderer] Generated {countX}x{countZ} grid ({TotalTiles} tiles).");
    }

    /// <summary>
    /// Clears the generated grid.
    /// </summary>
    public void ClearGrid()
    {
        _vertices.Clear();
        _triangles.Clear();
        _colors.Clear();
        _meshFilter.mesh = new Mesh();
        _isActive = false;
        _currentCountX = 0;
        _currentCountZ = 0;
    }

    /// <summary>
    /// Returns the total surface area covered by the current grid in square meters.
    /// </summary>
    public float GetTotalArea()
    {
        float cellW = tileWidth + groutWidth;
        float cellH = tileHeight + groutWidth;
        return _currentCountX * cellW * _currentCountZ * cellH;
    }

    /// <summary>
    /// Returns the number of tiles needed to cover the given area.
    /// </summary>
    public Vector2Int CalculateTileCount(float areaWidth, float areaHeight)
    {
        float cellW = tileWidth + groutWidth;
        float cellH = tileHeight + groutWidth;
        int countX = Mathf.CeilToInt(areaWidth / cellW);
        int countZ = Mathf.CeilToInt(areaHeight / cellH);
        return new Vector2Int(countX, countZ);
    }

    #endregion

    #region Private Methods

    private void CreateGridMeshObject()
    {
        var go = new GameObject("GridMesh");
        go.transform.SetParent(transform);

        _meshFilter = go.AddComponent<MeshFilter>();
        _meshRenderer = go.AddComponent<MeshRenderer>();

        if (gridMaterial != null)
            _meshRenderer.material = gridMaterial;
    }

    private void BuildTileQuad(Vector3 corner, Vector3 width, Vector3 height)
    {
        int idx = _vertices.Count;

        _vertices.Add(corner);
        _vertices.Add(corner + width);
        _vertices.Add(corner + width + height);
        _vertices.Add(corner + height);

        // Two triangles per quad (CCW winding)
        _triangles.AddRange(new[] { idx, idx + 2, idx + 1 });
        _triangles.AddRange(new[] { idx, idx + 3, idx + 2 });

        // Vertex colors for tile visualization
        for (int i = 0; i < 4; i++)
            _colors.Add(tileColor);
    }

    #endregion
}
