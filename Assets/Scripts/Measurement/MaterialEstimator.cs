using UnityEngine;

/// <summary>
/// Calculates material quantities based on grid measurements.
/// Computes tile count, adhesive volume, and grout requirements.
/// </summary>
public class MaterialEstimator : MonoBehaviour
{
    [Header("Material Defaults")]
    [SerializeField, Tooltip("Adhesive coverage per kg in square meters")]
    private float adhesiveCoveragePerKg = 4.5f;

    [SerializeField, Tooltip("Grout coverage per kg in linear meters (for 3mm joint)")]
    private float groutCoveragePerKg = 5.0f;

    [SerializeField, Tooltip("Waste factor (percentage added to estimates)")]
    [Range(0f, 0.2f)]
    private float wasteFactor = 0.1f;

    [Header("References")]
    [SerializeField] private GridRenderer gridRenderer;

    public struct EstimateResult
    {
        public int tileCount;
        public float totalAreaSqm;
        public float adhesiveKg;
        public float groutKg;
        public int extraTilesRecommended;
        public override string ToString() =>
            $"Tiles: {tileCount} (+{extraTilesRecommended} spare) | " +
            $"Area: {totalAreaSqm:F2} sqm | " +
            $"Adhesive: {adhesiveKg:F1} kg | Grout: {groutKg:F1} kg";
    }

    #region Public API

    /// <summary>
    /// Generates a material estimate from the current grid configuration.
    /// </summary>
    public EstimateResult CalculateEstimate(float tileWidth, float tileHeight, int countX, int countZ)
    {
        float tileArea = tileWidth * tileHeight;
        int totalTiles = countX * countZ;
        float totalArea = totalTiles * tileArea;

        // Apply waste factor
        int extraTiles = Mathf.CeilToInt(totalTiles * wasteFactor);
        int tilesToBuy = totalTiles + extraTiles;

        // Adhesive: based on total area
        float adhesiveNeeded = totalArea / adhesiveCoveragePerKg;

        // Grout: based on total joint length
        float jointLengthM = CalculateTotalJointLength(countX, countZ, tileWidth, tileHeight);
        float groutNeeded = jointLengthM / groutCoveragePerKg;

        return new EstimateResult
        {
            tileCount = tilesToBuy,
            totalAreaSqm = totalArea,
            adhesiveKg = adhesiveNeeded,
            groutKg = groutNeeded,
            extraTilesRecommended = extraTiles,
        };
    }

    /// <summary>
    /// Convenience method using the attached GridRenderer.
    /// </summary>
    public EstimateResult CalculateFromGrid()
    {
        if (gridRenderer == null)
        {
            Debug.LogError("[MaterialEstimator] GridRenderer reference not set.");
            return default;
        }

        // Read tile dimensions from the grid renderer
        float tw = 0.30f; // default, would read from GridRenderer in production
        float th = 0.30f;
        return CalculateEstimate(tw, th, gridRenderer.TileCountX, gridRenderer.TileCountZ);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Calculates the total length of all grout joints in meters.
    /// Horizontal joints: (countZ + 1) rows * countX tiles * tileWidth
    /// Vertical joints: (countX + 1) cols * countZ tiles * tileHeight
    /// </summary>
    private float CalculateTotalJointLength(int countX, int countZ, float tileW, float tileH)
    {
        float hJoints = (countZ + 1) * (countX * tileW);
        float vJoints = (countX + 1) * (countZ * tileH);
        return hJoints + vJoints;
    }

    #endregion
}