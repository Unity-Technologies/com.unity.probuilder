using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEditor.ProBuilder;
using UnityEngine;
using UnityEngine.ProBuilder;

// UUM-160125: once a PolyShape has points, the tool must keep drawing on the plane of those points (for example the
// top face of another mesh), not fall back to the scene view grid plane.
public class PolyShapeToolPlaneTests
{
    GameObject m_GameObject;
    PolyShapeTool m_Tool;

    static readonly Vector3[] k_PointsInLocalXZ =
    {
        new Vector3(0f, 0f, 0f),
        new Vector3(2f, 0f, 0f),
        new Vector3(2f, 0f, 2f),
        new Vector3(0f, 0f, 2f),
    };

    // A PolyShape built from a script does not have to lie in its local XZ plane.
    static readonly Vector3[] k_PointsInLocalXY =
    {
        new Vector3(0f, 0f, 1f),
        new Vector3(2f, 0f, 1f),
        new Vector3(2f, 2f, 1f),
        new Vector3(0f, 2f, 1f),
    };

    static readonly Vector3[] k_CollinearPoints =
    {
        new Vector3(0f, 0f, 0f),
        new Vector3(1f, 0f, 0f),
        new Vector3(2f, 0f, 0f),
    };

    // Collinear up to float error in local y, as grid snapping on a rotated object can produce. A plane fit through
    // these points returns a vertical plane, which is not the plane the points were placed on.
    static readonly Vector3[] k_NearlyCollinearPoints =
    {
        new Vector3(0f, 0f, 0f),
        new Vector3(1f, 1e-6f, 0f),
        new Vector3(2f, 0f, 0f),
    };

    static readonly Vector3[] k_NearlyCollinearDiagonalPoints =
    {
        new Vector3(0f, 0f, 0f),
        new Vector3(1f, 0f, 1f),
        new Vector3(2f, -1e-6f, 2f),
    };

    [SetUp]
    public void SetUp()
    {
        m_GameObject = new GameObject("PolyShape");
        m_Tool = ScriptableObject.CreateInstance<PolyShapeTool>();
    }

    [TearDown]
    public void TearDown()
    {
        m_Tool.polygon = null;
        Object.DestroyImmediate(m_Tool);
        Object.DestroyImmediate(m_GameObject);
    }

    static IEnumerable<TestCaseData> PlaneCases()
    {
        // Drawn on top of a 1 unit high mesh: the plane is above the y = 0 grid.
        foreach (int count in new[] { 1, 2, 3, 4 })
            yield return new TestCaseData(new Vector3(-1f, 1f, -1f), Quaternion.identity, k_PointsInLocalXZ, count, Vector3.up)
                .SetName($"Plane_OnTopOfMesh_{count}Points_StaysOnPointsPlane");

        // Drawn on a side face: the plane is not parallel to the grid.
        foreach (int count in new[] { 1, 4 })
            yield return new TestCaseData(new Vector3(3f, 0.5f, -2f), Quaternion.Euler(0f, 0f, 90f), k_PointsInLocalXZ, count, Vector3.up)
                .SetName($"Plane_OnSideFace_{count}Points_StaysOnPointsPlane");

        // Points outside the local XZ plane, on a scaled and rotated object.
        foreach (int count in new[] { 3, 4 })
            yield return new TestCaseData(new Vector3(1f, 2f, 3f), Quaternion.Euler(30f, 45f, 0f), k_PointsInLocalXY, count, Vector3.forward)
                .SetName($"Plane_PointsInLocalXY_{count}Points_UsesPointsPlane");

        // Collinear points do not define a plane: fall back to the local XZ plane.
        yield return new TestCaseData(new Vector3(0f, 1f, 0f), Quaternion.identity, k_CollinearPoints, 3, Vector3.up)
            .SetName("Plane_CollinearPoints_UsesLocalXZPlane");
        yield return new TestCaseData(new Vector3(0f, 1f, 0f), Quaternion.identity, k_NearlyCollinearPoints, 3, Vector3.up)
            .SetName("Plane_NearlyCollinearPoints_UsesLocalXZPlane");
        yield return new TestCaseData(new Vector3(1f, 2f, 3f), Quaternion.Euler(30f, 45f, 0f), k_NearlyCollinearDiagonalPoints, 3, Vector3.up)
            .SetName("Plane_NearlyCollinearDiagonalPoints_UsesLocalXZPlane");
    }

    [TestCaseSource(nameof(PlaneCases))]
    public void Plane_WithPoints_PassesThroughPoints(Vector3 position, Quaternion rotation, Vector3[] points, int count, Vector3 expectedLocalNormal)
    {
        var trs = m_GameObject.transform;
        trs.SetPositionAndRotation(position, rotation);
        trs.localScale = new Vector3(1f, 2f, 0.5f);
        var polyShape = m_GameObject.AddComponent<PolyShape>();
        for (int i = 0; i < count; i++)
            polyShape.m_Points.Add(points[i]);

        m_Tool.polygon = polyShape;

        var plane = m_Tool.plane;

        // The plane must be the polygon's own plane in world space: matching normal, and every point on it.
        var expectedNormal = trs.worldToLocalMatrix.transpose.MultiplyVector(expectedLocalNormal).normalized;
        Assert.That(Mathf.Abs(Vector3.Dot(plane.normal, expectedNormal)), Is.EqualTo(1f).Within(1e-5f));
        for (int i = 0; i < count; i++)
        {
            var worldPoint = trs.TransformPoint(points[i]);
            Assert.That(plane.GetDistanceToPoint(worldPoint), Is.EqualTo(0f).Within(1e-4f), $"point {i}");
        }
    }

    // The pivot of a PolyShape started on a face parallel to the grid but off a grid line stays on that face.
    [TestCase(0f, 1f, 0f, 1.23f, .3f, 3.45f, 1f, .3f, 3f, TestName = "PivotFromHit_OnRaisedTopFace_KeepsY")]
    [TestCase(1f, 0f, 0f, .3f, 1.23f, 3.45f, .3f, 1f, 3f, TestName = "PivotFromHit_OnSideFace_KeepsX")]
    public void GetPointFromHit_OnGrid_KeepsPlaneCoordinate(float nx, float ny, float nz, float hx, float hy, float hz, float ex, float ey, float ez)
    {
        var previousPivotRotation = Tools.pivotRotation;
        var previousGridSnapEnabled = EditorSnapSettings.gridSnapEnabled;
        var previousSnapEnabled = EditorSnapSettings.snapEnabled;
        var previousGridSize = EditorSnapSettings.gridSize;
        var previousContext = ToolManager.activeContextType;
        var previousTool = Tools.current;

        try
        {
            // gridSnapActive also requires the active tool to support grid snapping. Without this the result depends
            // on the tool an earlier test left active.
            ToolManager.SetActiveContext<GameObjectToolContext>();
            Tools.current = Tool.Move;
            EditorSnapSettings.snapEnabled = true;
            EditorSnapSettings.gridSnapEnabled = true;
            EditorSnapSettings.gridSize = Vector3.one;
            Tools.pivotRotation = PivotRotation.Global;
            Assume.That(EditorSnapSettings.gridSnapActive, Is.True);

            var polyShape = m_GameObject.AddComponent<PolyShape>();
            polyShape.isOnGrid = true;
            m_Tool.polygon = polyShape;

            var point = m_Tool.GetPointFromHit(new Vector3(hx, hy, hz), new Vector3(nx, ny, nz));

            Assert.That(Vector3.Distance(point, new Vector3(ex, ey, ez)), Is.LessThan(1e-5f), $"Got {point:F4}");
        }
        finally
        {
            Tools.pivotRotation = previousPivotRotation;
            EditorSnapSettings.gridSnapEnabled = previousGridSnapEnabled;
            EditorSnapSettings.snapEnabled = previousSnapEnabled;
            EditorSnapSettings.gridSize = previousGridSize;
            Tools.current = previousTool;
            ToolManager.SetActiveContext(previousContext);
        }
    }
}
