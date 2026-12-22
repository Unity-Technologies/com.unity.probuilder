using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEditor.ProBuilder;
using UnityEngine;
using UnityEngine.ProBuilder;
using ToolManager = UnityEditor.EditorTools.ToolManager;

public class ShapeToolGridSnapTests
{
    [SetUp]
    public void SetUp()
    {
        ToolManager.SetActiveContext<GameObjectToolContext>();
    }

    [TearDown]
    public void TearDown()
    {
        ToolManager.RestorePreviousPersistentTool();
    }

    [Test]
    public void CreateCubeTool_HasGridSnapEnabled()
    {
        ToolManager.SetActiveTool<CreateCubeTool>();
        var toolType = ToolManager.activeToolType;

        Assert.That(toolType, Is.EqualTo(typeof(CreateCubeTool)));

        // Verify the tool has gridSnapEnabled property set to true
        var tool = DrawShapeTool.instance;
        Assert.That(tool, Is.Not.Null);
        Assert.That(tool.gridSnapEnabled, Is.True);
    }

    [Test]
    public void DrawShapeTool_GetPoint_SnapsWhenOnGridAndGridSnapActive()
    {
        ToolManager.SetActiveTool<CreateCubeTool>();
        var tool = DrawShapeTool.instance;
        Assume.That(tool, Is.Not.Null);

        EditorSnapSettings.gridSnapEnabled = true;
        EditorSnapSettings.snapEnabled = true;

        var previousPivotRotation = Tools.pivotRotation;
        Tools.pivotRotation = PivotRotation.Global;

        // Enable grid mode (this is set by ShapeState_InitShape during hover)
        tool.m_IsOnGrid = true;

        // Only test if grid snapping is currently active in the editor
        if (EditorSnapSettings.gridSnapActive)
        {
            // Test position that should snap to grid
            Vector3 unsnappedPosition = new Vector3(1.23f, 2.34f, 3.45f);
            Vector3 snappedPosition = tool.GetPoint(unsnappedPosition);

            // Position should be snapped (not equal to original)
            Assert.That(snappedPosition, Is.Not.EqualTo(unsnappedPosition));
        }
        else
        {
            // Skip test if grid snap is not active
            Assert.Ignore("Grid snapping is not active in the editor, skipping snap verification");
        }

        Tools.pivotRotation = previousPivotRotation;
    }

    [Test]
    public void DrawShapeTool_GetPoint_DoesNotSnapWhenOffGrid()
    {
        ToolManager.SetActiveTool<CreateCubeTool>();
        var tool = DrawShapeTool.instance;
        Assume.That(tool, Is.Not.Null);

        // Disable grid mode
        tool.m_IsOnGrid = false;

        // Test position should NOT snap regardless of editor snap settings
        Vector3 position = new Vector3(1.23f, 2.34f, 3.45f);
        Vector3 result = tool.GetPoint(position);

        // Position should remain unchanged when m_IsOnGrid is false
        Assert.That(result, Is.EqualTo(position));
    }

    [Test]
    public void DrawShapeTool_GetPoint_RespectsIncrementalSnap()
    {
        ToolManager.SetActiveTool<CreateCubeTool>();
        var tool = DrawShapeTool.instance;
        Assume.That(tool, Is.Not.Null);

        // Get current incremental snap value
        Vector3 snapValue = EditorSnapping.incrementalSnapMoveValue;

        // Test with incremental snap enabled
        Vector3 unsnappedPosition = new Vector3(1.23f, 2.34f, 3.45f);
        Vector3 snappedPosition = tool.GetPoint(unsnappedPosition, useIncrementSnap: true);

        // Position should be snapped to incremental snap value
        Assert.That(snappedPosition, Is.Not.EqualTo(unsnappedPosition));

        // Verify each component is a multiple of snap value (within tolerance)
        Assert.That(snappedPosition.x % snapValue.x, Is.EqualTo(0).Within(0.001f));
        Assert.That(snappedPosition.y % snapValue.y, Is.EqualTo(0).Within(0.001f));
        Assert.That(snappedPosition.z % snapValue.z, Is.EqualTo(0).Within(0.001f));
    }

    // Hovering a face parallel to the grid but off a grid line keeps the point on that face.
    [Test]
    public void DrawShapeTool_GetPoint_OnRaisedFace_KeepsPlaneCoordinate()
    {
        ToolManager.SetActiveTool<CreateCubeTool>();
        var tool = DrawShapeTool.instance;
        Assume.That(tool, Is.Not.Null);

        var previousPivotRotation = Tools.pivotRotation;
        var previousGridSnapEnabled = EditorSnapSettings.gridSnapEnabled;
        var previousSnapEnabled = EditorSnapSettings.snapEnabled;
        var previousGridSize = EditorSnapSettings.gridSize;

        try
        {
            EditorSnapSettings.snapEnabled = true;
            EditorSnapSettings.gridSnapEnabled = true;
            EditorSnapSettings.gridSize = Vector3.one;
            Tools.pivotRotation = PivotRotation.Global;
            tool.m_IsOnGrid = EditorSnapping.IsGridAlignedPlane(Vector3.up);
            tool.m_GridSnapMask = EditorSnapping.GetGridSnapMask(Vector3.up);
            Assume.That(EditorSnapSettings.gridSnapActive, Is.True);

            Assert.That(tool.GetPoint(new Vector3(1.23f, .3f, 3.45f)), Is.EqualTo(new Vector3(1f, .3f, 3f)));
        }
        finally
        {
            tool.m_GridSnapMask = Vector3.one;
            Tools.pivotRotation = previousPivotRotation;
            EditorSnapSettings.gridSnapEnabled = previousGridSnapEnabled;
            EditorSnapSettings.snapEnabled = previousSnapEnabled;
            EditorSnapSettings.gridSize = previousGridSize;
        }
    }

    // Drag offsets are in the drawing plane's space: every axis snaps, including the one the hovered plane's mask
    // keeps for world space points (the height on the ground plane).
    [Test]
    public void DrawShapeTool_SnapDelta_OnGroundPlane_SnapsEveryAxis()
    {
        ToolManager.SetActiveTool<CreateCubeTool>();
        var tool = DrawShapeTool.instance;
        Assume.That(tool, Is.Not.Null);

        var previousPivotRotation = Tools.pivotRotation;
        var previousGridSnapEnabled = EditorSnapSettings.gridSnapEnabled;
        var previousSnapEnabled = EditorSnapSettings.snapEnabled;
        var previousGridSize = EditorSnapSettings.gridSize;

        try
        {
            EditorSnapSettings.snapEnabled = true;
            EditorSnapSettings.gridSnapEnabled = true;
            EditorSnapSettings.gridSize = Vector3.one;
            Tools.pivotRotation = PivotRotation.Global;
            tool.m_IsOnGrid = EditorSnapping.IsGridAlignedPlane(Vector3.up);
            tool.m_GridSnapMask = EditorSnapping.GetGridSnapMask(Vector3.up);
            Assume.That(EditorSnapSettings.gridSnapActive, Is.True);

            Assert.That(tool.SnapDelta(new Vector3(1.3f, 2.3f, .7f)), Is.EqualTo(new Vector3(1f, 2f, 1f)));
        }
        finally
        {
            tool.m_GridSnapMask = Vector3.one;
            Tools.pivotRotation = previousPivotRotation;
            EditorSnapSettings.gridSnapEnabled = previousGridSnapEnabled;
            EditorSnapSettings.snapEnabled = previousSnapEnabled;
            EditorSnapSettings.gridSize = previousGridSize;
        }
    }

    // Grid snapping is only supported when the handles are world aligned.
    static IEnumerable<TestCaseData> PivotRotationGridSnapCases()
    {
        yield return new TestCaseData(PivotRotation.Global, true);
        yield return new TestCaseData(PivotRotation.Local, false);
#if PROBUILDER_GRID_HANDLE_ROTATION
        yield return new TestCaseData(PivotRotation.Grid, true);
#endif
    }

    [TestCaseSource(nameof(PivotRotationGridSnapCases))]
    public void ProbuilderMoveTool_GridSnapEnabled_DependsOnPivotRotation(PivotRotation pivotRotation, bool expectGridSnap)
    {
        var tool = ScriptableObject.CreateInstance<ProbuilderMoveTool>();
        var previousPivotRotation = Tools.pivotRotation;

        try
        {
            Tools.pivotRotation = pivotRotation;
            Assert.That(tool.gridSnapEnabled, Is.EqualTo(expectGridSnap));
        }
        finally
        {
            Tools.pivotRotation = previousPivotRotation;
            Object.DestroyImmediate(tool);
        }
    }

    // UUM-141074: hovering before the first click uses grid snapping, which ignored the Grid handle rotation.
    [TestCaseSource(nameof(PivotRotationGridSnapCases))]
    public void DrawShapeTool_GetPoint_GridSnapOnHover_DependsOnPivotRotation(PivotRotation pivotRotation, bool expectSnap)
    {
        ToolManager.SetActiveTool<CreateCubeTool>();
        var tool = DrawShapeTool.instance;
        Assume.That(tool, Is.Not.Null);

        var previousPivotRotation = Tools.pivotRotation;
        var previousGridSnapEnabled = EditorSnapSettings.gridSnapEnabled;
        var previousSnapEnabled = EditorSnapSettings.snapEnabled;
        var previousGridSize = EditorSnapSettings.gridSize;

        try
        {
            EditorSnapSettings.snapEnabled = true;
            EditorSnapSettings.gridSnapEnabled = true;
            EditorSnapSettings.gridSize = Vector3.one;
            Tools.pivotRotation = pivotRotation;
            tool.m_IsOnGrid = true;

            Assume.That(EditorSnapSettings.gridSnapActive, Is.True);

            var position = new Vector3(1.23f, 0f, 3.45f);
            var expected = expectSnap ? new Vector3(1f, 0f, 3f) : position;

            Assert.That(tool.GetPoint(position), Is.EqualTo(expected));
        }
        finally
        {
            Tools.pivotRotation = previousPivotRotation;
            EditorSnapSettings.gridSnapEnabled = previousGridSnapEnabled;
            EditorSnapSettings.snapEnabled = previousSnapEnabled;
            EditorSnapSettings.gridSize = previousGridSize;
        }
    }

    static readonly Vector3 k_HoverPoint = new Vector3(1.23f, .3f, 3.45f);

    // Incremental snapping (snapping on, grid snapping off) snaps by the move increment whatever the handle rotation.
    // Snapping off leaves the point unchanged. The ground plane mask keeps the height.
    static IEnumerable<TestCaseData> FirstCornerSnapModeCases()
    {
        var incremental = new Vector3(1f, .3f, 3.5f);
        yield return new TestCaseData(true, PivotRotation.Global, incremental).SetName("Incremental_Global_SnapsToMoveIncrement");
        yield return new TestCaseData(true, PivotRotation.Local, incremental).SetName("Incremental_Local_SnapsToMoveIncrement");
#if PROBUILDER_GRID_HANDLE_ROTATION
        yield return new TestCaseData(true, PivotRotation.Grid, incremental).SetName("Incremental_Grid_SnapsToMoveIncrement");
#endif
        yield return new TestCaseData(false, PivotRotation.Global, k_HoverPoint).SetName("SnappingOff_Global_Unchanged");
    }

    // UUM-158931: the first corner of a Create Shape shape ignored incremental snapping, unlike PolyShape.
    [TestCaseSource(nameof(FirstCornerSnapModeCases))]
    public void DrawShapeTool_GetPoint_FirstCorner_FollowsIncrementalSnap(bool snapEnabled, PivotRotation pivotRotation, Vector3 expected)
    {
        ToolManager.SetActiveTool<CreateCubeTool>();
        var tool = DrawShapeTool.instance;
        Assume.That(tool, Is.Not.Null);

        var previousPivotRotation = Tools.pivotRotation;
        var previousGridSnapEnabled = EditorSnapSettings.gridSnapEnabled;
        var previousSnapEnabled = EditorSnapSettings.snapEnabled;
        var previousMove = EditorSnapSettings.move;

        try
        {
            EditorSnapSettings.snapEnabled = snapEnabled;
            EditorSnapSettings.gridSnapEnabled = false;
            EditorSnapSettings.move = Vector3.one * .5f;
            Tools.pivotRotation = pivotRotation;
            tool.m_IsOnGrid = EditorSnapping.IsGridAlignedPlane(Vector3.up);
            tool.m_GridSnapMask = EditorSnapping.GetGridSnapMask(Vector3.up);
            Assume.That(EditorSnapSettings.incrementalSnapActive, Is.EqualTo(snapEnabled));

            Assert.That(tool.GetPoint(k_HoverPoint), Is.EqualTo(expected));
        }
        finally
        {
            tool.m_GridSnapMask = Vector3.one;
            Tools.pivotRotation = previousPivotRotation;
            EditorSnapSettings.gridSnapEnabled = previousGridSnapEnabled;
            EditorSnapSettings.snapEnabled = previousSnapEnabled;
            EditorSnapSettings.move = previousMove;
        }
    }
}
