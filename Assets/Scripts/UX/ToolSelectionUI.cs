using UnityEngine;
using System;

/// <summary>
/// Manages the radial tool selection menu.
/// Supports both controller ray selection and hand pinch selection.
/// </summary>
public class ToolSelectionUI : MonoBehaviour
{
    public enum ToolType
    {
        None,
        SpatialRuler,
        LaserLevel,
        GridPlacer,
        MaterialEstimator,
    }

    [Header("Tool References")]
    [SerializeField] private LaserLevelController laserLevel;
    [SerializeField] private GridRenderer gridRenderer;
    [SerializeField] private SpatialRuler spatialRuler;
    [SerializeField] private MaterialEstimator materialEstimator;

    [Header("State")]
    public ToolType CurrentTool { get; private set; } = ToolType.None;

    [Header("Events")]
    public event Action<ToolType> OnToolChanged;

    #region Public API

    /// <summary>
    /// Switches to the specified tool. Deactivates the previous tool.
    /// </summary>
    public void SelectTool(ToolType tool)
    {
        if (tool == CurrentTool) return;

        // Deactivate current tool
        DeactivateTool(CurrentTool);

        // Activate new tool
        CurrentTool = tool;
        ActivateTool(tool);

        Debug.Log($"[ToolSelection] Switched to: {tool}");
        OnToolChanged?.Invoke(tool);
    }

    /// <summary>
    /// Deselects the current tool and returns to idle state.
    /// </summary>
    public void DeselectAll()
    {
        DeactivateTool(CurrentTool);
        CurrentTool = ToolType.None;
        OnToolChanged?.Invoke(ToolType.None);
    }

    /// <summary>
    /// Cycles to the next tool in the sequence.
    /// </summary>
    public void CycleNextTool()
    {
        ToolType[] tools = { ToolType.SpatialRuler, ToolType.LaserLevel, ToolType.GridPlacer, ToolType.MaterialEstimator };
        int idx = System.Array.IndexOf(tools, CurrentTool);
        int next = (idx + 1) % tools.Length;
        SelectTool(tools[next]);
    }

    /// <summary>
    /// Checks if a specific tool requires Pro subscription.
    /// </summary>
    public static bool RequiresPro(ToolType tool)
    {
        return tool == ToolType.LaserLevel || tool == ToolType.GridPlacer || tool == ToolType.MaterialEstimator;
    }

    #endregion

    #region Private Methods

    private void ActivateTool(ToolType tool)
    {
        switch (tool)
        {
            case ToolType.LaserLevel:
                if (laserLevel != null) laserLevel.Activate();
                break;
            case ToolType.GridPlacer:
                // Grid is activated by placing points, not on select
                break;
            case ToolType.SpatialRuler:
                // Ruler activates on first point placement
                break;
        }
    }

    private void DeactivateTool(ToolType tool)
    {
        switch (tool)
        {
            case ToolType.LaserLevel:
                if (laserLevel != null) laserLevel.Deactivate();
                break;
            case ToolType.GridPlacer:
                if (gridRenderer != null) gridRenderer.ClearGrid();
                break;
            case ToolType.SpatialRuler:
                if (spatialRuler != null) spatialRuler.Reset();
                break;
        }
    }

    #endregion
}