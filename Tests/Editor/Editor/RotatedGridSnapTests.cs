#if PROBUILDER_GRID_HANDLE_ROTATION
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEditor.ProBuilder;
using UnityEngine;
using UnityEngine.ProBuilder;
using ToolManager = UnityEditor.EditorTools.ToolManager;

// UUM-141074: with the Grid handle rotation, the shape tools snap to the Custom grid's position and rotation.
public class RotatedGridSnapTests
{
    static readonly Quaternion k_GridRotation = Quaternion.Euler(0f, 45f, 0f);
    static readonly Vector3 k_GridPosition = new Vector3(.5f, 0f, .25f);

    PivotRotation m_PreviousPivotRotation;
    Vector3 m_PreviousGridPosition;
    Quaternion m_PreviousGridRotation;
    Vector3 m_PreviousGridSize;
    bool m_PreviousSnapEnabled;
    bool m_PreviousGridSnapEnabled;

    [SetUp]
    public void SetUp()
    {
        m_PreviousPivotRotation = Tools.pivotRotation;
        m_PreviousGridPosition = EditorSnapSettings.gridPosition;
        m_PreviousGridRotation = EditorSnapSettings.gridRotation;
        m_PreviousGridSize = EditorSnapSettings.gridSize;
        m_PreviousSnapEnabled = EditorSnapSettings.snapEnabled;
        m_PreviousGridSnapEnabled = EditorSnapSettings.gridSnapEnabled;

        EditorSnapSettings.gridPosition = k_GridPosition;
        EditorSnapSettings.gridRotation = k_GridRotation;
        EditorSnapSettings.gridSize = Vector3.one;
        ToolManager.SetActiveContext<GameObjectToolContext>();
    }

    [TearDown]
    public void TearDown()
    {
        if (DrawShapeTool.instance != null)
            DrawShapeTool.instance.m_GridSnapMask = Vector3.one;
        ToolManager.RestorePreviousPersistentTool();
        Tools.pivotRotation = m_PreviousPivotRotation;
        EditorSnapSettings.gridPosition = m_PreviousGridPosition;
        EditorSnapSettings.gridRotation = m_PreviousGridRotation;
        EditorSnapSettings.gridSize = m_PreviousGridSize;
        EditorSnapSettings.snapEnabled = m_PreviousSnapEnabled;
        EditorSnapSettings.gridSnapEnabled = m_PreviousGridSnapEnabled;
    }

    static Vector3 GridToWorld(Vector3 gridPoint) => k_GridRotation * gridPoint + k_GridPosition;

    // A point near the grid point (2, 0, 1), off the grid along both grid axes of the XZ plane.
    static Vector3 pointNearGridPoint => GridToWorld(new Vector3(2.3f, 0f, .8f));

    static IEnumerable<TestCaseData> SnapToGridCases()
    {
        yield return new TestCaseData(PivotRotation.Grid, GridToWorld(new Vector3(2f, 0f, 1f)));
        yield return new TestCaseData(PivotRotation.Global, ProBuilderSnapping.Snap(pointNearGridPoint, Vector3.one));
    }

    [TestCaseSource(nameof(SnapToGridCases))]
    public void EditorSnapping_SnapToGrid_DependsOnPivotRotation(PivotRotation pivotRotation, Vector3 expected)
    {
        Tools.pivotRotation = pivotRotation;

        var snapped = EditorSnapping.SnapToGrid(pointNearGridPoint, Vector3.one);

        Assert.That(Vector3.Distance(snapped, expected), Is.LessThan(.0001f), $"Snapped {snapped:F4}, expected {expected:F4}");
    }

    [TestCaseSource(nameof(SnapToGridCases))]
    public void DrawShapeTool_GetPoint_OnHover_DependsOnPivotRotation(PivotRotation pivotRotation, Vector3 expected)
    {
        Tools.pivotRotation = pivotRotation;
        EditorSnapSettings.snapEnabled = true;
        EditorSnapSettings.gridSnapEnabled = true;
        ToolManager.SetActiveTool<CreateCubeTool>();
        var tool = DrawShapeTool.instance;
        Assume.That(tool, Is.Not.Null);
        tool.m_IsOnGrid = true;
        Assume.That(EditorSnapSettings.gridSnapActive, Is.True);

        var snapped = tool.GetPoint(pointNearGridPoint);

        Assert.That(Vector3.Distance(snapped, expected), Is.LessThan(.0001f), $"Snapped {snapped:F4}, expected {expected:F4}");
    }

    static IEnumerable<TestCaseData> GridAlignedPlaneCases()
    {
        yield return new TestCaseData(k_GridRotation * Vector3.up, true, new Vector3(1f, 0f, 1f)).SetName("GridPlane_GridUp_AlignedMasksY");
        yield return new TestCaseData(k_GridRotation * Vector3.right, true, new Vector3(0f, 1f, 1f)).SetName("GridPlane_GridRight_AlignedMasksX");
        yield return new TestCaseData(Vector3.right, false, Vector3.one).SetName("GridPlane_WorldRight_NotAligned");
        yield return new TestCaseData(k_GridRotation * Quaternion.Euler(.5f, 0f, 0f) * Vector3.up, false, Vector3.one).SetName("GridPlane_TiltedHalfDegree_NotAligned");
    }

    [TestCaseSource(nameof(GridAlignedPlaneCases))]
    public void EditorSnapping_GridAlignedPlane_FollowsGridRotation(Vector3 planeNormal, bool expectAligned, Vector3 expectedMask)
    {
        Tools.pivotRotation = PivotRotation.Grid;

        Assert.That(EditorSnapping.IsGridAlignedPlane(planeNormal), Is.EqualTo(expectAligned));
        Assert.That(EditorSnapping.GetGridSnapMask(planeNormal), Is.EqualTo(expectedMask));
    }

    // Hovering a face parallel to the grid but off a grid line keeps the point on that face.
    [Test]
    public void DrawShapeTool_GetPoint_OnRaisedGridAlignedFace_KeepsPlaneCoordinate()
    {
        Tools.pivotRotation = PivotRotation.Grid;
        EditorSnapSettings.snapEnabled = true;
        EditorSnapSettings.gridSnapEnabled = true;
        ToolManager.SetActiveTool<CreateCubeTool>();
        var tool = DrawShapeTool.instance;
        Assume.That(tool, Is.Not.Null);
        var faceNormal = k_GridRotation * Vector3.up;
        tool.m_IsOnGrid = EditorSnapping.IsGridAlignedPlane(faceNormal);
        tool.m_GridSnapMask = EditorSnapping.GetGridSnapMask(faceNormal);
        Assume.That(EditorSnapSettings.gridSnapActive, Is.True);

        var snapped = tool.GetPoint(GridToWorld(new Vector3(2.3f, .3f, .8f)));
        var expected = GridToWorld(new Vector3(2f, .3f, 1f));

        Assert.That(Vector3.Distance(snapped, expected), Is.LessThan(.0001f), $"Snapped {snapped:F4}, expected {expected:F4}");
    }

    // Drag offsets are already in the drawing plane's space, so they are not moved by the grid position or rotated
    // by the grid rotation again.
    [Test]
    public void DrawShapeTool_SnapDelta_WithCustomGrid_IgnoresGridPositionAndRotation()
    {
        Tools.pivotRotation = PivotRotation.Grid;
        EditorSnapSettings.snapEnabled = true;
        EditorSnapSettings.gridSnapEnabled = true;
        ToolManager.SetActiveTool<CreateCubeTool>();
        var tool = DrawShapeTool.instance;
        Assume.That(tool, Is.Not.Null);
        var faceNormal = k_GridRotation * Vector3.up;
        tool.m_IsOnGrid = EditorSnapping.IsGridAlignedPlane(faceNormal);
        tool.m_GridSnapMask = EditorSnapping.GetGridSnapMask(faceNormal);
        Assume.That(EditorSnapSettings.gridSnapActive, Is.True);

        Assert.That(tool.SnapDelta(new Vector3(1.3f, 2.3f, .7f)), Is.EqualTo(new Vector3(1f, 2f, 1f)));
    }

    // The vertex tools snap in world space, so with a moved or rotated grid they only grid snap with Global.
    [TestCase(PivotRotation.Grid, false)]
    [TestCase(PivotRotation.Global, true)]
    public void ProbuilderMoveTool_GridSnapEnabled_WithCustomGrid(PivotRotation pivotRotation, bool expectGridSnap)
    {
        var tool = ScriptableObject.CreateInstance<ProbuilderMoveTool>();
        try
        {
            Tools.pivotRotation = pivotRotation;
            Assert.That(tool.gridSnapEnabled, Is.EqualTo(expectGridSnap));
        }
        finally
        {
            Object.DestroyImmediate(tool);
        }
    }
}
#endif
